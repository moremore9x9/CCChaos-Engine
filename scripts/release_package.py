#!/usr/bin/env python3
"""Isola as entradas do build e verifica a integridade do pacote desktop."""
import argparse
import contextlib
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import stat
import struct
import subprocess
import sys
import tarfile
import zipfile

MANIFEST = "MANIFEST.json"
RIDS = ("linux-x64", "win-x64")
ROOT_INPUTS = ("global.json", "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props",
               "NuGet.Config", "NuGet.config", "nuget.config", ".config/dotnet-tools.json", "README.md",
               "DEPENDENCY-NOTICES.txt", "THIRD_PARTY_NOTICES.md")
PRIVATE_DIRS = {"bin", "obj", "__pycache__", ".git", ".omo", ".codex", ".aws", ".obsidian", ".agents",
                "tests", "testresults", "artifacts", "profiles", "archive", "saves", "logs", ".vs"}
PRIVATE_SUFFIXES = {".pfx", ".pem", ".key", ".p12", ".user", ".log", ".tmp", ".bak", ".pyc", ".dmp"}
PRIVATE_FILES = {"save.json", "title-options.json", "credentials.json", "secrets.json", ".env",
                 "id_rsa", "id_ed25519", "core"}
PUBLISH_EXCLUSIONS = {".cs", ".csproj", ".props", ".targets", ".mgcb", ".spritefont", ".pdb"}
NATIVES = {
    "linux-x64": ("CCChaos.Game", "libhostfxr.so", "libhostpolicy.so", "libcoreclr.so", "libSDL2-2.0.so.0", "libopenal.so"),
    "win-x64": ("CCChaos.Game.exe", "hostfxr.dll", "hostpolicy.dll", "coreclr.dll", "SDL2.dll", "openal.dll"),
}


def require(condition, reason):
    if not condition:
        raise ValueError(reason)


def version_valid(version):
    pattern = r"(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)(?:\.(?:0|[1-9][0-9]*))?(?:-([0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*))?"
    match = re.fullmatch(pattern, version)
    return len(version) <= 64 and match is not None and (
        not match[1] or not any(part.isdecimal() and len(part) > 1 and part[0] == "0" for part in match[1].split(".")))


def json_file(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def git(root, *args):
    return subprocess.check_output(["git", "-C", str(root), *args], stderr=subprocess.DEVNULL)


def snapshot(root, dest):
    root, dest = Path(root).resolve(), Path(dest)
    try:
        # Exige a raiz real. Uma exportação de fontes recebe proveniência desconhecida.
        if Path(os.fsdecode(git(root, "rev-parse", "--show-toplevel").rstrip())).resolve() != root:
            raise ValueError("A publicação precisa partir da raiz do projeto.")
        head = git(root, "rev-parse", "HEAD").decode().strip()
        dirty = bool(git(root, "status", "--porcelain", "--untracked-files=normal"))
        sources = [Path(os.fsdecode(p)) for p in git(root, "ls-files", "-z", "--cached", "--others",
                                                    "--exclude-standard", "--", "src").split(b"\0") if p]
    except subprocess.CalledProcessError:
        head, dirty = None, None
        sources = [p.relative_to(root) for p in (root / "src").rglob("*") if not p.is_dir() or p.is_symlink()]
    sources += [Path(p) for p in ROOT_INPUTS if (root / p).is_file()]
    filters = sorted(set(sources), key=lambda p: p.as_posix())
    dest.mkdir()
    fingerprint = hashlib.sha256()
    for rel in filters:
        if rel.name.lower() in PRIVATE_FILES or rel.suffix.lower() in PRIVATE_SUFFIXES or any(
                part.lower() in PRIVATE_DIRS for part in rel.parts):
            continue
        source = root / rel
        if not source.exists() and not source.is_symlink():
            continue
        require(not any((root / Path(*rel.parts[:i])).is_symlink() for i in range(1, len(rel.parts) + 1)),
                f"Link não permitido na entrada: {rel}")
        require(source.is_file(), f"Entrada não regular: {rel}")
        target = dest / rel
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(source, target)
        fingerprint.update(os.fsencode(rel.as_posix()) + b"\0" + bytes.fromhex(hash_path(target)))
    json_file(dest / "release-inputs.json", {
        "head": head, "dirty": dirty, "sourceSha256": fingerprint.hexdigest(),
    })


def destination(root, requested, version):
    require(version_valid(version), "Use uma versão numérica como 0.2.7.2 ou 0.24.0-dev.3, sem metadados +build no nome do arquivo.")
    root, requested = Path(root).resolve(), Path(requested).absolute()
    final = requested.resolve()
    require(not os.path.lexists(requested) and not final.exists(), "O destino já existe.")
    require(not final.is_relative_to(root) or final.is_relative_to(root / "artifacts") and final != root / "artifacts",
            "Dentro do repositório, use uma saída sob artifacts/.")
    home_data = Path.home() / ".local/share/CCChaos/Demo"
    xdg = Path(os.environ.get("XDG_DATA_HOME", ""))
    personal = [home_data, xdg / "CCChaos/Demo"] if xdg.is_absolute() else [home_data]
    require(all(not final.is_relative_to(p.resolve()) for p in personal), "A saída cruza a raiz pessoal de partidas.")
    require(not any((parent / name).exists() for parent in final.parents
                    for name in ("save.json", "profiles", "title-options.json")), "A saída cruza um catálogo ou slot de saves.")
    print(final)


def hash_path(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def safe_name(name):
    parts = name.split("/")
    require(all(part and part not in (".", "..") and not part.endswith((".", " "))
                and not re.fullmatch(r"(?i:CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])", part.split(".")[0].rstrip())
                for part in parts)
            and not any(ch in name for ch in '\\<>:"|?*') and not any(ord(ch) < 32 for ch in name),
            f"Nome inseguro no pacote: {name!r}")
    require(not any(p.lower() in PRIVATE_DIRS for p in parts)
            and parts[-1].lower() not in PRIVATE_FILES
            and Path(parts[-1]).suffix.lower() not in PRIVATE_SUFFIXES | PUBLISH_EXCLUSIONS,
            f"Arquivo de desenvolvimento ou pessoal no pacote: {name}")


def binary_machine(header, rid):
    if rid == "linux-x64":
        return header[:6] == b"\x7fELF\x02\x01" and header[18:20] == b"\x3e\x00"
    if header[:2] != b"MZ" or len(header) < 64:
        return False
    offset = struct.unpack_from("<I", header, 60)[0]
    return header[offset:offset + 6] == b"PE\0\0\x64\x86"


def metadata(package, rid, version, inputs, sdk, runtime, assembly_version):
    data = json.loads(Path(inputs).read_text())
    options = json.loads((package / "CCChaos.Game.runtimeconfig.json").read_text())["runtimeOptions"]
    deps = json.loads((package / "CCChaos.Game.deps.json").read_text())
    data.update({
        "version": version, "assemblyVersion": assembly_version, "rid": rid, "sdk": sdk, "tfm": options["tfm"], "runtime": runtime,
        "monogame": next(key.split("/")[1] for key in deps["libraries"] if key.startswith("MonoGame.Framework.DesktopGL/")),
    })
    json_file(package / "release.json", data)


def pack(package, rid, version, inputs, sdk, runtime, assembly_version):
    package = Path(package)
    require(package.name == f"CCChaos-{version}-{rid}", "Nome de pasta divergente.")
    metadata(package, rid, version, inputs, sdk, runtime, assembly_version)
    records = {}
    for path in sorted(package.rglob("*")):
        rel = path.relative_to(package).as_posix()
        safe_name(rel)
        require(not path.is_symlink(), f"Link no publish: {rel}")
        if path.is_dir():
            continue
        require(path.is_file() and rel != MANIFEST, f"Entrada inesperada: {rel}")
        records[rel] = {"bytes": path.stat().st_size, "sha256": hash_path(path)}
    json_file(package / MANIFEST, records)
    if rid == "linux-x64":
        archive = package.with_suffix(package.suffix + ".tar.gz")
        with tarfile.open(archive, "x:gz", compresslevel=6) as payload:
            for rel in sorted(records.keys() | {MANIFEST}):
                payload.add(package / rel, arcname=f"{package.name}/{rel}", recursive=False)
    else:
        archive = package.with_suffix(package.suffix + ".zip")
        with zipfile.ZipFile(archive, "x", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as payload:
            for rel in sorted(records.keys() | {MANIFEST}):
                payload.write(package / rel, f"{package.name}/{rel}")
    verify(archive)
    return archive


def verify(archive):
    records, essentials, seen = {}, {}, set()
    root = None
    host_executable = False
    directories = {}

    with contextlib.ExitStack() as stack:
        if str(archive).endswith(".tar.gz"):
            rid = "linux-x64"
            payload = stack.enter_context(tarfile.open(archive, "r:gz"))
            entries = ((m.name, m.size, m.mode, m.isfile(), lambda m=m: payload.extractfile(m)) for m in payload)
        elif str(archive).endswith(".zip"):
            rid = "win-x64"
            payload = stack.enter_context(zipfile.ZipFile(archive))
            entries = ((m.filename, m.file_size, m.external_attr >> 16,
                        not m.is_dir() and stat.S_IFMT(m.external_attr >> 16) in (0, stat.S_IFREG),
                        lambda m=m: payload.open(m)) for m in payload.infolist())
        else:
            raise ValueError("Use .tar.gz ou .zip.")
        required = {"CCChaos.Game.dll", "CCChaos.Engine.dll", "CCChaos.Game.runtimeconfig.json",
                    "CCChaos.Game.deps.json", "release.json", "DOTNET-LICENSE.txt", "DOTNET-NOTICES.txt",
                    "DEPENDENCY-NOTICES.txt", "LEIA-ME.md", MANIFEST, *NATIVES[rid]}
        for name, length, mode, regular, open_entry in entries:
            safe_name(name)
            first, sep, rel = name.partition("/")
            root = root or first
            require(regular and sep and first == root, f"Entrada fora da raiz única ou não regular: {name}.")
            key = rel.casefold()
            require(key not in seen, f"Colisão de nomes: {name}.")
            seen.add(key)
            parts = rel.split("/")
            for size in range(1, len(parts)):
                parent = "/".join(parts[:size])
                key = parent.casefold()
                require(key not in seen and directories.setdefault(key, parent) == parent,
                        f"Colisão de nomes de diretório: {name}.")
            require(rel.casefold() not in directories, f"Arquivo colide com diretório: {name}.")
            with open_entry() as stream:
                if rel in NATIVES[rid]:
                    require(binary_machine(stream.read(4096), rid), f"Binário inesperado: {name}.")
                    stream.seek(0)
                    if rel == NATIVES[rid][0]:
                        host_executable = bool(mode & 0o111)
                if rel in (MANIFEST, "release.json", "CCChaos.Game.deps.json", "CCChaos.Game.runtimeconfig.json"):
                    require(length <= 2 * 1024 * 1024, f"Metadado muito grande: {name}.")
                    data = stream.read()
                    essentials[rel] = json.loads(data)
                    if rel != MANIFEST:
                        records[rel] = {"bytes": length, "sha256": hashlib.sha256(data).hexdigest()}
                else:
                    records[rel] = {"bytes": length, "sha256": hashlib.file_digest(stream, "sha256").hexdigest()}
    all_files = set(records) | ({MANIFEST} if MANIFEST in essentials else set())
    require(required <= all_files, f"Arquivos obrigatórios ausentes: {sorted(required - all_files)}")
    require(essentials[MANIFEST] == records, "Manifesto divergente do archive.")
    info = essentials["release.json"]
    require(version_valid(info["version"]) and info["rid"] == rid and root == f"CCChaos-{info['version']}-{rid}",
            "Identidade do pacote divergente.")
    require(rid != "linux-x64" or host_executable, "Apphost Linux sem permissão de execução.")
    options = essentials["CCChaos.Game.runtimeconfig.json"]["runtimeOptions"]
    require(options["tfm"] == info["tfm"] and {"name": "Microsoft.NETCore.App", "version": info["runtime"]}
            in options["includedFrameworks"] and "framework" not in options, "Runtime autocontido divergente.")
    dependencies = essentials["CCChaos.Game.deps.json"]
    target = dependencies["runtimeTarget"]["name"]
    require(target.endswith("/" + rid), "RID divergente no deps.json.")
    for library in dependencies["targets"][target].values():
        for asset in library.get("native", {}):
            require(("/" not in asset or asset.startswith(f"runtimes/{rid}/native/"))
                    and asset.rsplit("/", 1)[-1] in all_files,
                    f"Artefato nativo ausente ou de outro RID: {asset}")
    require(any(name.startswith("Content/") and name.endswith(".xnb") for name in records)
            and any(name.startswith("Content/Data/") and name.endswith(".json") for name in records), "Conteúdo ausente.")
    return info


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)
    for command, arguments in {"snapshot": ("root", "dest"), "destination": ("root", "requested", "version"),
                               "pack": ("package", "rid", "version", "inputs", "sdk", "runtime", "assembly_version"),
                               "verify": ("archive",)}.items():
        handler = sub.add_parser(command)
        for argument in arguments:
            handler.add_argument(argument, choices=RIDS if argument == "rid" else None)
    args = vars(parser.parse_args())
    command = args.pop("command")
    try:
        answer = globals()[command](**args)
        if answer is not None:
            print(answer if isinstance(answer, Path) else json.dumps(answer, ensure_ascii=False))
    except (ValueError, OSError, KeyError, TypeError, StopIteration, tarfile.TarError, zipfile.BadZipFile) as exc:
        parser.exit(1, f"Falha de distribuição: {exc}\n")


if __name__ == "__main__":
    main()
