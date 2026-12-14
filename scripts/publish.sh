#!/usr/bin/env bash
set -euo pipefail

repository_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
helper="$repository_dir/scripts/release_package.py"
version=
target=both
output=
usage() {
    cat <<'TEXT'
Uso: scripts/publish.sh [--version VERSÃO] [--target linux|windows|both] [--output NOVO_DIRETÓRIO]
     scripts/publish.sh [NOVO_DIRETÓRIO]
Padrões: versão efetiva de Directory.Build.props, ambos os alvos, artifacts/release/<versão>.
Requer Bash, Python 3.11+, Git (para proveniência) e .NET SDK 10 compatível
com global.json no PATH (ou DOTNET_ROOT apontando para ele).
TEXT
}
while (($#)); do
    case "$1" in
        --help|-h) usage; exit 0 ;;
        --version|--target|--output)
            if (($# < 2)) || [[ -z "$2" || "$2" == --* ]]; then usage >&2; exit 2; fi
            case "$1" in
                --version) version="$2" ;;
                --target) target="$2" ;;
                --output) if [[ -n "$output" ]]; then usage >&2; exit 2; fi; output="$2" ;;
            esac
            shift 2 ;;
        -*) usage >&2; exit 2 ;;
        *) if [[ -n "$output" ]]; then usage >&2; exit 2; fi; output="$1"; shift ;;
    esac
done
case "$target" in
    linux) rids=(linux-x64) ;;
    windows) rids=(win-x64) ;;
    both) rids=(linux-x64 win-x64) ;;
    *) usage >&2; exit 2 ;;
esac
if [[ -n "${DOTNET_ROOT:-}" ]]; then
    dotnet="$DOTNET_ROOT/dotnet"
    if [[ ! -x "$dotnet" ]]; then printf 'DOTNET_ROOT inválido: %s\n' "$dotnet" >&2; exit 1; fi
    export PATH="$DOTNET_ROOT:$PATH"
elif command -v dotnet >/dev/null 2>&1; then
    dotnet="$(command -v dotnet)"
else
    printf 'SDK .NET não encontrado. Instale o .NET 10 ou defina DOTNET_ROOT.\n' >&2
    exit 1
fi
project="$repository_dir/src/CCChaos.Game/CCChaos.Game.csproj"
effective_version="$("$dotnet" msbuild "$project" -nologo -getProperty:Version)"
if [[ -z "$version" ]]; then
    version="$effective_version"
elif [[ "$version" != "$effective_version" ]]; then
    printf 'Versão solicitada (%s) diverge da versão efetiva do projeto (%s).\n' "$version" "$effective_version" >&2
    exit 2
fi
output="${output:-$repository_dir/artifacts/release/$version}"
if ! output="$(python3 "$helper" destination "$repository_dir" "$output" "$version")"; then exit 2; fi
runtime_version="${CCCHAOS_RUNTIME_VERSION:-10.0.14}"
if [[ ! "$runtime_version" =~ ^10\.0\.[0-9]+$ ]]; then
    printf 'Versão .NET 10 inválida: %s\n' "$runtime_version" >&2
    exit 2
fi

parent="$(dirname -- "$output")"
mkdir -p -- "$parent"
stage="$(mktemp -d "$parent/.ccchaos-publish.XXXXXXXX")"
cleanup() { [[ -d "$stage" ]] && rm -rf -- "$stage"; }
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM
python3 "$helper" snapshot "$repository_dir" "$stage/source"
mkdir -- "$stage/release"
# Mantém o cache HTTP da publicação dentro do staging, inclusive a auditoria NuGet.
export NUGET_HTTP_CACHE_PATH="$stage/nuget-http"
cd "$stage/source"
sdk="$("$dotnet" --version)"
"$dotnet" tool restore
assembly_version="$("$dotnet" msbuild "$project" -nologo -target:GetAssemblyVersion -getProperty:AssemblyVersion)"
source_revision="$(python3 -c 'import json; print(json.load(open("release-inputs.json"))["head"] or "")')"
for rid in "${rids[@]}"; do
    folder="$stage/release/CCChaos-$version-$rid"
    "$dotnet" publish "$project" -c Release -r "$rid" --self-contained true -o "$folder" \
        -p:RuntimeFrameworkVersion="$runtime_version" -p:PublishTrimmed=false \
        -p:PublishSingleFile=false -p:PublishAot=false -p:PublishReadyToRun=false \
        -p:DebugType=none -p:DebugSymbols=false -p:EnableSourceControlManagerQueries=false \
        -p:SourceRevisionId="$source_revision" -m:1
    package_root="$("$dotnet" msbuild "$project" -nologo -getProperty:NuGetPackageRoot)"
    runtime_pack="$package_root/microsoft.netcore.app.runtime.$rid/$runtime_version"
    cp -- "$runtime_pack/LICENSE.TXT" "$folder/DOTNET-LICENSE.txt"
    cp -- "$runtime_pack/THIRD-PARTY-NOTICES.TXT" "$folder/DOTNET-NOTICES.txt"
    cp -- "$repository_dir/scripts/release-readme.md" "$folder/LEIA-ME.md"
    if [[ "$rid" == linux-x64 ]]; then
        "$folder/CCChaos.Game" --validate-content
    elif [[ -x "$stage/release/CCChaos-$version-linux-x64/CCChaos.Game" ]]; then
        "$stage/release/CCChaos-$version-linux-x64/CCChaos.Game" --validate-content "$folder"
    else
        # Publicar só Windows ainda usa o validador de produção compilado para o host.
        "$dotnet" run --project "$project" -c Release -- --validate-content "$folder"
    fi
    python3 "$helper" pack "$folder" "$rid" "$version" "$PWD/release-inputs.json" "$sdk" "$runtime_version" "$assembly_version"
done
(
    cd "$stage/release"
    shopt -s nullglob
    archives=(CCChaos-*.tar.gz CCChaos-*.zip)
    sha256sum -- "${archives[@]}" > SHA256SUMS
)
# Renomeia o lote inteiro no mesmo filesystem. Em colisão, preserva toda saída existente.
mv -T --no-clobber -- "$stage/release" "$output"
if [[ -e "$stage/release" ]]; then printf 'O destino foi ocupado: %s\n' "$output" >&2; exit 2; fi
printf 'Publicação concluída: %s\n' "$output"
