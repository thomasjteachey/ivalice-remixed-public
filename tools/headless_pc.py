"""Runs the enhanced game with the mod on this PC where it can't be seen or heard, for the mod's own tests.

    python -I tools/headless_pc.py [--seconds 180] [--script autopilot.txt]

The game starts through Reloaded-II (its launcher injects the mod) on a desktop of its own, which Windows never shows,
so its window can't appear on the screens, take the focus or change a display mode. --script copies an autopilot
script beside the installed mod (code/IvaliceRemixed/Autopilot.cs: it presses the pad's buttons and mutes the game's
sound); without one the game still runs muted only if a script is there, so a run without --script is refused. After the
time is up, or the game exits, the processes it started are ended, the script removed, and the mod's log printed from
where the run began.
"""

from __future__ import annotations

import argparse
import ctypes
import ctypes.wintypes as wt
import json
import os
import re
import shutil
import subprocess
import sys
import struct
import threading
import time
import zlib
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from remixed import load_config  # noqa: E402

MOD_ID = "fftivc.gameplay.ivaliceremixed"
DESKTOP = "ivalice-headless"
GENERIC_ALL = 0x10000000


class STARTUPINFOW(ctypes.Structure):
    _fields_ = [("cb", wt.DWORD), ("lpReserved", wt.LPWSTR), ("lpDesktop", wt.LPWSTR), ("lpTitle", wt.LPWSTR),
                ("dwX", wt.DWORD), ("dwY", wt.DWORD), ("dwXSize", wt.DWORD), ("dwYSize", wt.DWORD),
                ("dwXCountChars", wt.DWORD), ("dwYCountChars", wt.DWORD), ("dwFillAttribute", wt.DWORD),
                ("dwFlags", wt.DWORD), ("wShowWindow", wt.WORD), ("cbReserved2", wt.WORD),
                ("lpReserved2", ctypes.c_void_p), ("hStdInput", wt.HANDLE), ("hStdOutput", wt.HANDLE),
                ("hStdError", wt.HANDLE)]


class PROCESS_INFORMATION(ctypes.Structure):
    _fields_ = [("hProcess", wt.HANDLE), ("hThread", wt.HANDLE), ("dwProcessId", wt.DWORD), ("dwThreadId", wt.DWORD)]


def reloaded() -> tuple[Path, Path]:
    """Reloaded-II's launcher and its Mods folder, from its own settings."""
    settings = json.loads((Path(os.environ["APPDATA"]) / "Reloaded-Mod-Loader-II" / "ReloadedII.json")
                          .read_text(encoding="utf-8-sig"))
    return Path(settings["LauncherPath"]), Path(settings["ModConfigDirectory"])


def write_png(path: Path, width: int, height: int, bgra: bytes) -> None:
    rgb = bytearray(width * height * 3)
    rgb[0::3], rgb[1::3], rgb[2::3] = bgra[2::4], bgra[1::4], bgra[0::4]  # by slices: a frame in ms, not 0.2 s
    stride = width * 3
    rows = b"".join(b"\0" + rgb[y * stride:(y + 1) * stride] for y in range(height))

    def chunk(kind: bytes, data: bytes) -> bytes:
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)
    path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0))
                     + chunk(b"IDAT", zlib.compress(rows, 6)) + chunk(b"IEND", b""))


def grab(desktop: int, width: int | None = None, height: int | None = None) -> tuple[int, int, bytes, int] | None:
    """The largest window on the hidden desktop, drawn by PrintWindow (with its DirectX content) and scaled to width x
    height (half size by default; HALFTONE, so each pixel is its area's average): (width, height, BGRA rows top-down,
    PrintWindow's result), or None when there's no window."""
    user32, gdi32 = ctypes.windll.user32, ctypes.windll.gdi32
    found = []

    @ctypes.WINFUNCTYPE(wt.BOOL, wt.HWND, wt.LPARAM)
    def each(hwnd, _):
        r = wt.RECT()
        user32.GetWindowRect(wt.HWND(hwnd), ctypes.byref(r))  # as a handle: a plain int past 2^31 overflows a C int
        found.append(((r.right - r.left) * (r.bottom - r.top), hwnd, r.right - r.left, r.bottom - r.top))
        return True
    user32.EnumDesktopWindows(desktop, each, 0)
    if not found:
        return None
    _, hwnd, full_w, full_h = max(found)
    if full_w <= 0 or full_h <= 0:
        return None
    out_w, out_h = width or full_w // 2, height or full_h // 2
    screen = user32.GetDC(0)
    dc = gdi32.CreateCompatibleDC(screen)
    bitmap = gdi32.CreateCompatibleBitmap(screen, full_w, full_h)
    gdi32.SelectObject(dc, bitmap)
    ok = user32.PrintWindow(wt.HWND(hwnd), dc, 2)  # PW_RENDERFULLCONTENT
    small = gdi32.CreateCompatibleDC(screen)
    small_bitmap = gdi32.CreateCompatibleBitmap(screen, out_w, out_h)
    gdi32.SelectObject(small, small_bitmap)
    gdi32.SetStretchBltMode(small, 4)
    gdi32.StretchBlt(small, 0, 0, out_w, out_h, dc, 0, 0, full_w, full_h, 0x00CC0020)

    class BITMAPINFOHEADER(ctypes.Structure):
        _fields_ = [("biSize", wt.DWORD), ("biWidth", wt.LONG), ("biHeight", wt.LONG), ("biPlanes", wt.WORD),
                    ("biBitCount", wt.WORD), ("biCompression", wt.DWORD), ("biSizeImage", wt.DWORD),
                    ("biXPelsPerMeter", wt.LONG), ("biYPelsPerMeter", wt.LONG), ("biClrUsed", wt.DWORD),
                    ("biClrImportant", wt.DWORD)]
    info = BITMAPINFOHEADER(biSize=40, biWidth=out_w, biHeight=-out_h, biPlanes=1, biBitCount=32)
    buffer = ctypes.create_string_buffer(out_w * out_h * 4)
    gdi32.GetDIBits(small, small_bitmap, 0, out_h, buffer, ctypes.byref(info), 0)
    for handle in (bitmap, small_bitmap):
        gdi32.DeleteObject(handle)
    gdi32.DeleteDC(dc)
    gdi32.DeleteDC(small)
    user32.ReleaseDC(0, screen)
    return out_w, out_h, buffer.raw, ok


def screenshot(desktop: int, path: Path) -> str:
    """The largest window on the hidden desktop, drawn by PrintWindow (with its DirectX content), as a PNG at half size."""
    frame = grab(desktop)
    if frame is None:
        return "no window"
    width, height, bgra, ok = frame
    write_png(path, width, height, bgra)
    return f"{width * 2}x{height * 2}, PrintWindow {ok}"


def luma_grid(bgra: bytes) -> list[int]:
    """Each pixel's brightness (0-255) from BGRA bytes: a frame grabbed small, for telling a still screen from a moving
    one."""
    return [(b + 2 * g + r) >> 2 for b, g, r in zip(bgra[0::4], bgra[1::4], bgra[2::4])]


GAME, LAUNCHER = "FFT_enhanced.exe", "Reloaded-II.exe"
# The harness's own drivers: a quick_test, harness, smoke or headless_pc run left going (a background task stopped
# without its children, a script that gave up) can start or drive a game after a stop, so a stop ends them too.
DRIVERS = re.compile(r"[\\/](quick_test|harness|smoke|headless_pc)\.py\b", re.IGNORECASE)

_kernel32 = ctypes.WinDLL("kernel32", use_last_error=True)
_kernel32.CreateToolhelp32Snapshot.restype = wt.HANDLE
_kernel32.CreateToolhelp32Snapshot.argtypes = (wt.DWORD, wt.DWORD)
_kernel32.OpenProcess.restype = wt.HANDLE
_kernel32.OpenProcess.argtypes = (wt.DWORD, wt.BOOL, wt.DWORD)
_kernel32.TerminateProcess.argtypes = (wt.HANDLE, wt.UINT)
_kernel32.WaitForSingleObject.argtypes = (wt.HANDLE, wt.DWORD)
_kernel32.WaitForSingleObject.restype = wt.DWORD
_kernel32.CloseHandle.argtypes = (wt.HANDLE,)
INVALID_HANDLE = wt.HANDLE(-1).value
PROCESS_TERMINATE, SYNCHRONIZE, QUERY_LIMITED = 0x0001, 0x00100000, 0x1000


class PROCESSENTRY32W(ctypes.Structure):
    _fields_ = [("dwSize", wt.DWORD), ("cntUsage", wt.DWORD), ("th32ProcessID", wt.DWORD),
                ("th32DefaultHeapID", ctypes.c_size_t), ("th32ModuleID", wt.DWORD), ("cntThreads", wt.DWORD),
                ("th32ParentProcessID", wt.DWORD), ("pcPriClassBase", wt.LONG), ("dwFlags", wt.DWORD),
                ("szExeFile", wt.WCHAR * 260)]


_kernel32.Process32FirstW.argtypes = _kernel32.Process32NextW.argtypes = (wt.HANDLE, ctypes.POINTER(PROCESSENTRY32W))


def processes() -> list[tuple[int, int, str]]:
    """Every process as (PID, parent PID, exe name), read in this process (no tasklist to start, which can fail to
    start itself on a loaded PC and then reads as "no game"). Raises OSError when Windows won't list them."""
    snapshot = _kernel32.CreateToolhelp32Snapshot(0x2, 0)  # TH32CS_SNAPPROCESS
    if snapshot in (None, INVALID_HANDLE):
        raise ctypes.WinError(ctypes.get_last_error())
    try:
        entry = PROCESSENTRY32W(dwSize=ctypes.sizeof(PROCESSENTRY32W))
        found = []
        more = _kernel32.Process32FirstW(snapshot, ctypes.byref(entry))
        while more:
            found.append((entry.th32ProcessID, entry.th32ParentProcessID, entry.szExeFile))
            more = _kernel32.Process32NextW(snapshot, ctypes.byref(entry))
        return found
    finally:
        _kernel32.CloseHandle(snapshot)


def pids(image: str) -> list[int]:
    return [pid for pid, _, name in processes() if name.lower() == image.lower()]


def game_running() -> bool:
    return bool(pids(GAME))


def command_line(pid: int) -> str:
    """A process's command line ("" when it can't be read), by NtQueryInformationProcess's
    ProcessCommandLineInformation (60)."""
    handle = _kernel32.OpenProcess(QUERY_LIMITED, False, pid)
    if not handle:
        return ""
    try:
        ntdll = ctypes.WinDLL("ntdll")
        size = wt.ULONG(0)
        buffer = ctypes.create_string_buffer(8192)
        for _ in range(2):
            status = ntdll.NtQueryInformationProcess(wt.HANDLE(handle), 60, buffer, len(buffer), ctypes.byref(size))
            if status & 0xFFFFFFFF == 0xC0000004 and size.value > len(buffer):  # STATUS_INFO_LENGTH_MISMATCH
                buffer = ctypes.create_string_buffer(size.value)
                continue
            break
        if status != 0:
            return ""
        length = ctypes.c_ushort.from_buffer(buffer, 0).value  # a UNICODE_STRING whose text follows it
        address = ctypes.c_void_p.from_buffer(buffer, ctypes.sizeof(ctypes.c_void_p)).value
        return ctypes.wstring_at(address, length // 2) if address else ""
    finally:
        _kernel32.CloseHandle(handle)


def terminate(pid: int, wait: float = 10) -> bool:
    """End one process and wait for it to be gone (TerminateProcess returns before the process has exited, and a game
    still exiting reads as running to the next start). True once it's gone."""
    handle = _kernel32.OpenProcess(PROCESS_TERMINATE | SYNCHRONIZE | QUERY_LIMITED, False, pid)
    if not handle:
        if ctypes.get_last_error() == 87:  # ERROR_INVALID_PARAMETER: no such process any more
            return True
        subprocess.run(["taskkill", "/F", "/T", "/PID", str(pid)], capture_output=True)
        return pid not in {p for p, _, _ in processes()}
    try:
        if _kernel32.WaitForSingleObject(handle, 0) == 0:
            return True
        _kernel32.TerminateProcess(handle, 1)
        return _kernel32.WaitForSingleObject(handle, int(wait * 1000)) == 0
    finally:
        _kernel32.CloseHandle(handle)


def end(image: str) -> list[int]:
    """End every process of this exe; the PIDs still running after it."""
    return [pid for pid in pids(image) if not terminate(pid)]


def desktop_pids() -> set[int]:
    """The processes with a window on the hidden desktop (the game, a dialog of its own)."""
    user32 = ctypes.WinDLL("user32", use_last_error=True)
    user32.OpenDesktopW.restype = wt.HANDLE
    desktop = user32.OpenDesktopW(DESKTOP, 0, False, 0x0001 | 0x0040)  # DESKTOP_READOBJECTS | DESKTOP_ENUMERATE
    if not desktop:
        return set()
    found: set[int] = set()

    @ctypes.WINFUNCTYPE(wt.BOOL, wt.HWND, wt.LPARAM)
    def each(hwnd, _):
        pid = wt.DWORD()
        user32.GetWindowThreadProcessId(wt.HWND(hwnd), ctypes.byref(pid))  # as a handle, as in grab
        found.add(pid.value)
        return True
    try:
        user32.EnumDesktopWindows(wt.HANDLE(desktop), each, 0)
    finally:
        user32.CloseDesktop(wt.HANDLE(desktop))
    return found - {0}


def end_game(timeout: float = 30) -> list[str]:
    """End everything a harness run starts: its drivers still running (quick_test, harness, smoke, headless_pc; not
    this process or the ones that started it), Reloaded-II, the game and a crash report's window on the hidden
    desktop, in that order so nothing left can start another game. Waits until each is gone, and returns what is
    still running after `timeout` seconds ("FFT_enhanced.exe (PID 26172)"), so a caller can report it: an empty list
    means no FFT_enhanced.exe is left."""
    listed = processes()
    parents = {pid: parent for pid, parent, _ in listed}
    mine, pid = set(), os.getpid()
    while pid and pid not in mine:
        mine.add(pid)
        pid = parents.get(pid, 0)
    deadline = time.monotonic() + timeout
    while True:
        listed = processes()
        names = {pid: name for pid, _, name in listed}
        drivers = [pid for pid, _, name in listed if name.lower().startswith("python") and pid not in mine
                   and DRIVERS.search(command_line(pid))]
        # A window on the hidden desktop counts only when it's a crash report's (the game's console goes with the
        # game), never a shared process's that happened to open one there.
        reports = [pid for pid in desktop_pids() if names.get(pid, "").lower() == "werfault.exe"]
        targets = drivers + pids(LAUNCHER) + pids(GAME) + sorted(reports)
        targets = list(dict.fromkeys(pid for pid in targets if pid not in mine and pid in names))
        left = [pid for pid in targets
                if not terminate(pid, wait=max(1.0, min(10.0, deadline - time.monotonic())))]
        if not left and not game_running():
            return []
        if time.monotonic() > deadline:
            names = {pid: name for pid, _, name in processes()}
            still = set(left) | set(pids(GAME))
            return [f"{names.get(pid, '?')} (PID {pid})" for pid in sorted(still) if pid in names]
        time.sleep(1)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--seconds", type=int, default=180)
    parser.add_argument("--script", type=Path, required=True, help="the autopilot script (it also mutes the game)")
    parser.add_argument("--shots", type=Path, help="a folder for a screenshot of the game's window every --every seconds")
    parser.add_argument("--every", type=float, default=5)
    args = parser.parse_args()
    cfg = load_config()
    game = Path(cfg["target"]["tic_dir"]) / "FFT_enhanced.exe"
    launcher, mods = reloaded()
    mod = mods / MOD_ID
    if game_running():
        sys.exit("the game is already running")
    logs = Path(os.environ["APPDATA"]) / "Reloaded-Mod-Loader-II" / "Logs"
    before = set(logs.glob("*.txt"))
    crash = mod / "crash.txt"
    crash.unlink(missing_ok=True)
    shutil.copy(args.script, mod / "autopilot.txt")

    user32, kernel32 = ctypes.WinDLL("user32", use_last_error=True), ctypes.WinDLL("kernel32", use_last_error=True)
    user32.CreateDesktopW.restype = wt.HANDLE
    desktop = user32.CreateDesktopW(DESKTOP, None, None, 0, GENERIC_ALL, None)
    if not desktop:
        sys.exit(f"CreateDesktop failed: {ctypes.get_last_error()}")
    started = time.time()
    try:
        si = STARTUPINFOW(cb=ctypes.sizeof(STARTUPINFOW), lpDesktop=DESKTOP)
        pi = PROCESS_INFORMATION()
        command = f'"{launcher}" --launch "{game}"'
        if not kernel32.CreateProcessW(None, ctypes.create_unicode_buffer(command), None, None, False, 0, None,
                                       str(launcher.parent), ctypes.byref(si), ctypes.byref(pi)):
            sys.exit(f"CreateProcess failed: {ctypes.get_last_error()}")
        kernel32.CloseHandle(pi.hThread)
        kernel32.CloseHandle(pi.hProcess)
        print(f"started on the hidden desktop: {command}")
        stop = threading.Event()

        def shoot() -> None:
            k = 0
            while not stop.wait(args.every):
                k += 1
                try:
                    what = screenshot(desktop, args.shots / f"{k:03d}.png")
                except Exception as e:  # noqa: BLE001
                    what = f"failed: {e}"
                if k <= 2 or what.startswith(("no", "failed")):
                    print(f"screenshot {k} at {time.time() - started:.0f} s: {what}")
        if args.shots:
            shutil.rmtree(args.shots, ignore_errors=True)
            args.shots.mkdir(parents=True)
            threading.Thread(target=shoot, daemon=True).start()
        seen = False
        while time.time() - started < args.seconds:
            time.sleep(2)
            running = game_running()
            seen = seen or running
            if seen and not running:
                print(f"the game exited after {time.time() - started:.0f} s")
                break
        else:
            print(f"stopped after {args.seconds} s")
    finally:
        if args.shots:
            stop.set()
        left = end_game()
        user32.CloseDesktop(desktop)
        (mod / "autopilot.txt").unlink(missing_ok=True)
    new = sorted(set(logs.glob("*.txt")) - before, key=lambda p: p.stat().st_mtime)
    for log in new:
        print(f"--- {log.name}")
        for line in log.read_text(encoding="utf-8", errors="replace").splitlines():
            if "[Ivalice ReMixed]" in line or "error" in line.lower() or "autopilot" in line:
                print(line[:300])
    if crash.exists():
        print("--- crash.txt")
        print(crash.read_text(encoding="utf-8"))
    if left:
        sys.exit(f"the game could not be stopped: {', '.join(left)} still running")
    print("stopped: no FFT_enhanced.exe left")


if __name__ == "__main__":
    main()
