"""Run quick cases on a second Windows PC (the laptop) from this one, over SSH: a second game for the test queue.

    python -I tools/laptop.py status                        # who holds the laptop's game, what runs there, its build
    python -I tools/laptop.py run --as SESSION --restart --location 24 tests/quick/laptop-smoke.txt
    python -I tools/laptop.py stop --as SESSION              # end its game and harness by PID, and write FREE
    python -I tools/laptop.py setup                         # once: Reloaded-II, the runtime, saves and configs

`run` takes quick_test.py's own arguments. It writes a TAKING line for SESSION in the laptop's game lock (and refuses
while another session holds it or anything of the game runs there), syncs this checkout's tools/*.py, tests/quick,
work/harness/saves and the built mods (mod/, as `build_mod.py --install` would copy them, so build first), checks the
installed DLLs and data against mod/, runs quick_test.py on the laptop's own desktop session (a scheduled task: an SSH
session reaches neither the GPU nor Steam), then ends the game, Reloaded-II and the harness by PID, brings the shots
and logs back to work/laptop/ (quick/CASE/*.png, out.txt, logs/) and writes FREE. Its exit code is quick_test's.

The machine's details live in local.toml (gitignored; this checkout's, else the main checkout's):

    [laptop]
    host = "laptop"                                  # an ssh alias with key login
    root = "C:/Projects/Gamedev/ivalice-remixed"     # the laptop's copy of the tools (not a git checkout)
    lock = "C:/.../game-lock-laptop.md"              # its game lock, beside the PC's

Reloaded-II, FF16Tools and the FFT mod loader sit at the same paths on the laptop as in this PC's local.toml.
"""
from __future__ import annotations

import argparse
import base64
import datetime
import hashlib
import io
import json
import os
import subprocess
import sys
import tarfile
import time
import tomllib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MOD_ID = "fftivc.gameplay.ivaliceremixed"
EIU_ID = "fftivc.utility.eventinstructionupgrade"
CHECKED = [f"{MOD_ID}/IvaliceRemixed.dll", f"{MOD_ID}/Data/patches.json", f"{MOD_ID}/remixed-scenarios.bin",
           f"{EIU_ID}/EventInstructionUpgrade.dll"]
TASK = "IvaliceRemixedQuickTest"
BACK = ROOT / "work" / "laptop"
GAME = "FINAL FANTASY TACTICS - The Ivalice Chronicles"
# What `run` stops on the laptop: the game, its launcher, and the harness's Python (by command line).
GAME_PROCESSES = ("$_.Name -eq 'FFT_enhanced.exe' -or $_.Name -eq 'Reloaded-II.exe' -or "
                  "($_.Name -match '^pythonw?\\.exe$' -and $_.CommandLine -match 'quick_test|harness\\.py|laptop\\.py')")


# ---- configuration and the lock -----------------------------------------------------------------------------------

def configs() -> list[dict]:
    found = []
    for path in [ROOT / "local.toml", main_checkout() / "local.toml"]:
        if path.is_file():
            found.append(tomllib.loads(path.read_text(encoding="utf-8")))
    return found


def main_checkout() -> Path:
    try:
        common = subprocess.run(["git", "rev-parse", "--path-format=absolute", "--git-common-dir"], cwd=ROOT,
                                check=True, capture_output=True, text=True).stdout.strip()
        return Path(common).parent
    except (OSError, subprocess.CalledProcessError):
        return ROOT


def settings() -> dict:
    for cfg in configs():
        if cfg.get("laptop"):
            laptop = dict(cfg["laptop"])
            laptop.setdefault("host", "laptop")
            laptop.setdefault("root", "C:/Projects/Gamedev/ivalice-remixed")
            laptop["tools"] = cfg.get("tools", {})
            laptop["target"] = cfg.get("target", {})
            return laptop
    sys.exit("Set [laptop] host, root and lock in local.toml (see tools/laptop.py's docstring).")


def holder(lock: Path) -> str | None:
    """The session holding the game by the lock's TAKING and FREE lines (None: free)."""
    held = None
    if lock.is_file():
        for line in lock.read_text(encoding="utf-8").splitlines():
            words = line.split()
            if len(words) > 4 and words[3] == "session":
                name = words[4].rstrip(",")
                if words[2] == "TAKING:":
                    held = name
                elif words[2] in ("FREE:", "WITHDRAWN:") and name == held:
                    held = None
    return held


def note(lock: Path, kind: str, text: str) -> None:
    lock.parent.mkdir(parents=True, exist_ok=True)
    if not lock.exists():
        lock.write_text("# Game lock for the laptop (one session holds its game and Reloaded-II install)\n\n",
                        encoding="utf-8")
    stamp = datetime.datetime.now().strftime("%Y-%m-%d %H:%M")
    with lock.open("a", encoding="utf-8") as f:
        f.write(f"{stamp} {kind}: {text}\n")


# ---- the laptop's side, through ssh -------------------------------------------------------------------------------

# A small encoded bootstrap reads the script from stdin and runs it as one block: nothing in the script needs quoting,
# and its length isn't bound by the command line (a long -EncodedCommand came out cut off there).
BOOTSTRAP = base64.b64encode(("[Console]::InputEncoding = [Text.Encoding]::UTF8; $ProgressPreference = 'SilentlyContinue'; "
                              "& ([scriptblock]::Create([Console]::In.ReadToEnd()))").encode("utf-16-le")).decode()


def ps(laptop: dict, script: str, check: bool = True, timeout: float | None = 120) -> str:
    """Run a PowerShell script on the laptop and return its output."""
    out = subprocess.run(["ssh", laptop["host"], f"powershell -NoProfile -NonInteractive -EncodedCommand {BOOTSTRAP}"],
                         input=script.encode("utf-8"), capture_output=True, timeout=timeout)
    stdout = out.stdout.decode("utf-8", errors="replace")
    if check and out.returncode:
        sys.exit(f"the laptop's script failed ({out.returncode}):\n{stdout}\n{out.stderr.decode(errors='replace')}")
    return stdout


def quote(text: str | Path) -> str:
    return "'" + str(text).replace("'", "''") + "'"


def put(laptop: dict, local: Path, remote: str) -> None:
    subprocess.run(["scp", "-q", str(local), f"{laptop['host']}:{remote.replace(chr(92), '/')}"], check=True)


def get(laptop: dict, remote: str, local: Path) -> None:  # (scp's download takes no backslashes in the path)
    subprocess.run(["scp", "-q", f"{laptop['host']}:{remote.replace(chr(92), '/')}", str(local)], check=True)


STAGE = "$stage = Join-Path $env:USERPROFILE 'ivr-stage'; New-Item -ItemType Directory -Force $stage | Out-Null\n"
MODS = ("$reloaded = Get-Content (Join-Path $env:APPDATA 'Reloaded-Mod-Loader-II\\ReloadedII.json') -Raw | "
        "ConvertFrom-Json; $mods = $reloaded.ModConfigDirectory\n")


def running(laptop: dict) -> list[str]:
    out = ps(laptop, f"Get-CimInstance Win32_Process | Where-Object {{ {GAME_PROCESSES} }} | "
                     "ForEach-Object { \"$($_.ProcessId) $($_.Name) $($_.CommandLine)\" }")
    return [line.strip() for line in out.splitlines() if line.strip()]


def kill(laptop: dict) -> list[str]:
    out = ps(laptop, f"Get-CimInstance Win32_Process | Where-Object {{ {GAME_PROCESSES} }} | ForEach-Object {{ "
                     "Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue; "
                     "\"$($_.ProcessId) $($_.Name)\" }\n"
                     f"Unregister-ScheduledTask -TaskName {TASK} -Confirm:$false -ErrorAction SilentlyContinue")
    return [line.strip() for line in out.splitlines() if line.strip()]


def kill_checked(laptop: dict, tries: int = 3) -> tuple[list[str], list[str]]:
    """kill(), then look again until nothing of the game is left (Stop-Process can return before a game has exited):
    what was stopped, and what is still running after the last try (empty: the laptop's game is free)."""
    stopped: list[str] = []
    left: list[str] = []
    for attempt in range(tries):
        stopped += [line for line in kill(laptop) if line not in stopped]
        time.sleep(2 + 3 * attempt)
        left = running(laptop)
        if not left:
            break
    return stopped, left


def not_stopped(lock: Path, session: str, left: list[str]) -> None:
    print("NOT stopped on the laptop, still running:\n  " + "\n  ".join(left))
    note(lock, "NOTE", f"session {session} could not stop the laptop's game ({'; '.join(left)} still running): "
                       "it is NOT free; no FREE written")


def digest(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()


def head() -> str:
    try:
        sha = subprocess.run(["git", "rev-parse", "--short", "HEAD"], cwd=ROOT, check=True, capture_output=True,
                             text=True).stdout.strip()
        dirty = subprocess.run(["git", "status", "--porcelain", "--untracked-files=no"], cwd=ROOT, check=True,
                               capture_output=True, text=True).stdout.strip()
        return sha + (" + uncommitted changes" if dirty else "")
    except (OSError, subprocess.CalledProcessError):
        return "unknown"


PLAYER_SAVES = "work/player-saves"


def player_saves(rest: list[str]) -> tuple[list[str], Path | None]:
    """quick_test's `--saves DIR` (a player's save files) as the laptop's copy's path, and DIR on this PC."""
    rest = list(rest)
    for i, arg in enumerate(rest):
        if arg == "--saves" and i + 1 < len(rest):
            folder = Path(rest[i + 1]).resolve()
            rest[i + 1] = PLAYER_SAVES
            return rest, folder
        if arg.startswith("--saves="):
            folder = Path(arg.split("=", 1)[1]).resolve()
            rest[i] = f"--saves={PLAYER_SAVES}"
            return rest, folder
    return rest, None


def sync(laptop: dict, request: dict, saves_from: Path | None = None) -> None:
    """This checkout's tools, cases, start saves and built mods to the laptop, the mods installed and checked; with
    saves_from, a player's save files too (to PLAYER_SAVES)."""
    for name in (MOD_ID, EIU_ID):
        if not (ROOT / "mod" / name / "ModConfig.json").is_file():
            sys.exit(f"mod/{name} isn't built: run tools/build_mod.py first (a full build)")
    buffer = io.BytesIO()
    with tarfile.open(fileobj=buffer, mode="w") as tar:
        for path in sorted((ROOT / "tools").glob("*.py")):
            if path.name != "laptop.py":
                tar.add(path, f"tools/{path.name}")
        tar.add(Path(__file__).resolve(), "tools/laptop.py")  # its remote part, whichever checkout's tools these are
        tar.add(ROOT / "tests" / "quick", "tests/quick")
        saves = ROOT / "work" / "harness" / "saves"
        if saves.is_dir():
            tar.add(saves, "work/harness/saves")
        if saves_from is not None:
            if not saves_from.is_dir():
                sys.exit(f"--saves {saves_from}: no such folder")
            for path in sorted(saves_from.glob("*.png")):
                tar.add(path, f"{PLAYER_SAVES}/{path.name}")
        for name in (MOD_ID, EIU_ID):
            tar.add(ROOT / "mod" / name, f"mod/{name}",
                    filter=lambda info: None if "__pycache__" in info.name else info)
        data = json.dumps(request).encode()
        info = tarfile.TarInfo("work/laptop/request.json")
        info.size = len(data)
        tar.addfile(info, io.BytesIO(data))
    BACK.mkdir(parents=True, exist_ok=True)
    bundle = BACK / "sync.tar"
    bundle.write_bytes(buffer.getvalue())
    stage = ps(laptop, STAGE + "$stage").strip()
    put(laptop, bundle, f"{stage}/sync.tar")
    bundle.unlink()
    root = laptop["root"].replace("/", "\\")
    out = ps(laptop, STAGE + MODS + f"""$root = {quote(root)}
$sync = Join-Path $stage 'sync'
if (Test-Path $sync) {{ Remove-Item -Recurse -Force $sync }}
New-Item -ItemType Directory -Force $sync | Out-Null
tar -xf (Join-Path $stage 'sync.tar') -C $sync
if ($LASTEXITCODE) {{ throw 'extract failed' }}
Remove-Item (Join-Path $stage 'sync.tar')
function Copy-Mirror($from, $to) {{
    robocopy $from $to /MIR /NJH /NJS /NFL /NDL /NP /R:1 /W:1 | Out-Null
    if ($LASTEXITCODE -ge 8) {{ throw "robocopy $from failed ($LASTEXITCODE)" }}
}}
Copy-Mirror (Join-Path $sync 'tools') (Join-Path $root 'tools')
Copy-Mirror (Join-Path $sync 'tests\\quick') (Join-Path $root 'tests\\quick')
if (Test-Path (Join-Path $sync 'work\\harness\\saves')) {{
    Copy-Mirror (Join-Path $sync 'work\\harness\\saves') (Join-Path $root 'work\\harness\\saves')
}}
$player = Join-Path $root 'work\\player-saves'
if (Test-Path $player) {{ Remove-Item -Recurse -Force $player }}
if (Test-Path (Join-Path $sync 'work\\player-saves')) {{
    Copy-Mirror (Join-Path $sync 'work\\player-saves') $player
}}
foreach ($id in '{MOD_ID}', '{EIU_ID}') {{ Copy-Mirror (Join-Path $sync "mod\\$id") (Join-Path $mods $id) }}
$laptop = Join-Path $root 'work\\laptop'
if (Test-Path $laptop) {{ Remove-Item -Recurse -Force $laptop }}
$quick = Join-Path $root 'work\\harness\\quick'  # no earlier run's shots coming back as this one's
if (Test-Path $quick) {{ Remove-Item -Recurse -Force $quick }}
New-Item -ItemType Directory -Force $laptop | Out-Null
Copy-Item (Join-Path $sync 'work\\laptop\\request.json') $laptop
foreach ($f in {', '.join(quote(c.replace('/', chr(92))) for c in CHECKED)}) {{
    "HASH $f " + (Get-FileHash (Join-Path $mods $f) -Algorithm SHA256).Hash
}}
""", timeout=600)
    installed = {line.split()[1].replace("\\", "/"): line.split()[2] for line in out.splitlines()
                 if line.startswith("HASH ")}
    wrong = [name for name in CHECKED if installed.get(name) != digest(ROOT / "mod" / name)]
    if wrong:
        sys.exit(f"the laptop's installed mod differs from mod/ in: {', '.join(wrong)}")
    print(f"installed this checkout's build ({head()}) on the laptop; its DLLs and data match mod/")


def launch(laptop: dict, timeout: float) -> tuple[int | None, float]:
    """quick_test.py on the laptop's desktop session, waited for; its exit code (None: it didn't end in time)."""
    root = laptop["root"].replace("/", "\\")
    out = ps(laptop, f"""$root = {quote(root)}
$python = (Get-Command pythonw.exe).Source
$action = New-ScheduledTaskAction -Execute $python -Argument ('-I "' + (Join-Path $root 'tools\\laptop.py') + '" remote') -WorkingDirectory $root
$principal = New-ScheduledTaskPrincipal -UserId $env:USERNAME -LogonType Interactive
$taskSettings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Hours 3)
Register-ScheduledTask -TaskName {TASK} -Action $action -Principal $principal -Settings $taskSettings -Force | Out-Null
Start-ScheduledTask -TaskName {TASK}
$done = Join-Path $root 'work\\laptop\\done.json'
$deadline = (Get-Date).AddSeconds({timeout:.0f})
while (-not (Test-Path $done) -and (Get-Date) -lt $deadline) {{ Start-Sleep -Seconds 5 }}
if (Test-Path $done) {{ 'DONE ' + (Get-Content $done -Raw) }} else {{ 'TIMEOUT' }}
""", timeout=timeout + 180)
    for line in out.splitlines():
        if line.startswith("DONE "):
            done = json.loads(line[5:])
            return done["exit"], done["seconds"]
    return None, timeout


def fetch(laptop: dict, cases: list[str], started: float) -> None:
    """The cases' shots, quick_test's output and the game's logs since the start, into work/laptop/."""
    root = laptop["root"].replace("/", "\\")
    stems = ", ".join(quote(Path(case).stem) for case in cases) or "@()"
    stage = ps(laptop, STAGE + MODS + f"""$root = {quote(root)}
$back = Join-Path $stage 'back'
if (Test-Path $back) {{ Remove-Item -Recurse -Force $back }}
New-Item -ItemType Directory -Force (Join-Path $back 'quick'), (Join-Path $back 'logs') | Out-Null
foreach ($stem in {stems}) {{
    $shots = Join-Path $root "work\\harness\\quick\\$stem"
    if (Test-Path $shots) {{ Copy-Item -Recurse $shots (Join-Path $back 'quick') }}
}}
foreach ($f in 'out.txt', 'done.json') {{
    $p = Join-Path $root "work\\laptop\\$f"
    if (Test-Path $p) {{ Copy-Item $p $back }}
}}
$since = [DateTimeOffset]::FromUnixTimeSeconds({int(started) - 60}).LocalDateTime
Get-ChildItem (Join-Path $env:APPDATA 'Reloaded-Mod-Loader-II\\Logs') -Filter *.txt -ErrorAction SilentlyContinue |
    Where-Object {{ $_.LastWriteTime -gt $since }} | Copy-Item -Destination (Join-Path $back 'logs')
$crash = Join-Path $mods '{MOD_ID}\\crash.txt'
if (Test-Path $crash) {{ Copy-Item $crash $back }}
tar -cf (Join-Path $stage 'back.tar') -C $back .
$stage
""").strip().splitlines()[-1]
    archive = BACK / "back.tar"
    get(laptop, f"{stage}/back.tar", archive)
    for case in cases:
        target = BACK / "quick" / Path(case).stem
        if target.is_dir():
            for old in sorted(target.rglob("*"), reverse=True):
                old.unlink() if old.is_file() else old.rmdir()
    for name in ("out.txt", "done.json", "crash.txt"):
        (BACK / name).unlink(missing_ok=True)
    logs = BACK / "logs"
    if logs.is_dir():
        for old in logs.iterdir():
            old.unlink()
    with tarfile.open(archive) as tar:
        tar.extractall(BACK, filter="data")
    archive.unlink()


# ---- commands -----------------------------------------------------------------------------------------------------

def run(args: argparse.Namespace, rest: list[str]) -> int:
    laptop = settings()
    lock = Path(laptop["lock"])
    held = holder(lock)
    if held and held != args.session:
        sys.exit(f"the laptop's game is held by {held} (its lock: {lock}); queue there and wait for its FREE")
    busy = running(laptop)
    if busy:
        sys.exit("the game or the harness runs on the laptop already:\n  " + "\n  ".join(busy))
    cases = [a for a in rest if a.endswith(".txt")]
    if not cases:
        sys.exit("no case files given (tests/quick/NAME.txt)")
    build = head()
    if held != args.session:
        note(lock, "TAKING", f"session {args.session} (worktree {ROOT.relative_to(main_checkout()) if ROOT.is_relative_to(main_checkout()) else ROOT}, "
                             f"{build}), laptop.py run {' '.join(rest)}")
    started = time.time()
    code: int | None = None
    try:
        rest, saves_from = player_saves(rest)
        sync(laptop, {"args": rest}, saves_from)
        print(f"running quick_test.py {' '.join(rest)} on the laptop ...", flush=True)
        code, seconds = launch(laptop, args.timeout)
        print("quick_test " + (f"ended ({code}) after {seconds:.0f} s" if code is not None
                               else f"didn't end in {args.timeout:.0f} s"))
    finally:
        stopped, left = kill_checked(laptop)
        if stopped:
            print("stopped on the laptop: " + "; ".join(stopped))
        try:
            fetch(laptop, cases, started)
        finally:
            if left:  # FREE only once nothing of the game is left there
                not_stopped(lock, args.session, left)
            else:
                note(lock, "FREE", f"session {args.session}, game stopped by PID (laptop.py), none left; its build "
                                   f"({build}) is still installed on the laptop")
    if left:
        return 1
    out = BACK / "out.txt"
    if out.is_file():
        print(out.read_text(encoding="utf-8", errors="replace").rstrip())
    shots = [p for case in cases for p in sorted((BACK / "quick" / Path(case).stem).glob("*.png"))]
    print("shots: " + (", ".join(str(p.relative_to(ROOT)) for p in shots) or "none"))
    print(f"logs: {(BACK / 'logs').relative_to(ROOT)}")
    return 1 if code is None else code


def status(_: argparse.Namespace) -> int:
    laptop = settings()
    lock = Path(laptop["lock"])
    print(f"lock {lock}: " + (f"held by {holder(lock)}" if holder(lock) else "free"))
    print("running there: " + ("\n  " + "\n  ".join(running(laptop)) if running(laptop) else "nothing of the game"))
    out = ps(laptop, MODS + f"foreach ($f in {', '.join(quote(c.replace('/', chr(92))) for c in CHECKED)}) {{ "
                            "$p = Join-Path $mods $f; if (Test-Path $p) { \"HASH $f \" + (Get-FileHash $p).Hash } }")
    installed = {line.split()[1].replace("\\", "/"): line.split()[2] for line in out.splitlines()
                 if line.startswith("HASH ")}
    same = all((ROOT / "mod" / c).is_file() and installed.get(c) == digest(ROOT / "mod" / c) for c in CHECKED)
    print("installed build: " + ("this checkout's mod/" if same else "not this checkout's mod/"))
    return 0


def stop(args: argparse.Namespace) -> int:
    laptop = settings()
    stopped, left = kill_checked(laptop)
    print("stopped: " + ("; ".join(stopped) or "nothing was running"))
    lock = Path(laptop["lock"])
    if left:
        if args.session:
            not_stopped(lock, args.session, left)
        else:
            print("NOT stopped on the laptop, still running:\n  " + "\n  ".join(left))
        return 1
    if args.session and holder(lock) == args.session:
        note(lock, "FREE", f"session {args.session}, game stopped by PID (laptop.py stop), none left")
    return 0


def setup(_: argparse.Namespace) -> int:
    """Once per laptop: copy what it needs from this PC (no downloads) and point its configs at its paths."""
    laptop = settings()
    tools, target = laptop["tools"], laptop["target"]
    mods = Path(target["reloaded_mods"])
    reloaded = mods.parent
    pieces = {"Reloaded-II": reloaded, "FF16Tools": Path(tools["ff16tools"]).parents[1],
              "modloader": Path(tools["modloader"])}
    for name, folder in pieces.items():
        if "MISSING" in ps(laptop, f"if (-not (Test-Path {quote(folder)})) {{ 'MISSING' }}"):
            print(f"copying {name} ({folder}) ...", flush=True)
            archive = BACK / f"{name}.tar"
            BACK.mkdir(parents=True, exist_ok=True)
            with tarfile.open(archive, "w") as tar:
                tar.add(folder, folder.name, filter=lambda info: None if f"/Mods/{MOD_ID}" in info.name
                        or f"/Mods/{EIU_ID}" in info.name else info)
            stage = ps(laptop, STAGE + "$stage").strip()
            put(laptop, archive, f"{stage}/{name}.tar")
            archive.unlink()
            ps(laptop, STAGE + f"New-Item -ItemType Directory -Force {quote(folder.parent)} | Out-Null; "
                               f"tar -xf (Join-Path $stage '{name}.tar') -C {quote(folder.parent)}; "
                               f"Remove-Item (Join-Path $stage '{name}.tar')", timeout=600)
    # Reloaded-II 1.31 runs on .NET 9, which the laptop may not have: this PC's copy of the runtime.
    runtimes = subprocess.run(["dotnet", "--list-runtimes"], capture_output=True, text=True).stdout.splitlines()
    nine = [line.split()[:2] for line in runtimes if line.split()[1:2] and line.split()[1].startswith("9.")
            and line.split()[0] in ("Microsoft.NETCore.App", "Microsoft.WindowsDesktop.App")]
    have = ps(laptop, "& dotnet --list-runtimes")
    for name, version in nine[-2:] if not any(" 9." in line for line in have.splitlines()) else []:
        print(f"copying the .NET runtime {name} {version} ...", flush=True)
        archive = BACK / "runtime.tar"
        with tarfile.open(archive, "w") as tar:
            tar.add(Path(os.environ["ProgramFiles"]) / "dotnet" / "shared" / name / version, f"shared/{name}/{version}")
        stage = ps(laptop, STAGE + "$stage").strip()
        put(laptop, archive, f"{stage}/runtime.tar")
        archive.unlink()
        ps(laptop, STAGE + "tar -xf (Join-Path $stage 'runtime.tar') -C 'C:\\Program Files\\dotnet'; "
                           "Remove-Item (Join-Path $stage 'runtime.tar')", timeout=600)
    settings_json = (Path(os.environ["APPDATA"]) / "Reloaded-Mod-Loader-II" / "ReloadedII.json").read_text(
        encoding="utf-8-sig")
    root = laptop["root"].replace("/", "\\")
    out = ps(laptop, f"""$folder = Join-Path $env:APPDATA 'Reloaded-Mod-Loader-II'
New-Item -ItemType Directory -Force $folder | Out-Null
if (-not (Test-Path (Join-Path $folder 'ReloadedII.json'))) {{
    [IO.File]::WriteAllText((Join-Path $folder 'ReloadedII.json'), {quote(settings_json)})
}}
$libraries = Get-Content 'C:\\Program Files (x86)\\Steam\\steamapps\\libraryfolders.vdf' | Select-String '"path"\\s+"(.+)"' |
    ForEach-Object {{ $_.Matches[0].Groups[1].Value -replace '\\\\\\\\', '\\' }}
$game = $libraries | ForEach-Object {{ Join-Path $_ 'steamapps\\common\\{GAME}' }} |
    Where-Object {{ Test-Path (Join-Path $_ 'FFT_enhanced.exe') }} | Select-Object -First 1
if (-not $game) {{ 'NOGAME'; return }}
foreach ($app in 'fft_enhanced.exe', 'fft_classic.exe') {{
    $path = Join-Path {quote(reloaded)} "Apps\\$app\\AppConfig.json"
    if (Test-Path $path) {{
        $config = Get-Content $path -Raw | ConvertFrom-Json
        $config.AppLocation = Join-Path $game ($app -replace 'fft_', 'FFT_')
        $config.WorkingDirectory = $game
        [IO.File]::WriteAllText($path, ($config | ConvertTo-Json -Depth 10))
    }}
}}
New-Item -ItemType Directory -Force {quote(root)} | Out-Null
$toml = "# The laptop's paths for the mod's tools (written by tools/laptop.py setup on the PC).`n`n[tools]`n" +
    "ff16tools = {quote(tools['ff16tools'])}`nmodloader = {quote(tools['modloader'])}`n`n[target]`n" +
    "tic_dir = '" + ($game -replace '\\\\', '/') + "'`nreloaded_mods = {quote(mods.as_posix())}`n"
[IO.File]::WriteAllText((Join-Path {quote(root)} 'local.toml'), $toml)
'GAME ' + $game
# A Documents moved to OneDrive: the old path too, for harness.py versions that don't ask Windows for it.
$documents = [Environment]::GetFolderPath('MyDocuments')
$games = Join-Path $env:USERPROFILE 'Documents\\My Games'
New-Item -ItemType Directory -Force (Join-Path $documents 'My Games') | Out-Null
if ($documents -ne (Join-Path $env:USERPROFILE 'Documents') -and -not (Test-Path $games)) {{
    New-Item -ItemType Directory -Force (Split-Path $games) | Out-Null
    New-Item -ItemType Junction -Path $games -Target (Join-Path $documents 'My Games') | Out-Null
}}
$documents
""")
    if "NOGAME" in out:
        sys.exit(f"{GAME} isn't installed on the laptop yet (install it through Steam, then run setup again)")
    print(out.strip())
    print("the laptop's Reloaded-II, configs and local.toml are set; its start saves come with each run's sync, "
          "and the game's own save folder (Documents\\My Games\\FINAL FANTASY TACTICS - Ivalice ReMixed) must "
          "hold exactly one Steam id folder (copy this PC's once)")
    return 0


def remote(_: argparse.Namespace) -> int:
    """On the laptop, in its desktop session (the scheduled task): quick_test.py with the synced request."""
    folder = ROOT / "work" / "laptop"
    request = json.loads((folder / "request.json").read_text(encoding="utf-8"))
    python = Path(sys.executable).with_name("python.exe")
    started = time.time()
    with (folder / "out.txt").open("w", encoding="utf-8") as out:
        code = subprocess.run([str(python), "-I", str(ROOT / "tools" / "quick_test.py"), *request["args"]],
                              cwd=ROOT, stdout=out, stderr=subprocess.STDOUT,
                              env={**os.environ, "PYTHONUNBUFFERED": "1", "PYTHONIOENCODING": "utf-8"},
                              creationflags=subprocess.CREATE_NO_WINDOW).returncode
    (folder / "done.json").write_text(json.dumps({"exit": code, "seconds": time.time() - started}), encoding="utf-8")
    return code


def main() -> int:
    # quick_test's output can hold characters a redirected cp1252 stdout can't write (a U+FFFD from the laptop's log):
    # printing it crashed `run` after the cases, before the shots' list (2026-11-29). Replace them instead.
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(errors="replace")
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = parser.add_subparsers(dest="command", required=True)
    p = sub.add_parser("run", help="quick cases on the laptop (quick_test.py's arguments after the options)")
    p.add_argument("--as", dest="session", required=True, help="this session's name, for the laptop's lock")
    p.add_argument("--timeout", type=float, default=1800, help="seconds for the whole quick_test run")
    p.add_argument("--checkout", type=Path, help="the checkout whose tools, cases and build to run (default: this "
                   "script's); its case paths are relative to it")
    sub.add_parser("status")
    p = sub.add_parser("stop")
    p.add_argument("--as", dest="session", help="write FREE for this session if it holds the lock")
    sub.add_parser("setup")
    sub.add_parser("remote")
    args, rest = parser.parse_known_args()
    if args.command == "run":
        if args.checkout:
            global ROOT, BACK
            ROOT = args.checkout.resolve()
            BACK = ROOT / "work" / "laptop"
        return run(args, rest)
    if rest:
        parser.error(f"unrecognized arguments: {' '.join(rest)}")
    return {"status": status, "stop": stop, "setup": setup, "remote": remote}[args.command](args)


if __name__ == "__main__":
    raise SystemExit(main())
