from __future__ import annotations

import json
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import title_plaque as tp


class TitlePlaqueTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        cls.glyphs = json.loads(tp.LAYOUT.read_text(encoding="utf-8"))["glyphs"]

    def test_every_character_is_drawn(self) -> None:
        self.assertEqual(set(self.glyphs), set(tp.CHARACTERS))

    def test_the_plaques_spacing(self) -> None:
        placed = tp.layout("IVALICE REMIXED 0.9.13", self.glyphs)
        ends = [x + self.glyphs[c]["ink"] for c, x in placed]
        gaps = [placed[k + 1][1] - ends[k] for k in range(len(placed) - 1)]
        # I-V 7, V-A kerned 2, ...E then the word gap 20 to R, digits and dots 5
        self.assertEqual(gaps[:3], [tp.GAP, 2, tp.GAP])
        self.assertEqual(gaps[6], tp.WORD_GAP)
        self.assertEqual(gaps[-5:], [tp.NUMBER_GAP] * 5)
        middle = (placed[0][1] + ends[-1]) / 2
        self.assertLessEqual(abs(middle - tp.CENTRE), 1)
        self.assertGreaterEqual(placed[0][1], tp.LEFT)
        self.assertLessEqual(ends[-1], tp.RIGHT)

    def test_a_long_version_closes_up_and_a_longer_one_is_refused(self) -> None:
        placed = tp.layout("IVALICE REMIXED 10.12.130-RC.2", self.glyphs)
        self.assertGreaterEqual(placed[0][1], tp.LEFT)
        self.assertLessEqual(placed[-1][1] + self.glyphs[placed[-1][0]]["ink"], tp.RIGHT)
        with self.assertRaises(ValueError):
            tp.layout("IVALICE REMIXED 123.456.789-BETA.10", self.glyphs)
        with self.assertRaises(ValueError):
            tp.layout("IVALICE REMIXED 0.9_1", self.glyphs)

    def test_only_the_plaque_changes(self) -> None:
        width, height, base = tp.read_png(tp.BASE)
        with tempfile.TemporaryDirectory() as folder:
            out = Path(folder) / "title.png"
            tp.draw_title("IVALICE REMIXED 0.9.13", out)
            self.assertEqual(tp.read_png(out)[:2], (width, height))
            drawn = tp.read_png(out)[2]
        row = width * 4
        left, right = tp.PLAQUE_COLUMNS
        moved = tp.PLAQUE_ROW - tp.RAISE

        def block(pixels: bytes, first: int, last: int) -> list[bytes]:
            return [bytes(pixels[y * row + left * 4:y * row + right * 4]) for y in range(first, last)]

        def outside(pixels: bytes) -> list[bytes]:
            return [pixels[y * row:y * row + left * 4] + pixels[y * row + right * 4:(y + 1) * row]
                    for y in range(moved, height)]
        # Above the plaque's block and beside it, the logo as it was; in it the plaque RAISE rows higher, its
        # lettering on it, and clear rows under it.
        self.assertEqual(drawn[:moved * row], base[:moved * row])
        self.assertEqual(outside(drawn), outside(base))
        top = tp.TOP - tp.RAISE
        self.assertEqual(block(drawn, moved, top), block(base, tp.PLAQUE_ROW, tp.TOP))
        self.assertEqual(block(drawn, top + tp.ROWS, height - tp.RAISE), block(base, tp.TOP + tp.ROWS, height))
        self.assertNotEqual(block(drawn, top, top + tp.ROWS), block(base, tp.TOP, tp.TOP + tp.ROWS))
        self.assertEqual(set(block(drawn, height - tp.RAISE, height)), set(block(base, tp.PLAQUE_ROW - 1, tp.PLAQUE_ROW)))
        # The rows it moves into held only the logo's faint glow: it covers nothing of the lettering above.
        self.assertLessEqual(max(max(r[3::4]) for r in block(base, moved, tp.PLAQUE_ROW)), 4)

    def test_png_round_trip(self) -> None:
        pixels = bytearray(range(256)) * 3
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "small.png"
            tp.write_png(path, 16, 12, pixels)
            self.assertEqual(tp.read_png(path), (16, 12, pixels))


if __name__ == "__main__":
    unittest.main()
