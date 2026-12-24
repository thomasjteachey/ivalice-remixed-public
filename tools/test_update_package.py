from __future__ import annotations

import json
import re
import sys
import tempfile
import tomllib
import unittest
import zipfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import update_package as up

MOD = "fftivc.gameplay.example"


def build(root: Path, version: str = "0.9.120+remixed.1.2.64.23") -> Path:
    """A small built mod folder."""
    folder = root / "mod" / MOD
    (folder / "FFTIVC" / "data").mkdir(parents=True)
    (folder / "FFTIVC" / "data" / "table.bin").write_bytes(bytes(range(200)))
    (folder / "Example.dll").write_bytes(b"code" * 100)
    (folder / "ModConfig.json").write_text(json.dumps({
        "ModId": MOD, "ModName": "Example", "ModDescription": "An example.", "ModVersion": version,
        "ReleaseMetadataFileName": f"{MOD}.ReleaseMetadata.json",
        "PluginData": up.update_source(MOD)}), encoding="utf-8")
    return folder


def combine(root: Path, folder: Path, version: str) -> Path:
    """The release's combined zip: the mod's folder at its top."""
    combined = root / f"IvaliceReMixed-{version}.zip"
    with zipfile.ZipFile(combined, "w", zipfile.ZIP_DEFLATED) as z:
        for file in sorted(folder.rglob("*")):
            if file.is_file():
                z.write(file, Path(MOD) / file.relative_to(folder))
    return combined


class HashTests(unittest.TestCase):
    def test_known_values(self) -> None:
        # xxHash64, seed 0: the reference implementation's
        for data, value in ((b"", 0xEF46DB3751D8E999), (b"a", 0xD24EC4F1A98C6E5B), (b"abc", 0x44BC2CF5AD770999),
                            (b"xxhash", 0x32DD38952C4BC720)):
            self.assertEqual(up.xxh64(data), value)

    def test_an_installed_mods_own_hashes(self) -> None:
        """The hashes Reloaded-II's publisher wrote for the shared hooks mod are this function's: every length's path
        (stripes, 8, 4 and single bytes) on real files."""
        local = up.ROOT / "local.toml"
        mods = tomllib.loads(local.read_text(encoding="utf-8")).get("target", {}).get("reloaded_mods") if local.is_file() else None
        folder = Path(mods) / "reloaded.sharedlib.hooks" if mods else None
        if not folder or not (folder / up.PACKAGE_METADATA).is_file():
            self.skipTest("no Reloaded-II Mods folder with reloaded.sharedlib.hooks (local.toml's target.reloaded_mods)")
        listed = json.loads((folder / up.PACKAGE_METADATA).read_text(encoding="utf-8-sig"))["Hashes"]["Files"]
        checked = 0
        for file in listed:
            path = folder / file["RelativePath"]
            if path.is_file() and path.name != "ModConfig.json":  # Reloaded-II rewrites an installed mod's config
                self.assertEqual(up.xxh64(path.read_bytes()), file["Hash"], file["RelativePath"])
                checked += 1
        self.assertGreater(checked, 10)


class PackageTests(unittest.TestCase):
    def test_a_package_lists_every_file_and_checks_against_its_release(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            folder = build(root)
            archive, release = up.write(folder, root / "update")
            with zipfile.ZipFile(archive) as z:
                names = set(z.namelist())
                listed = json.loads(z.read(up.PACKAGE_METADATA))
                self.assertEqual(json.loads(z.read("ModConfig.json"))["PluginData"]["GitHubRelease"], {
                    "UserName": "thomasjteachey", "RepositoryName": "ivalice-remixed-public", "UseReleaseTag": False,
                    "AssetFileName": f"{MOD}.update.zip"})
            # the mod's files at the zip's top, not in a folder, with the list among them
            self.assertEqual(names, {"ModConfig.json", "Example.dll", "FFTIVC/data/table.bin", up.PACKAGE_METADATA})
            self.assertEqual((listed["Type"], listed["Version"]), (0, "0.9.120"))
            self.assertEqual({f["RelativePath"]: f["Hash"] for f in listed["Hashes"]["Files"]}, {
                "ModConfig.json": up.xxh64((folder / "ModConfig.json").read_bytes()),
                "Example.dll": up.xxh64(b"code" * 100),
                "FFTIVC\\data\\table.bin": up.xxh64(bytes(range(200)))})
            self.assertEqual(json.loads(release.read_text(encoding="utf-8"))["Releases"],
                             [{"ReleaseType": 0, "FileName": archive.name, "Version": "0.9.120"}])
            self.assertEqual(up.check(root / "update", "0.9.120", combine(root, folder, "0.9.120"), MOD), [archive, release])

    def test_a_package_of_another_build_is_refused(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            folder = build(root)
            up.write(folder, root / "update")
            with self.assertRaises(SystemExit) as wrong_version:
                up.check(root / "update", "0.9.121", combine(root, folder, "0.9.121"), MOD)
            self.assertIn("not the release's 0.9.121", str(wrong_version.exception))
            (folder / "Example.dll").write_bytes(b"newer" * 80)  # the release's zip was built after the package
            with self.assertRaises(SystemExit) as stale:
                up.check(root / "update", "0.9.120", combine(root, folder, "0.9.120"), MOD)
            self.assertIn("build the package again", str(stale.exception))

    def test_a_mod_with_its_own_version_isnt_held_to_the_releases(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            folder = build(root, version="1.0.2")
            written = up.write(folder, root / "update")
            self.assertEqual(up.check(root / "update", "0.9.120", combine(root, folder, "0.9.120")), written)

    def test_a_source_read_from_the_tag_is_refused(self) -> None:
        """Reloaded-II 1.31.0 finds no version in a tag like v0.9.120, so a config that says to read the tag (as
        0.9.120's did) would never be offered an update."""
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            folder = build(root)
            config = json.loads((folder / "ModConfig.json").read_text(encoding="utf-8"))
            config["PluginData"]["GitHubRelease"]["UseReleaseTag"] = True
            (folder / "ModConfig.json").write_text(json.dumps(config), encoding="utf-8")
            up.write(folder, root / "update")
            with self.assertRaises(SystemExit) as by_tag:
                up.check(root / "update", "0.9.120", combine(root, folder, "0.9.120"), MOD)
            self.assertIn("update source", str(by_tag.exception))

    def test_a_mod_without_the_update_source_gets_no_package(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            folder = build(root)
            config = json.loads((folder / "ModConfig.json").read_text(encoding="utf-8"))
            del config["PluginData"]
            (folder / "ModConfig.json").write_text(json.dumps(config), encoding="utf-8")
            with self.assertRaises(SystemExit):
                up.write(folder, root / "update")

    def test_what_an_update_leaves_in_the_folder(self) -> None:
        kept = [re.compile(k, re.IGNORECASE) for k in up.KEPT]
        for path, stays in (("crash.txt", True), ("DEV-MENU", True), ("Data\\crash.txt", True),
                            ("FFTIVC\\data\\old-table.bin", False), ("not-crash.txt", False), ("crash.txt.bak", False)):
            self.assertEqual(any(k.search(path) for k in kept), stays, path)


if __name__ == "__main__":
    unittest.main()
