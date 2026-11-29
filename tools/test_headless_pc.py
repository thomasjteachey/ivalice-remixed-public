"""headless_pc.end_game on stand-ins: a copied exe for the game, a sleeping script for a harness driver. The real game,
launcher and drivers are never touched (the names it looks for are patched), so this runs while another session holds
the game.

    python -I tools/test_headless_pc.py
"""

from __future__ import annotations

import re
import shutil
import subprocess
import sys
import tempfile
import time
import unittest
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parent))

import headless_pc  # noqa: E402


class EndGameTest(unittest.TestCase):
    def setUp(self) -> None:
        self.folder = Path(tempfile.mkdtemp(prefix="end-game-"))
        self.game_exe = self.folder / "StandInGame.exe"
        shutil.copy(Path(r"C:\Windows\System32\PING.EXE"), self.game_exe)
        self.driver = self.folder / "standin_driver.py"
        self.driver.write_text("import time\ntime.sleep(120)\n", encoding="utf-8")
        self.started: list[subprocess.Popen] = []
        self.patches = [mock.patch.object(headless_pc, "GAME", self.game_exe.name),
                        mock.patch.object(headless_pc, "LAUNCHER", "StandInLauncher.exe"),
                        mock.patch.object(headless_pc, "DRIVERS", re.compile(r"[\\/]standin_driver\.py\b")),
                        mock.patch.object(headless_pc, "desktop_pids", lambda: set())]
        for patch in self.patches:
            patch.start()

    def tearDown(self) -> None:
        for patch in self.patches:
            patch.stop()
        for process in self.started:
            process.kill()
            process.wait()
        shutil.rmtree(self.folder, ignore_errors=True)

    def spawn(self, *command: str) -> subprocess.Popen:
        process = subprocess.Popen(command, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        self.started.append(process)
        return process

    def test_ends_the_game_and_a_driver_and_waits_until_they_are_gone(self) -> None:
        games = [self.spawn(str(self.game_exe), "-n", "120", "127.0.0.1") for _ in range(2)]
        driver = self.spawn(sys.executable, "-I", str(self.driver))
        time.sleep(1)
        self.assertTrue(headless_pc.game_running())
        self.assertEqual(headless_pc.end_game(timeout=15), [])
        self.assertFalse(headless_pc.game_running())  # gone at return, not merely told to go
        for process in [*games, driver]:
            self.assertIsNotNone(process.poll())

    def test_never_ends_the_process_stopping_it_or_the_ones_that_started_it(self) -> None:
        # A driver whose own command line matches calls end_game: it ends the game and survives.
        stopper = self.folder / "standin_driver_stop.py"
        stopper.write_text(
            "import re, sys\n"
            f"sys.path.insert(0, {str(Path(__file__).resolve().parent)!r})\n"
            "import headless_pc\n"
            f"headless_pc.GAME = {self.game_exe.name!r}\n"
            "headless_pc.LAUNCHER = 'StandInLauncher.exe'\n"
            "headless_pc.DRIVERS = re.compile(r'[\\\\/]standin_driver')\n"
            "headless_pc.desktop_pids = lambda: set()\n"
            "left = headless_pc.end_game(timeout=15)\n"
            "print('left', left)\n", encoding="utf-8")
        game = self.spawn(str(self.game_exe), "-n", "120", "127.0.0.1")
        time.sleep(1)
        run = subprocess.run([sys.executable, "-I", str(stopper)], capture_output=True, text=True, timeout=60)
        self.assertEqual(run.returncode, 0, run.stderr)
        self.assertIn("left []", run.stdout)
        self.assertIsNotNone(game.poll())

    def test_reports_what_it_could_not_end(self) -> None:
        self.spawn(str(self.game_exe), "-n", "120", "127.0.0.1")
        time.sleep(1)
        with mock.patch.object(headless_pc, "terminate", lambda pid, wait=10: False):
            left = headless_pc.end_game(timeout=2)
        self.assertEqual(len(left), 1)
        self.assertRegex(left[0], r"StandInGame\.exe \(PID \d+\)")


if __name__ == "__main__":
    unittest.main()
