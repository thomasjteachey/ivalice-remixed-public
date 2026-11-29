"""Builds at once in two worktrees, which share one work/ folder (a link to the main checkout's).

    python -I tools/test_parallel_builds.py unpack
        The shared extract cache (build_mod.unpack_once) under several processes at once, with a slow fake FF16Tools in
        a temporary work/: each file is unpacked once, and no reader sees half of one. Seconds, no game files needed.

    python -I tools/test_parallel_builds.py builds OTHER_ROOT [build_mod options]
        build_mod.py in this checkout and in OTHER_ROOT (another worktree of the same commit) alone, one after the
        other, then both started at the same moment: both must finish, and each one's mod must be the same files, byte
        for byte, as it built alone. Takes about three builds' time. Installs nothing.

A 2026-11-28 build failed with "no such table: ScionFiles": the build's tables were rebuilt in work/remaster/build,
where another worktree's build deleted and rewrote them mid-read. They're in each worktree's mod/build-work now
(remixed.BUILD_WORK), and the extract cache is filled under a lock, each file renamed in whole.
"""

from __future__ import annotations

import hashlib
import subprocess
import sys
import tempfile
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
MODS = ("fftivc.gameplay.ivaliceremixed", "fftivc.utility.eventinstructionupgrade")

# One process of the unpack test: build_mod with its work/ in a temporary folder and a fake FF16Tools that writes each
# file slowly, in pieces (a half-written file would show), and logs each run.
CHILD = r'''
import sys, time
from pathlib import Path
sys.path.insert(0, sys.argv[1])
import build_mod
work, start, me = Path(sys.argv[2]), float(sys.argv[3]), sys.argv[4]
build_mod.WORK = work
build_mod.EXTRACT = work / "remaster" / "extract" / "enhanced"
BODY = {"nxd/a.nxd": b"A" * 4000, "nxd/b.nxd": b"B" * 4000, "fftpack/c.bin": b"C" * 4000}

def fake(cfg, verb, _i, source, *rest):
    out = Path(rest[-1])
    with open(work / "runs.log", "a") as log:
        log.write(f"{verb} {Path(source).name} {rest[1] if verb == 'unpack' else '*'}\n")
    names = [rest[1]] if verb == "unpack" else list(BODY)
    for name in names:
        path = out / name
        path.parent.mkdir(parents=True, exist_ok=True)
        with open(path, "wb") as f:
            for k in range(0, len(BODY[name]), 500):
                f.write(BODY[name][k:k + 500])
                f.flush()
                time.sleep(0.02)

build_mod.ff16tools = fake
cfg = {"target": {"tic_dir": str(work / "game")}}
while time.time() < start:
    time.sleep(0.001)
bad = []
if me == "reader":  # reads the moment a file shows up, without asking unpack_once
    for name in BODY:
        path = build_mod.EXTRACT / name
        while not path.exists() and time.time() < start + 60:
            time.sleep(0.001)
        if not path.exists():
            bad.append(f"{name} never showed")
        elif path.read_bytes() != BODY[name]:
            bad.append(f"{name} half-written when it showed")
else:
    got = build_mod.unpack_once(cfg, "0004.pac", "nxd/a.nxd").read_bytes()
    if got != BODY["nxd/a.nxd"]:
        bad.append("nxd/a.nxd not whole")
    build_mod.unpack_once(cfg, "0002.pac", done=lambda: all((build_mod.EXTRACT / n).exists() for n in BODY))
    for name in BODY:
        if (build_mod.EXTRACT / name).read_bytes() != BODY[name]:
            bad.append(f"{name} not whole after the whole pack")
print("; ".join(bad) or "ok")
'''


def test_unpack(processes: int = 6) -> bool:
    with tempfile.TemporaryDirectory() as temp:
        work = Path(temp) / "work"
        work.mkdir()
        start = time.time() + 3  # after every process has imported build_mod
        roles = ["build"] * processes + ["reader"]
        runs = [subprocess.Popen([sys.executable, "-I", "-c", CHILD, str(HERE), str(work), str(start), role],
                                 stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True) for role in roles]
        results = [(role, run.communicate()[0].strip(), run.returncode) for role, run in zip(roles, runs)]
        log = (work / "runs.log").read_text().splitlines() if (work / "runs.log").exists() else []
        leftovers = [p.name for p in (work / "remaster" / "extract").iterdir() if p.name != "enhanced"]
        leftovers += [p.name for p in (work / "remaster" / "extract").rglob("*.part")]
    good = True
    for k, (role, out, code) in enumerate(results):
        last = out.splitlines()[-1] if out else ""
        if code or last != "ok":
            good = False
            print(f"  process {k} ({role}): exit {code}: {out}")
    # Each file unpacked once: nxd/a.nxd on its own, then the whole pack once (the others wait on the lock).
    if sorted(log) != sorted(["unpack 0004.pac nxd/a.nxd", "unpack-all 0002.pac *"]):
        good = False
        print(f"  FF16Tools ran {len(log)} times, not twice: {log}")
    if leftovers:
        good = False
        print(f"  left behind: {leftovers}")
    print(f"unpack: {processes} builds and a reader at once: " + ("passed" if good else "FAILED"))
    return good


def digest(root: Path) -> dict[str, str]:
    files = {}
    for mod in MODS:
        for path in sorted((root / "mod" / mod).rglob("*")):
            if path.is_file():
                files[path.relative_to(root / "mod").as_posix()] = hashlib.sha1(path.read_bytes()).hexdigest()
    return files


def build(roots: list[Path], options: list[str], label: str) -> list[int]:
    """build_mod.py in each root, all started at once; each one's output into its mod/parallel-test-<label>.log."""
    runs = []
    for root in roots:
        log = open(root / "mod" / f"parallel-test-{label}.log", "w", encoding="utf-8")
        runs.append((subprocess.Popen([sys.executable, "-I", str(root / "tools" / "build_mod.py"), *options],
                                      cwd=root, stdout=log, stderr=subprocess.STDOUT), log))
    codes = []
    for run, log in runs:
        codes.append(run.wait())
        log.close()
    return codes


def compare(name: str, alone: dict[str, str], together: dict[str, str]) -> bool:
    missing, extra = sorted(alone.keys() - together.keys()), sorted(together.keys() - alone.keys())
    changed = sorted(k for k in alone.keys() & together.keys() if alone[k] != together[k])
    for what, paths in (("missing", missing), ("extra", extra), ("different", changed)):
        if paths:
            print(f"  {name}: {len(paths)} file(s) {what}: {', '.join(paths[:8])}")
    return not (missing or extra or changed)


def test_builds(other: Path, options: list[str]) -> bool:
    roots = [ROOT, other.resolve()]
    for root in roots:
        (root / "mod").mkdir(exist_ok=True)
        if not (root / "tools" / "build_mod.py").is_file():
            sys.exit(f"{root} isn't a checkout of this repo")
    alone = {}
    for k, root in enumerate(roots):
        began = time.time()
        code, = build([root], options, f"alone{k}")
        print(f"alone in {root.name}: exit {code}, {time.time() - began:.0f} s")
        if code:
            sys.exit(f"the build alone failed: see {root / 'mod' / f'parallel-test-alone{k}.log'}")
        alone[root] = digest(root)
    began = time.time()
    codes = build(roots, options, "together")
    print(f"together: exits {codes}, {time.time() - began:.0f} s")
    good = not any(codes)
    for k, (root, code) in enumerate(zip(roots, codes)):
        if code:
            print(f"  {root.name} failed: see {root / 'mod' / 'parallel-test-together.log'}")
        same = compare(root.name, alone[root], digest(root))
        good &= same
        print(f"  {root.name}: {len(alone[root])} files, " + ("the same as alone" if same else "NOT the same as alone"))
    # The code mod's DLLs and PDBs carry their checkout's path, so only the data is compared across the two.
    data = [{k: v for k, v in alone[root].items() if not k.endswith((".dll", ".pdb"))} for root in roots]
    if data[0] != data[1]:
        print("  (the two checkouts' data differs: different commits?)")
    print("builds: " + ("passed" if good else "FAILED"))
    return good


def main() -> None:
    if len(sys.argv) >= 2 and sys.argv[1] == "unpack":
        sys.exit(0 if test_unpack() else 1)
    if len(sys.argv) >= 3 and sys.argv[1] == "builds":
        sys.exit(0 if test_builds(Path(sys.argv[2]), sys.argv[3:]) else 1)
    sys.exit(__doc__)


if __name__ == "__main__":
    main()
