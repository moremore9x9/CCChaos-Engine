"""Provas locais do empacotador, sem baixar runtimes ou iniciar o jogo."""
import io
from pathlib import Path
import subprocess
import sys
import tarfile
import tempfile
import unittest
import zipfile

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "scripts"))
from release_package import destination, snapshot, verify, version_valid


class ReleasePipelineTests(unittest.TestCase):
    def test_development_version_and_invalid_paths(self):
        self.assertTrue(version_valid("0.23.0-dev.2"))
        self.assertTrue(version_valid("0.2.7.2"))
        for invalid in ("../release", "01.23.0", "0.23", "0.23.0.01", "0.23.0-dev.01", "0.23.0-dev/a", "0.23.0+label"):
            self.assertFalse(version_valid(invalid))

    def test_conflicts_are_refused_without_touching_the_previous_output(self):
        with tempfile.TemporaryDirectory() as temp:
            previous = Path(temp) / "Pacote anterior"
            previous.mkdir()
            marker = previous / "SHA256SUMS"
            marker.write_bytes(b"preservar")
            result = subprocess.run(["bash", str(ROOT / "scripts/publish.sh"), "--output", str(previous)],
                                    cwd=temp, capture_output=True, check=False)
            self.assertEqual(2, result.returncode)
            self.assertEqual(b"preservar", marker.read_bytes())
            self.assertEqual([previous], list(Path(temp).iterdir()))

    def test_project_and_save_directories_are_protected(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp) / "source"
            root.mkdir()
            with self.assertRaisesRegex(ValueError, "repositório"):
                destination(root, root / "src" / "saida", "0.23.0-dev.1")
            data = Path(temp) / "saves"
            data.mkdir()
            (data / "title-options.json").write_bytes(b"{}")
            with self.assertRaisesRegex(ValueError, "catálogo"):
                destination(root, data / "saida", "0.23.0-dev.1")

    def test_export_snapshot_includes_new_source_and_omits_private_files(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp) / "cópia fonte"
            project = root / "src" / "Projeto"
            project.mkdir(parents=True)
            (project / "NovaClasse.cs").write_bytes(b"class NovaClasse {}")
            (project / "save.json").write_bytes(b"sintetico")
            (project / "bin").mkdir()
            (project / "bin" / "old.dll").write_bytes(b"obsoleto")
            out = Path(temp) / "snapshot"
            snapshot(root, out)
            self.assertEqual(b"class NovaClasse {}", (out / "src/Projeto/NovaClasse.cs").read_bytes())
            self.assertFalse((out / "src/Projeto/save.json").exists())
            self.assertFalse((out / "src/Projeto/bin").exists())
            self.assertIn('"head": null', (out / "release-inputs.json").read_text())

    def test_source_snapshot_refuses_symlink(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp) / "source"
            (root / "src").mkdir(parents=True)
            (root / "src/Link.cs").symlink_to(Path(temp) / "ausente")
            with self.assertRaisesRegex(ValueError, "Link"):
                snapshot(root, Path(temp) / "snapshot")

    def test_archive_rejects_traversal_and_case_collisions(self):
        with tempfile.TemporaryDirectory() as temp:
            attack = Path(temp) / "paths.zip"
            with zipfile.ZipFile(attack, "w") as archive:
                archive.writestr("release/../intruso", b"fixture")
            with self.assertRaisesRegex(ValueError, "Nome inseguro"):
                verify(attack)
            for first, second in [("Data/Map.json", "Data/map.json"), ("Data/A.json", "data/B.json")]:
                with zipfile.ZipFile(attack, "w") as archive:
                    archive.writestr("release/" + first, b"a")
                    archive.writestr("release/" + second, b"b")
                with self.assertRaisesRegex(ValueError, "Colisão"):
                    verify(attack)

    def test_tar_rejects_links_expected_files_and_private_paths(self):
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp) / "fake.tar.gz"
            for member, reason in [("release/link", "não regular"), ("release/README", "ausentes"),
                                   ("release/profiles/id/save.json", "pessoal")]:
                with tarfile.open(path, "w:gz") as archive:
                    entry = tarfile.TarInfo(member)
                    if member.endswith("link"):
                        entry.type = tarfile.SYMTYPE
                        entry.linkname = "../other"
                    archive.addfile(entry, io.BytesIO(b""))
                with self.assertRaisesRegex(ValueError, reason):
                    verify(path)


if __name__ == "__main__":
    unittest.main()
