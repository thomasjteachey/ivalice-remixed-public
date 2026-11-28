from __future__ import annotations

import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import maps


def tile(x: int, z: int, height: int, rise: int = 0, depth: int = 0, slope: int = 0, surface: int = 0x0C) -> maps.Tile:
    return maps.Tile(x, z, 0, bytes([surface, 0, height, (depth << 5) | rise, slope, 0, 0, 0]))


def quad(corners: list) -> maps.ClassicPolygon:
    """A ground quad from (x, height, z) corners in the classic strip order (A B / C D), y negative upward."""
    return maps.ClassicPolygon("tq", 0, tuple((x, -h, z) for x, h, z in corners))


def lowest_clearance(t: maps.Tile, ground: list) -> float:
    panels = maps.tile_panels(t, ground)
    triangles = maps.ground_triangles(ground)
    faces = [tuple(points[:3]) for _, points, _ in panels] + [(p[0], p[2], p[3]) for _, p, _ in panels if len(p) == 4]
    least = float("inf")
    for i in range(9):
        for j in range(9):
            x, z = (t.x + i / 8) * maps.TILE_SIZE, (t.z + j / 8) * maps.TILE_SIZE
            below, above = maps.triangle_heights(triangles, x, z), maps.triangle_heights(faces, x, z)
            if below and above:
                least = min(least, max(above) - max(below))
    return least


class PanelTests(unittest.TestCase):
    def test_a_deep_tile_has_its_panel_on_the_surface(self) -> None:
        # VOLCANO's lava: height 1, two steps deep; the remaster's panels over water sit at height + depth.
        (kind, points, _), = maps.tile_panels(tile(3, 2, 1, depth=2, surface=0x12))
        self.assertEqual(kind, "tq")
        self.assertEqual({-y for _, y, _ in points}, {3 * maps.HEIGHT_STEP + maps.PANEL_LIFT})

    def test_a_flat_tile_on_its_grid_keeps_the_games_quad(self) -> None:
        t = tile(1, 1, 2)
        ground = [quad([(28, 24, 28), (56, 24, 28), (28, 24, 56), (56, 24, 56)])]
        self.assertEqual(maps.tile_panels(t, ground), maps.tile_panels(t))

    def test_ground_off_its_grid_lifts_the_panel(self) -> None:
        # The grid says height 3 everywhere; the ground's far side is 6 units higher (VOLCANO's (1, 0) and others).
        t = tile(0, 0, 3)
        ground = [quad([(0, 36, 0), (28, 36, 0), (0, 42, 28), (28, 42, 28)])]
        self.assertAlmostEqual(lowest_clearance(t, ground), maps.PANEL_LIFT, places=4)

    def test_a_slope_folded_the_other_way_stays_over_its_ground(self) -> None:
        # One corner raised (slope 0x41: x1, z1), the ground's quad folded on the diagonal through it: the game's own
        # fold for the slope would go half a step under it in the middle.
        t = tile(0, 0, 5, rise=1, slope=0x41)
        ground = [quad([(0, 60, 28), (28, 72, 28), (0, 60, 0), (28, 60, 0)])]
        self.assertGreaterEqual(lowest_clearance(t, ground), maps.PANEL_LIFT - 1e-4)

    def test_ground_rising_inside_a_tile_is_followed(self) -> None:
        # A rock's peak in the middle of a tile (VOLCANO's (6, 10)): four triangles meeting at it.
        t = tile(0, 0, 3)
        peak, corners = (14, 48, 14), [(0, 36, 0), (28, 36, 0), (28, 36, 28), (0, 36, 28)]
        ground = [maps.ClassicPolygon("tt", k, tuple((x, -h, z) for x, h, z in (corners[k], corners[(k + 1) % 4], peak)))
                  for k in range(4)]
        self.assertGreater(len(maps.tile_panels(t, ground)), 2)
        self.assertAlmostEqual(lowest_clearance(t, ground), maps.PANEL_LIFT, places=4)


if __name__ == "__main__":
    unittest.main()
