from __future__ import annotations

import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import sprites

# A 16-colour palette: 0 clear, then greys and a few hues (15-bit, as a sheet's).
PALETTE = tuple([0] + [(k << 10) | (k << 5) | k for k in range(2, 30, 4)]
                + [0x001F, 0x03E0, 0x7C00, 0x7FFF, 0x3DEF, 0x1CE7, 0x6318, 0x0210])
assert len(PALETTE) == 16


class XbrTests(unittest.TestCase):
    def test_flat_picture_stays_flat(self) -> None:
        out = sprites.xbr2x(bytes([5] * 64), 8, 8, PALETTE)
        self.assertEqual(out, bytearray([5] * 256))

    def test_every_pixel_is_one_of_the_input_indices(self) -> None:
        pixels = bytes((x * 7 + y * 3) % 5 * 3 for y in range(12) for x in range(12))
        out = sprites.xbr2x(pixels, 12, 12, PALETTE)
        self.assertEqual(len(out), 4 * len(pixels))
        self.assertLessEqual(set(out), set(pixels))

    def test_a_staircase_is_smoothed(self) -> None:
        # A solid triangle below the diagonal: doubling keeps the steps, xBR fills a corner of each step.
        size = 8
        pixels = bytes(4 if x <= y else 0 for y in range(size) for x in range(size))
        out = sprites.xbr2x(pixels, size, size, PALETTE)
        doubled = bytearray(4 * size * size)
        for y in range(2 * size):
            for x in range(2 * size):
                doubled[y * 2 * size + x] = pixels[(y // 2) * size + x // 2]
        self.assertNotEqual(out, doubled)
        self.assertGreater(sum(1 for v in out if v), sum(1 for v in doubled if v) - 2 * size)


class RecolourTests(unittest.TestCase):
    def test_slots_follow_the_sheet_colour_they_track(self) -> None:
        # Two slots: one follows sheet index 3 (red, then green), one never changes (an outline).
        red, green, blue = 0x001F, 0x03E0, 0x7C00
        known = {8: (0, 0, 0, red) + (0,) * 12, 9: (0, 0, 0, green) + (0,) * 12}
        target = {13: (0, 0, 0, blue) + (0,) * 12}
        def face(colour: tuple[int, int, int]) -> bytes:
            return bytes((*colour, 255, 10, 10, 10, 255, 0, 0, 0, 0))
        faces = {8: face(sprites.rgb(red)), 9: face(sprites.rgb(green))}
        out = sprites.recolour_face(faces, target, known)
        self.assertEqual(out[13][:4], bytes((*sprites.rgb(blue), 255)))
        self.assertEqual(out[13][4:8], bytes((10, 10, 10, 255)))
        self.assertEqual(out[13][8:], bytes(4))


class PngTests(unittest.TestCase):
    def test_read_what_write_wrote(self) -> None:
        rgba = b"".join(bytes((x * 9 % 256, y * 17 % 256, (x ^ y) % 256, 255 if (x + y) % 3 else 0))
                        for y in range(7) for x in range(5))
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "p.png"
            sprites.write_rgba_png(path, rgba, 5, 7)
            self.assertEqual(sprites.read_rgba_png(path), (rgba, 5, 7))


if __name__ == "__main__":
    unittest.main()
