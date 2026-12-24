"""Reloaded-II update packages: what lets Reloaded-II offer a new release of the mod by itself.

    python -I tools/update_package.py            write both mods' packages from mod/ into mod/steam-deck/update/
    python -I tools/update_package.py --check 0.9.120    check them against mod/release/IvaliceReMixed-0.9.120.zip

Reloaded-II updates a mod from the source its ModConfig.json names under PluginData. Ours is the public repo's GitHub
releases (UPDATE_SOURCE; tools/build_mod.py writes it into both mods' configs), where each release carries, beside the
combined zip people download, for each of the two mods:

- `<mod id>.ReleaseMetadata.json`: the version on offer and its file's name. Reloaded-II reads it from the latest
  release (UseReleaseTag off). Not from the release's tag: Reloaded-II 1.31.0 takes a tag only when it is a bare
  version, and ours are `v0.9.120` (seen 2026-12-24 with its own resolver: by tag it found the FFT mod loader's 17
  versions, tagged `1.7.5`, and none of our 111; 0.9.120 shipped that way and so can't see a later version).
- `<mod id>.update.zip`: the mod's folder with its files at the zip's top and a `Sewer56.Update.Metadata.json` among
  them, listing every file with its hash. With that list Reloaded-II copies the new files in and deletes the installed
  ones the new version no longer has (but for KEPT), so a file a release drops doesn't stay behind and keep loading.
  A plain zip without the list would be copied over the old folder and nothing removed.

The formats are those of Sewer56.Update, the library Reloaded-II updates with (read 2026-12-24: its
GitHubReleaseResolver, PackageMetadata and ReleaseMetadata, and Reloaded-II's GitHubReleasesUpdateResolverFactory). A
hash is the file's xxHash64 (seed 0), as its DeltaPatchGenerator writes them; checked against the hashes in the
installed reloaded.sharedlib.hooks' own metadata (tools/test_update_package.py).
"""
from __future__ import annotations

import argparse
import json
import struct
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
UPDATE_SOURCE = ("thomasjteachey", "ivalice-remixed-public")
RELEASE_MOD = "fftivc.gameplay.ivaliceremixed"  # the mod whose version is the release's
PACKAGE_METADATA = "Sewer56.Update.Metadata.json"
# Files in an installed mod's folder that an update leaves alone though the package hasn't got them (regexes on the
# path inside the folder): the crash log the DLL writes beside itself, and a private build's developer marker.
KEPT = [r"(^|[\\/])crash\.txt$", r"(^|[\\/])DEV-MENU$"]

_M = (1 << 64) - 1
_P1, _P2, _P3, _P4, _P5 = (11400714785074694791, 14029467366897019727, 1609587929392839161, 9650029242287828579,
                           2870177450012600261)


def _rotl(x: int, r: int) -> int:
    return ((x << r) | (x >> (64 - r))) & _M


def xxh64(data: bytes) -> int:
    """xxHash64 of `data`, seed 0."""
    n = len(data)
    at = 0
    if n >= 32:
        v1, v2, v3, v4 = (_P1 + _P2) & _M, _P2, 0, (-_P1) & _M
        end = n - n % 32
        for a, b, c, d in struct.iter_unpack("<4Q", memoryview(data)[:end]):
            v1 = (v1 + a * _P2) & _M
            v1 = (((v1 << 31) | (v1 >> 33)) & _M) * _P1 & _M
            v2 = (v2 + b * _P2) & _M
            v2 = (((v2 << 31) | (v2 >> 33)) & _M) * _P1 & _M
            v3 = (v3 + c * _P2) & _M
            v3 = (((v3 << 31) | (v3 >> 33)) & _M) * _P1 & _M
            v4 = (v4 + d * _P2) & _M
            v4 = (((v4 << 31) | (v4 >> 33)) & _M) * _P1 & _M
        at = end
        h = (_rotl(v1, 1) + _rotl(v2, 7) + _rotl(v3, 12) + _rotl(v4, 18)) & _M
        for v in (v1, v2, v3, v4):
            h = ((h ^ (_rotl(v * _P2 & _M, 31) * _P1 & _M)) * _P1 + _P4) & _M
    else:
        h = _P5
    h = (h + n) & _M
    while at + 8 <= n:
        k = _rotl(int.from_bytes(data[at:at + 8], "little") * _P2 & _M, 31) * _P1 & _M
        h = (_rotl(h ^ k, 27) * _P1 + _P4) & _M
        at += 8
    if at + 4 <= n:
        h = (_rotl(h ^ (int.from_bytes(data[at:at + 4], "little") * _P1 & _M), 23) * _P2 + _P3) & _M
        at += 4
    while at < n:
        h = _rotl(h ^ (data[at] * _P5 & _M), 11) * _P1 & _M
        at += 1
    h ^= h >> 33
    h = h * _P2 & _M
    h ^= h >> 29
    h = h * _P3 & _M
    return h ^ (h >> 32)


def update_source(mod_id: str) -> dict:
    """A mod's PluginData: its updates come from the public repo's releases, the version on offer the one in its
    release metadata on the latest release (never the tag: see above)."""
    user, repository = UPDATE_SOURCE
    return {"GitHubRelease": {"UserName": user, "RepositoryName": repository, "UseReleaseTag": False,
                              "AssetFileName": package_name(mod_id)}}


def package_name(mod_id: str) -> str:
    return f"{mod_id}.update.zip"


def release_version(mod_version: str) -> str:
    """The version Reloaded-II compares: a ModVersion without its build metadata ("0.9.120+remixed.1.2.64.23")."""
    return mod_version.split("+", 1)[0]


def write(folder: Path, out: Path) -> list[Path]:
    """The update package and the release metadata of the mod built in `folder`, into `out`."""
    config = json.loads((folder / "ModConfig.json").read_text(encoding="utf-8-sig"))
    mod_id, version = config["ModId"], release_version(config["ModVersion"])
    metadata_name = config["ReleaseMetadataFileName"]
    source = config.get("PluginData", {}).get("GitHubRelease")
    if not source or source.get("AssetFileName") != package_name(mod_id):
        sys.exit(f"{folder.name}: its ModConfig.json names no update source for {package_name(mod_id)}; "
                 "Reloaded-II would never look for this package")
    out.mkdir(parents=True, exist_ok=True)
    files = sorted(f for f in folder.rglob("*") if f.is_file() and f.name not in (PACKAGE_METADATA, metadata_name))
    hashes = []
    archive = out / package_name(mod_id)
    with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED) as z:
        for file in files:
            data = file.read_bytes()
            relative = file.relative_to(folder)
            hashes.append({"RelativePath": str(relative).replace("/", "\\"), "Hash": xxh64(data)})
            z.writestr(zipfile.ZipInfo.from_file(file, relative.as_posix()), data, zipfile.ZIP_DEFLATED)
        z.writestr(PACKAGE_METADATA, json.dumps({
            "ExtraData": None, "Type": 0, "Version": version, "Hashes": {"Files": hashes},
            "IgnoreRegexes": KEPT, "IncludeRegexes": None, "DeltaData": None}, separators=(",", ":")))
    release = out / metadata_name
    release.write_text(json.dumps({
        "Releases": [{"ReleaseType": 0, "FileName": archive.name, "Version": version}],
        "ExtraData": {"ModId": mod_id, "ModName": config["ModName"], "ModDescription": config["ModDescription"]},
    }, indent=2) + "\n", encoding="utf-8")
    return [archive, release]


def check(out: Path, version: str, combined: Path, release_mod: str = RELEASE_MOD) -> list[Path]:
    """The update files in `out` for the release `version`, checked against the release's combined zip: each mod
    folder in it has its package here, with the same files, its source read the way Reloaded-II can, and
    `release_mod`'s is this version. Returns them."""
    found = []
    with zipfile.ZipFile(combined) as whole:
        folders = sorted({name.split("/", 1)[0] for name in whole.namelist() if "/" in name})
        for mod_id in folders:
            archive = out / package_name(mod_id)
            if not archive.is_file():
                sys.exit(f"no {archive}: build the package first (tools/build_mod.py --package)")
            with zipfile.ZipFile(archive) as z:
                config = json.loads(z.read("ModConfig.json").decode("utf-8-sig"))
                listed = json.loads(z.read(PACKAGE_METADATA))
                ours = {i.filename: (i.CRC, i.file_size) for i in z.infolist() if i.filename != PACKAGE_METADATA}
            theirs = {i.filename.split("/", 1)[1]: (i.CRC, i.file_size) for i in whole.infolist()
                      if i.filename.startswith(mod_id + "/") and not i.is_dir()}
            if ours != theirs:
                changed = sorted(set(ours.items()) ^ set(theirs.items()))
                sys.exit(f"{archive.name} isn't {combined.name}'s {mod_id} ({len(changed)} entries differ, "
                         f"first {changed[0][0]}): build the package again")
            mod_version = release_version(config["ModVersion"])
            release = out / config["ReleaseMetadataFileName"]
            offered = json.loads(release.read_text(encoding="utf-8"))["Releases"]
            if [(r["FileName"], r["Version"]) for r in offered] != [(archive.name, mod_version)] \
                    or listed["Version"] != mod_version \
                    or {f["RelativePath"].replace("\\", "/") for f in listed["Hashes"]["Files"]} != set(ours):
                sys.exit(f"{release.name} and {archive.name} don't agree on {mod_id} {mod_version}")
            if config.get("PluginData", {}).get("GitHubRelease") != update_source(mod_id)["GitHubRelease"]:
                sys.exit(f"{archive.name}'s ModConfig.json doesn't name the update source as update_source() has it")
            if mod_id == release_mod and mod_version != version:
                sys.exit(f"{archive.name} is {mod_version}, not the release's {version}")
            found += [archive, release]
    if not found:
        sys.exit(f"{combined.name} holds no mod folder")
    return found


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    parser.add_argument("--check", metavar="VERSION", help="check the packages against that release's combined zip")
    args = parser.parse_args()
    out = ROOT / "mod" / "steam-deck" / "update"
    if args.check:
        for file in check(out, args.check, ROOT / "mod" / "release" / f"IvaliceReMixed-{args.check}.zip"):
            print(f"ok {file.relative_to(ROOT)}")
        return
    for folder in sorted((ROOT / "mod").glob("fftivc.*")):
        if (folder / "ModConfig.json").is_file():
            for file in write(folder, out):
                print(f"Wrote {file.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
