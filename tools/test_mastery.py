"""A job's mastery without the abilities nobody can learn: the build's check of the data (build_mod.mastery_skipped).

    python -I tools/test_mastery.py

The code mod's mastery count (code/IvaliceRemixed/Patches/MasteryCount.cs) leaves out an ability the unit can't buy
and can't learn on hit, reading only those two flags. Synthetic PS1 tables: which abilities each skillset's mastery
leaves out, and the build stopping for one learned on hit at a learn rate of 0, which that test would still count.
"""

from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parent))

import build_mod as B  # noqa: E402

SKILLSETS = 0x55294
SIZE = SKILLSETS + 176 * 25


def ability(scus: bytearray, a: int, flags: int, rate: int) -> None:
    scus[B.ABILITIES + a * 8 + 2] = rate
    scus[B.ABILITIES + a * 8 + 3] = flags


def skillset(scus: bytearray, k: int, actions: list[int], rsm: list[int] = ()) -> None:
    row = bytearray(25)
    for i, a in enumerate(actions):
        row[3 + i] = a & 0xFF
        if a & 0x100:
            row[i // 8] |= 0x80 >> (i % 8)
    for i, a in enumerate(rsm):
        row[19 + i] = a & 0xFF
        if a & 0x100:
            row[2] |= 0x80 >> i
    scus[SKILLSETS + k * 25 : SKILLSETS + (k + 1) * 25] = row


class MasterySkipped(unittest.TestCase):
    def tables(self) -> bytearray:
        scus = bytearray(SIZE)
        # ReMixed's Steal: Steal Heart (bought), Shadow Stitch (0xC1, rate 0); Time Magic: Haste, Teleport 2 (0x89);
        # Summon Magic: Moogle, Zodiac (0xE1, learned on hit), Non-charge (0x88).
        ability(scus, 0xA9, 0x41, 50)
        ability(scus, 0xB6, 0xC1, 0)
        ability(scus, 0x1F3, 0x89, 0)
        ability(scus, 0x1E3, 0x88, 0)
        ability(scus, 0x4B, 0xE1, 100)
        ability(scus, 0x3B, 0x01, 100)
        ability(scus, 0x2E, 0x01, 100)
        skillset(scus, 14, [0xA9, 0, 0, 0, 0, 0, 0, 0, 0xB6])
        skillset(scus, 12, [0x2E], [0, 0, 0, 0, 0, 0x1F3])
        skillset(scus, 13, [0x3B] + [0] * 14 + [0x4B], [0, 0, 0x1E3])
        return scus

    def test_nobody_can_learn(self):
        self.assertEqual(B.mastery_skipped(self.tables()), {12: [0x1F3], 13: [0x1E3], 14: [0xB6]})

    def test_learned_on_hit_at_rate_0_stops_the_build(self):
        scus = self.tables()
        ability(scus, 0x4B, 0xE1, 0)  # Zodiac learned on hit, but never
        with self.assertRaises(SystemExit) as stop:
            B.mastery_skipped(scus)
        self.assertIn("0x04B in skillset 13", str(stop.exception))


if __name__ == "__main__":
    unittest.main()
