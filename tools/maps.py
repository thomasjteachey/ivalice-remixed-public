"""Battle maps for the enhanced remaster: its classic map files read, and new enhanced looks built from them.

The remaster keeps every PS1 map as classic files in its packs (`fftpack/map/map_mapNNN_gns.bin` and numbered parts:
textures of 256 x 1024 pixels at 4 bits, and meshes holding the polygons, palettes, lights and the battle grid; the
PS1's layout, the FFHacktics wiki's Maps/GNS and Maps/Mesh). The enhanced game draws a map from a look of its own:
`bg/meshes/map_NNN_mesh.bin` (FFTOMESH), pictures in `bg/textures/NNN/` and rows in the RefinedBg* tables. It has
looks for maps 1-96 (not 15, 33, 42), 100 and 103-116; on any other map a scene shows its units on the sky.
ReMixed uses maps 97, 99 and 101 (vanilla's, no vanilla scenario does) and its own VOLCANO (119), so the build makes
looks for them from their classic files: every polygon where the classic map has it (the two share coordinates: x and z
on a 28-unit grid, y in 12-unit steps, negative upward), a texture group per palette the polygons use, its colour
picture the classic texture in that palette, and a flat lighting picture.

FFTOMESH, as The Ivalice Chronicles Mod Studio's notes describe it (Zodi-ark, `mod_studio/map_enhanced.py`) and as
the game's own files have it (checked on map 021):

    0x00  "FFTOMESH", u32 map number, u32 block count, u32 4096, 4096, 4096, 4096, 8192, 12 zero bytes
    0x30  per block: 32 name slots of 32 bytes (the name, a zero, 0xFE to the end; unused slots zeros), u32 names
          used; u32 corners of textured quads, textured triangles, untextured quads, untextured triangles; u32 V (the
          UV pool's size); 3 u32 zeros. With T the textured corners and A all of them:
          A bytes: each corner's part (name slot); A x 16: x, y, z float32 and a word (below); T x 8: normal int16
          x, y, z (4096 = 1) and 2 zeros; T x 32: u32 its UV pool entry, u32 0, u32 its texture group, 20 zeros;
          V x 28: u32 texture group, float32 u, v, 16 zeros; 32 x 16: per texture group, how many times its colour
          picture repeats across its UVs, two float64 (1.0, 1.0).

A corner's word: the first corner's is the classic polygon's tile (2 bytes as the classic mesh has them, FE FF none;
00 00 on untextured polygons) then FF FF; the second's 00 00 and the classic polygon's index among those of its kind
(FF FF a new one); the last's its render properties (u16: bit 15 unlit, 13-2 hidden from camera angles) then FF FF; a
textured quad's third BB BB FF FF, an untextured quad's 00 00 FF FF. Polygons go textured quads, textured triangles,
untextured quads, untextured triangles; parts are named GT_<group>_<name> for textured polygons and FT_<n> for
untextured ones, after a root "model"; the RefinedBgMeshNode table has a row per name.
"""
from __future__ import annotations

import math
import struct
from dataclasses import dataclass, field
from pathlib import Path

# The classic mesh file's pointer table (Maps/Mesh): each part's offset, 0 if absent.
POLYGONS, PALETTES, LIGHTS, TERRAIN, RENDER = 0x40, 0x44, 0x64, 0x68, 0xB0
KINDS = ("tt", "tq", "ut", "uq")  # the classic order: textured triangles, quads, untextured triangles, quads
CORNERS = {"tt": 3, "tq": 4, "ut": 3, "uq": 4}
# Render properties: 896 bytes, then 16 bits per polygon for up to 512 textured triangles, 768 textured quads, 64 and
# 256 untextured.
RENDER_STARTS = {"tt": 896, "tq": 896 + 1024, "ut": 896 + 2560, "uq": 896 + 2688}
UNBOUND_TILE = b"\xfe\xff"
TEXTURE_BYTES, TEXTURE_WIDTH, TEXTURE_HEIGHT, PAGE_HEIGHT = 131072, 256, 1024, 256


@dataclass
class ClassicPolygon:
    kind: str                       # "tt", "tq", "ut", "uq"
    index: int                      # among the polygons of its kind
    corners: tuple                  # ((x, y, z), ...) int16, y negative upward
    normals: tuple = ()             # ((x, y, z), ...) int16, 4096 = 1 (textured only)
    uvs: tuple = ()                 # ((u, v), ...) 0-255 within the page
    palette: int = 0
    page: int = 0                   # 0-3: the 256-row band of the texture
    tile: bytes = UNBOUND_TILE      # its tile as the mesh stores it (2 bytes)
    render: int = 0                 # its 16 render bits

    @property
    def textured(self) -> bool:
        return self.kind in ("tt", "tq")


@dataclass
class Tile:
    """A battle grid tile: x, z, level (1 the upper one) and its 8 bytes (Maps/Mesh's terrain): byte 2 its height in
    steps, byte 3 bits 0-4 its slope's rise and bits 5-7 its depth (water, lava: the floor is the height, the surface
    that many steps above it), byte 4 the slope, byte 6 bit 0 "no cursor" and bit 1 "can't walk"."""
    x: int
    z: int
    level: int
    raw: bytes

    def corner_heights(self) -> tuple:
        """The heights of its surface's corners (x0,z0), (x1,z0), (x1,z1), (x0,z1), in height steps: its floor's and
        its depth (the remaster's panels over water and lava sit there: maps 78 and 88)."""
        rises = SLOPES.get(self.raw[4], (0, 0, 0, 0))
        return tuple(self.raw[2] + (self.raw[3] >> 5) + (self.raw[3] & 0x1F) * r for r in rises)

    @property
    def key(self) -> bytes:
        """The tile as a polygon of the mesh names it (and a panel's first word): z << 1 | level, then x."""
        return bytes([(self.z << 1) | self.level, self.x])

    @property
    def has_panel(self) -> bool:
        """A tile the cursor can stop on (not a blank place, not "no cursor"): the game draws highlights over it."""
        return any(self.raw) and not self.raw[6] & 1

    @property
    def standable(self) -> bool:
        """A tile a unit can stand on, be targeted on and move from: a panel without byte 6 bit 1 ("can't walk"; the
        remaster's panel kind 1, REMASTER.md). Be A Beta's Drazureal stood on such a tile, a pillar of map 64's rise,
        and could be neither targeted nor moved."""
        return self.has_panel and not self.raw[6] & 2


# Slopes (a tile's byte 4): the corners each raises by the slope's rise, (x0,z0), (x1,z0), (x1,z1), (x0,z1); north is
# +z, east +x (the Mod Studio's measurement of the documents' slope names on the game's maps).
SLOPES = {0x85: (0, 0, 1, 1), 0x52: (0, 1, 1, 0), 0x25: (1, 1, 0, 0), 0x58: (1, 0, 0, 1),
          0x41: (0, 0, 1, 0), 0x11: (0, 1, 0, 0), 0x14: (1, 0, 0, 0), 0x44: (0, 0, 0, 1),
          0x96: (0, 1, 1, 1), 0x66: (1, 1, 1, 0), 0x69: (1, 1, 0, 1), 0x99: (1, 0, 1, 1)}
TILE_SIZE, HEIGHT_STEP, TILE_BYTES = 28, 12, 8


@dataclass
class ClassicMesh:
    polygons: list = field(default_factory=list)
    palettes: list | None = None    # 16 palettes of 16 raw 15-bit colours
    tiles: list | None = None       # the battle grid, both levels


def read_classic_mesh(data: bytes) -> ClassicMesh:
    """A classic mesh file's polygons (with their render bits), palettes and battle grid."""
    mesh = ClassicMesh()
    at = struct.unpack_from("<I", data, TERRAIN)[0]
    if at:
        size_x, size_z = data[at], data[at + 1]
        mesh.tiles = [Tile(x, z, level, bytes(data[o:o + TILE_BYTES]))
                      for level in range(2) for z in range(size_z) for x in range(size_x)
                      for o in [at + 2 + level * 256 * TILE_BYTES + TILE_BYTES * (z * size_x + x)]]
    at = struct.unpack_from("<I", data, POLYGONS)[0]
    if at:
        mesh.polygons = classic_polygons(data, at)
        render = struct.unpack_from("<I", data, RENDER)[0]
        if render:
            for p in mesh.polygons:
                p.render = struct.unpack_from("<H", data, render + RENDER_STARTS[p.kind] + 2 * p.index)[0]
    at = struct.unpack_from("<I", data, PALETTES)[0]
    if at:
        mesh.palettes = [list(struct.unpack_from("<16H", data, at + 32 * k)) for k in range(16)]
    return mesh


def classic_polygons(data: bytes, at: int) -> list:
    counts = dict(zip(KINDS, struct.unpack_from("<4H", data, at)))
    o = at + 8
    corners = {}
    for kind in KINDS:
        n = CORNERS[kind]
        corners[kind] = [tuple(struct.unpack_from("<3h", data, o + 6 * (n * i + k)) for k in range(n))
                         for i in range(counts[kind])]
        o += 6 * n * counts[kind]
    normals = {}
    for kind in ("tt", "tq"):
        n = CORNERS[kind]
        normals[kind] = [tuple(struct.unpack_from("<3h", data, o + 6 * (n * i + k)) for k in range(n))
                         for i in range(counts[kind])]
        o += 6 * n * counts[kind]
    out = []
    for kind, size in (("tt", 10), ("tq", 12)):
        for i in range(counts[kind]):
            r = data[o:o + size]
            uvs = ((r[0], r[1]), (r[4], r[5]), (r[8], r[9])) + (((r[10], r[11]),) if size == 12 else ())
            out.append(ClassicPolygon(kind, i, corners[kind][i], normals[kind][i], uvs, r[2] & 0x0F, r[6] & 3))
            o += size
    for kind in ("ut", "uq"):
        for i in range(counts[kind]):
            out.append(ClassicPolygon(kind, i, corners[kind][i]))
            o += 4
    for p in out:
        if p.textured:
            p.tile = bytes(data[o:o + 2])
            o += 2
    return out


# The GNS (Maps/GNS): 20-byte records: u16, u8 arrangement, u8 time and weather (0x80 night, bits 4-6 the weather),
# u16 the kind, then (in the remaster) at +12 the part's place among the map's numbered files in number order.
TEXTURE, PRIMARY_MESH, OVERRIDE_MESH, ALTERNATE_MESH = 0x1701, 0x2E01, 0x2F01, 0x3001


def numbered_files(folder: Path, number: int) -> list:
    """A map's numbered classic files (`map_mapNNN_<n>.bin`), in number order."""
    found = []
    for path in folder.glob(f"map_map{number:03d}_*.bin"):
        tail = path.stem.rsplit("_", 1)[-1]
        if tail.isdigit():
            found.append((int(tail), path))
    return [path for _, path in sorted(found)]


def default_parts(folder: Path, number: int) -> tuple:
    """The map's default state (arrangement 0, day, no weather): its texture file and its mesh files, in GNS order."""
    gns = (folder / f"map_map{number:03d}_gns.bin").read_bytes()
    files = numbered_files(folder, number)
    texture, meshes = None, []
    for o in range(0, len(gns) - 19, 20):
        arrangement, time_weather, kind = gns[o + 2], gns[o + 3], struct.unpack_from("<H", gns, o + 4)[0]
        index = struct.unpack_from("<I", gns, o + 12)[0]
        if arrangement or time_weather or index >= len(files):
            continue
        if kind == TEXTURE and texture is None:
            texture = files[index]
        elif kind in (PRIMARY_MESH, OVERRIDE_MESH, ALTERNATE_MESH):
            meshes.append(files[index])
    return texture, meshes


def classic_map(folder: Path, number: int) -> tuple:
    """(polygons, palettes, texture, tiles) of a map's default state: the first of its meshes with polygons, with
    palettes and with a battle grid, and its texture file's bytes."""
    texture_file, mesh_files = default_parts(folder, number)
    polygons = palettes = tiles = None
    for path in mesh_files:
        mesh = read_classic_mesh(path.read_bytes())
        polygons = polygons or mesh.polygons or None
        palettes = palettes or mesh.palettes
        tiles = tiles or mesh.tiles
    raw = texture_file.read_bytes() if texture_file else b""
    if polygons is None or palettes is None:
        raise ValueError(f"map {number} has no polygons or palettes in its default state")
    return polygons, palettes, raw, tiles or []


def texture_pixels(raw: bytes) -> bytes:
    """A classic texture as one palette index per pixel (256 x 1024; a byte's left pixel is its low 4 bits)."""
    if len(raw) != TEXTURE_BYTES:
        raise ValueError(f"a map texture is {TEXTURE_BYTES} bytes, not {len(raw)}")
    pixels = bytearray(len(raw) * 2)
    pixels[0::2] = bytes(b & 0x0F for b in raw)
    pixels[1::2] = bytes(b >> 4 for b in raw)
    return bytes(pixels)


def rgba(colour: int) -> tuple:
    """A PS1 15-bit colour (red lowest) as red, green, blue, alpha; 0x0000 is see-through."""
    r, g, b = colour & 31, (colour >> 5) & 31, (colour >> 10) & 31
    return (r * 255 // 31, g * 255 // 31, b * 255 // 31, 0 if colour == 0 else 255)


def tga(width: int, height: int, rows_top_down: list, alpha: bool) -> bytes:
    """An uncompressed true-colour TGA as the game's are (bottom-left origin; 32 bits with 8 alpha bits, or 24 bits),
    from `height` rows of (r, g, b, a), the top row first."""
    header = bytes([0, 0, 2]) + bytes(9) + struct.pack("<HHBB", width, height, 32 if alpha else 24, 8 if alpha else 0)
    body = bytearray()
    for row in reversed(rows_top_down):
        for r, g, b, a in row:
            body += bytes([b, g, r, a]) if alpha else bytes([b, g, r])
    return header + bytes(body)


def colour_picture(pixels: bytes, palette: list) -> bytes:
    """The classic texture in one palette, 256 x 1024, as a 32-bit TGA."""
    colours = [rgba(c) for c in palette]
    rows = [[colours[pixels[y * TEXTURE_WIDTH + x]] for x in range(TEXTURE_WIDTH)] for y in range(TEXTURE_HEIGHT)]
    return tga(TEXTURE_WIDTH, TEXTURE_HEIGHT, rows, True)


# A lighting picture: the game draws a colour as colour x lighting x 2, so mid grey leaves it as it is, as the classic
# map draws most of its polygons (unlit: bit 15 of their render properties).
LIGHTING_SIZE, NEUTRAL_LIGHT = 16, 128


def lighting_picture(scale: tuple = (1.0, 1.0, 1.0)) -> bytes:
    """The flat lighting picture: mid grey, or mid grey times an (r, g, b) scale (a random battle's light)."""
    grey = (*(min(255, round(NEUTRAL_LIGHT * s)) for s in scale), 255)
    return tga(LIGHTING_SIZE, LIGHTING_SIZE, [[grey] * LIGHTING_SIZE for _ in range(LIGHTING_SIZE)], False)


def tga_mean(data: bytes) -> tuple:
    """A true-colour TGA's mean (r, g, b), uncompressed (type 2) or run-length (type 10), as the game's are."""
    kind, (width, height), size = data[2], struct.unpack_from("<HH", data, 12), data[16] // 8
    at, count = 18 + data[0], width * height
    if kind == 2:
        pixels = data[at:at + count * size]
    elif kind == 10:
        out = bytearray()
        while len(out) < count * size:
            head = data[at]
            at += 1
            run = (head & 0x7F) + 1
            if head & 0x80:
                out += data[at:at + size] * run
                at += size
            else:
                out += data[at:at + size * run]
                at += size * run
        pixels = bytes(out)
    else:
        raise ValueError(f"a TGA of type {kind}")
    b, g, r = (sum(pixels[k::size]) / count for k in range(3))
    return r, g, b


# The enhanced mesh's corner order: it reverses the classic winding, a quad stored as a strip (A B / C D) going round
# A C D B, a triangle A C B (measured on maps 001 and 021, every polygon made from a classic one: those orders, from
# any first corner).
HD_ORDER = {"tq": (0, 2, 3, 1), "uq": (0, 2, 3, 1), "tt": (0, 2, 1), "ut": (0, 2, 1)}
HD_KINDS = ("tq", "tt", "uq", "ut")
MESH_HEADER = (4096, 4096, 4096, 4096, 8192)
QUAD_THIRD = {"tq": b"\xbb\xbb\xff\xff", "uq": b"\x00\x00\xff\xff"}
GROUP_REPEAT = (1.0, 1.0)


@dataclass
class Look:
    """A map's enhanced look: its mesh file, its pictures (file name -> bytes), each texture group's (colour,
    lighting) picture names without ".tga", and its part names (a RefinedBgMeshNode row each; the last its
    highlight panels)."""
    mesh: bytes
    pictures: dict
    groups: dict
    names: list


# Highlight panels: the enhanced game draws a tile's move and target highlights on polygons of the look over it, in a
# part of their own (GT_<group>_panel_ui, the group after the map's last, with no pictures: the game's own in bg/ui/
# panel), not from the grid. As the game's (the Mod Studio's measurement of its 14,311): a quad over each tile the
# cursor can stop on at its corners' heights and 0.2 above them (two triangles where one corner is raised or lowered
# against the other three), the corners (x0,z0), (x1,z0), (x1,z1), (x0,z1), the UVs (x, 1 - z) of the tile, render
# 0x8001; its RefinedBgMeshNode row PANEL_ROW (drawn in every view, the first of the see-through parts). A corner's
# height is the ground's where the map's polygons for the tile (their tile word) cover it, the highest of them, else
# the grid's: where the two differ the remaster's panels follow the polygons (on its maps 40, 75, 78 and 88 this rule
# gives all but 54 of their 2,801 panel corners, most on a tile the game cuts into smaller panels), and ReMixed's
# VOLCANO has 30 tiles whose ground stands up to a step off its grid, where panels at the grid's heights went into the
# ground.
PANEL_PART, PANEL_LIFT, PANEL_RENDER = "GT_{group}_panel_ui", 0.2, 0x8001
PANEL_CORNERS = ((0, 0), (1, 0), (1, 1), (0, 1))


def triangle_heights(triangles: list, x: float, z: float) -> list:
    """The heights (upward) at (x, z) of the triangles ((x, y, z) corners, y negative upward) that cover it from
    above; walls left out."""
    out = []
    for (ax, ay, az), (bx, by, bz), (cx, cy, cz) in triangles:
        d = (bz - cz) * (ax - cx) + (cx - bx) * (az - cz)
        if abs(d) < 1e-6:
            continue
        a = ((bz - cz) * (x - cx) + (cx - bx) * (z - cz)) / d
        b = ((cz - az) * (x - cx) + (ax - cx) * (z - cz)) / d
        if min(a, b, 1 - a - b) >= -1e-6:
            out.append(-(a * ay + b * by + (1 - a - b) * cy))
    return out


def ground_triangles(polygons: list) -> list:
    """The polygons as triangles, a quad (a strip, A B / C D) folded on B C as the PS1 draws it."""
    out = []
    for p in polygons:
        c = p.corners
        out += [(c[0], c[1], c[2])] + ([(c[1], c[3], c[2])] if len(c) == 4 else [])
    return out


PANEL_SAMPLES = 4  # the points a panel is checked against the ground at: a 5 x 5 grid over its tile


def tile_panels(tile: Tile, ground: list = ()) -> list:
    """A tile's panels: [(kind, [(x, y, z)], [(u, v)])], over `ground`, the map's polygons for the tile.

    Each corner at the ground's highest there, else the grid's height. Folded as the game folds a grid's slope where
    that keeps the panel over the ground; otherwise (ReMixed's VOLCANO has slopes whose ground folds the other way, and
    corners the ground moved off a plane) whichever of the quad (when planar), or two triangles on either diagonal, keeps
    it over the ground, or nearest to it."""
    triangles = ground_triangles(ground)
    points, heights = [], []
    for (dx, dz), h in zip(PANEL_CORNERS, tile.corner_heights()):
        x, z = float((tile.x + dx) * TILE_SIZE), float((tile.z + dz) * TILE_SIZE)
        height = max(triangle_heights(triangles, x, z), default=h * HEIGHT_STEP)
        points.append((x, -(height + PANEL_LIFT), z))
        heights.append(height)
    uvs = [(float(dx), float(1 - dz)) for dx, dz in PANEL_CORNERS]
    planar = abs(heights[0] + heights[2] - heights[1] - heights[3]) < 0.01
    rises = SLOPES.get(tile.raw[4], (0, 0, 0, 0))
    folds = []
    if sum(rises) in (1, 3) and tile.raw[3] & 0x1F:
        odd = rises.index(1 if sum(rises) == 1 else 0)
        folds.append(([odd, (odd + 1) % 4, (odd + 3) % 4], [(odd + 1) % 4, (odd + 2) % 4, (odd + 3) % 4]))
    if planar:
        folds.append(([0, 1, 2, 3],))
    folds += [([0, 1, 2], [0, 2, 3]), ([0, 1, 3], [1, 2, 3])]

    def clearance(fold: tuple) -> float:
        faces = []
        for half in fold:
            f = [points[i] for i in half]
            faces += [tuple(f[:3])] + ([(f[0], f[2], f[3])] if len(f) == 4 else [])
        least = math.inf
        for i in range(PANEL_SAMPLES + 1):
            for j in range(PANEL_SAMPLES + 1):
                x = (tile.x + i / PANEL_SAMPLES) * TILE_SIZE
                z = (tile.z + j / PANEL_SAMPLES) * TILE_SIZE
                below, above = triangle_heights(triangles, x, z), triangle_heights(faces, x, z)
                if below and above:
                    least = min(least, max(above) - max(below))
        return least

    best = next((fold for fold in folds if clearance(fold) >= PANEL_LIFT - 0.01), None)
    if best is None:
        # Ground that rises inside the tile (a rock's peak on VOLCANO's lava): its own polygons cut to the tile.
        pieces = ground_panels(tile, triangles)
        area = sum(abs(xz_area(piece)) for _, piece, _ in pieces)
        if area >= 0.9 * TILE_SIZE * TILE_SIZE:
            return pieces
        best = max(folds, key=clearance)
    kind = "tq" if len(best[0]) == 4 else "tt"
    return [(kind, [points[i] for i in half], [uvs[i] for i in half]) for half in best]


def xz_area(points: list) -> float:
    """A polygon's signed area seen from above (positive in the panels' corner order)."""
    return sum(a[0] * b[2] - b[0] * a[2] for a, b in zip(points, points[1:] + points[:1])) / 2


def ground_panels(tile: Tile, triangles: list) -> list:
    """Panels that follow the ground: each of its triangles (walls left out) cut to the tile's square, PANEL_LIFT
    above it, as triangles in the panels' corner order."""
    x0, z0 = tile.x * TILE_SIZE, tile.z * TILE_SIZE
    x1, z1 = x0 + TILE_SIZE, z0 + TILE_SIZE
    sides = [(0, x0, 1), (0, x1, -1), (2, z0, 1), (2, z1, -1)]  # (axis, bound, the inside's sign)
    out = []
    for triangle in triangles:
        piece = [tuple(float(c) for c in corner) for corner in triangle]
        if abs(xz_area(piece)) < 1e-6:
            continue
        for axis, bound, sign in sides:
            cut = []
            for a, b in zip(piece, piece[1:] + piece[:1]):
                inside_a, inside_b = (a[axis] - bound) * sign >= 0, (b[axis] - bound) * sign >= 0
                if inside_a:
                    cut.append(a)
                if inside_a != inside_b:
                    t = (bound - a[axis]) / (b[axis] - a[axis])
                    cut.append(tuple(a[k] + t * (b[k] - a[k]) for k in range(3)))
            piece = cut
            if len(piece) < 3:
                break
        if len(piece) < 3 or abs(xz_area(piece)) < 1e-3:
            continue
        if xz_area(piece) < 0:
            piece.reverse()
        lifted = [(x, y - PANEL_LIFT, z) for x, y, z in piece]
        corner_uvs = [(x / TILE_SIZE - tile.x, 1 - (z / TILE_SIZE - tile.z)) for x, _, z in piece]
        for k in range(1, len(piece) - 1):
            out.append(("tt", [lifted[0], lifted[k], lifted[k + 1]], [corner_uvs[0], corner_uvs[k], corner_uvs[k + 1]]))
    return out


def face_normal(points: list) -> tuple:
    """A face's normal as the mesh keeps it: (b - a) x (c - a), 4096 long."""
    (ax, ay, az), (bx, by, bz), (cx, cy, cz) = points[0], points[1], points[2]
    ux, uy, uz, vx, vy, vz = bx - ax, by - ay, bz - az, cx - ax, cy - ay, cz - az
    n = (uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx)
    length = math.sqrt(sum(c * c for c in n)) or 1.0
    return tuple(int(round(c / length * 4096)) for c in n)


def panel_faces(polygons: list, tiles: list) -> list:
    """The highlight panels over a map's grid: [(kind, corners, normals, uvs, words)] in the mesh's order, a panel's
    words its tile, no classic polygon, and render PANEL_RENDER. Over `polygons`, the classic map's (their tile word)."""
    ground = {}
    for p in polygons:
        if p.textured and p.tile != UNBOUND_TILE:
            ground.setdefault(p.tile, []).append(p)
    faces = []
    for tile in tiles:
        if not tile.has_panel:
            continue
        for kind, points, uvs in tile_panels(tile, ground.get(tile.key, [])):
            words = [tile.key + b"\xff\xff", b"\x00\x00\xff\xff"]
            words += [QUAD_THIRD["tq"]] if kind == "tq" else []
            words.append(struct.pack("<H", PANEL_RENDER) + b"\xff\xff")
            faces.append((kind, points, [face_normal(points)] * len(points), uvs, words))
    return faces


def build_look(folder: Path, number: int) -> Look:
    """The enhanced look of map `number` from its classic files in `folder` (see the module's notes)."""
    polygons, palettes, raw, tiles = classic_map(folder, number)
    return look_from(number, polygons, palettes, texture_pixels(raw), tiles)


def look_from(number: int, polygons: list, palettes: list, pixels: bytes, tiles: list) -> Look:
    """The enhanced look of map `number` from its classic polygons, palettes, texture (one index per pixel) and battle
    grid (for its highlight panels)."""
    used = sorted({p.palette for p in polygons if p.textured})
    group_of = {palette: k for k, palette in enumerate(used)}
    panel_group = len(used)
    names = ["model", "FT_0"] + [f"GT_{k}_pal{palette}" for k, palette in enumerate(used)]
    names.append(PANEL_PART.format(group=panel_group))
    if len(names) > 32:
        raise ValueError(f"map {number}: {len(names)} parts; a block has room for 32")
    # (kind, corners in the mesh's order, normals, uvs, part, group, words), the panels after the map's polygons.
    faces = []
    for p in sorted(polygons, key=lambda p: (HD_KINDS.index(p.kind), p.index)):
        order = HD_ORDER[p.kind]
        words = []
        for k in range(len(order)):
            if k == 0:
                words.append((p.tile if p.textured else b"\x00\x00") + b"\xff\xff")
            elif k == 1:
                words.append(b"\x00\x00" + struct.pack("<H", p.index))
            elif k == len(order) - 1:
                words.append(struct.pack("<H", p.render) + b"\xff\xff")
            else:
                words.append(QUAD_THIRD[p.kind])
        uvs = [(u / TEXTURE_WIDTH, (v + PAGE_HEIGHT * p.page) / TEXTURE_HEIGHT) for u, v in p.uvs]
        faces.append((p.kind, [tuple(float(n) for n in p.corners[c]) for c in order],
                      [p.normals[c] for c in order] if p.textured else [], [uvs[c] for c in order] if p.textured else [],
                      2 + group_of[p.palette] if p.textured else 1, group_of.get(p.palette), words))
    for kind, points, normals, uvs, words in panel_faces(polygons, tiles):
        faces.append((kind, points, normals, uvs, len(names) - 1, panel_group, words))
    faces.sort(key=lambda f: HD_KINDS.index(f[0]))
    parts, positions, words, normals, uv_index, groups, pool = bytearray(), [], [], [], [], [], []
    counts = {kind: 0 for kind in HD_KINDS}
    for kind, corners, face_normals, uvs, part, group, face_words in faces:
        counts[kind] += len(corners)
        for k, corner in enumerate(corners):
            positions.append(corner)
            parts.append(part)
            words.append(face_words[k])
            if kind in ("tq", "tt"):
                normals.append(face_normals[k])
                uv_index.append(len(pool))
                groups.append(group)
                pool.append((group, *uvs[k]))
    out = bytearray(b"FFTOMESH" + struct.pack("<2I", number, 1) + struct.pack("<5I", *MESH_HEADER) + bytes(12))
    for i in range(32):
        if i < len(names):
            raw = names[i].encode("ascii")
            out += raw + b"\0" + b"\xfe" * (31 - len(raw))
        else:
            out += bytes(32)
    out += struct.pack("<9I", len(names), counts["tq"], counts["tt"], counts["uq"], counts["ut"], len(pool), 0, 0, 0)
    out += bytes(parts)
    for position, word in zip(positions, words):
        out += struct.pack("<3f", *position) + word
    for normal in normals:
        out += struct.pack("<3h", *normal) + bytes(2)
    for index, group in zip(uv_index, groups):
        out += struct.pack("<3I", index, 0, group) + bytes(20)
    for group, u, v in pool:
        out += struct.pack("<I2f", group, u, v) + bytes(16)
    for _ in range(32):
        out += struct.pack("<2d", *GROUP_REPEAT)
    pictures, group_pictures = {}, {}
    light = lighting_picture()
    for palette, k in group_of.items():
        colour = f"gt_{k}_map{number:03d}_pal{palette}_color"
        lighting = f"gt_{k}_map{number:03d}_pal{palette}_lighting"
        pictures[colour + ".tga"] = colour_picture(pixels, palettes[palette])
        pictures[lighting + ".tga"] = light
        group_pictures[k] = (colour, lighting)
    return Look(bytes(out), pictures, group_pictures, names)


# A look of the remaster's with no highlight panels: its cutscene maps (map 100, the Cemetery of its ending; 26,
# Yardrow Armory, has a look of the build's) have none, as no battle of the remaster's is fought on them. A battle there
# showed no tiles to deploy on and no lit cursor, and the cursor went into the ground (a tester on 0.9.80, Of Vagrants on
# map 100). with_panels gives such a look the part the remaster's battle maps have (GT_<group>_panel_ui, the group
# after its last), its other bytes as they are; the panels are built as a built look's are (panel_faces), over the
# classic map's ground, which the remaster's looks share (its own ground gives the same corners to all 225 of map
# 100's panels, and to all 72 of map 26's).
PANEL_NAME_END = b"_panel_ui\x00"


@dataclass
class LookMesh:
    """An enhanced mesh file as read (one block; see the module's notes), each record's bytes as the file has them."""
    header: bytes                   # 0x30 bytes
    names: list                     # 32 raw name slots of 32 bytes
    used: int                       # name slots used
    counts: dict                    # corners of each kind (HD_KINDS)
    tail: bytes                     # the block's 3 u32 after V
    parts: bytearray                # a corner's part (name slot)
    corners: list                   # 16 bytes a corner: x, y, z float32 and its word
    normals: list                   # 8 bytes a textured corner
    uvs: list                       # 32 bytes a textured corner: its UV pool entry, 0, its texture group, ...
    pool: list                      # 28 bytes an entry: its texture group, u, v, ...
    repeats: bytes                  # 32 x 16 bytes

    @property
    def name_list(self) -> list:
        return [raw.split(b"\0")[0].decode("ascii", "replace") for raw in self.names[:self.used]]


def read_look_mesh(data: bytes) -> LookMesh:
    """An enhanced mesh file (FFTOMESH, one block) as its records."""
    if data[:8] != b"FFTOMESH":
        raise ValueError("not an enhanced mesh")
    number, blocks = struct.unpack_from("<2I", data, 8)
    if blocks != 1:
        raise ValueError(f"map {number}'s mesh has {blocks} blocks; one is read")
    at = 0x30
    names = [data[at + 32 * k:at + 32 * (k + 1)] for k in range(32)]
    at += 32 * 32
    used, *counts, pool_size = struct.unpack_from("<6I", data, at)
    tail = data[at + 24:at + 36]
    at += 36
    counts = dict(zip(HD_KINDS, counts))
    total, textured = sum(counts.values()), counts["tq"] + counts["tt"]
    mesh = LookMesh(data[:0x30], names, used, counts, tail, bytearray(data[at:at + total]), [], [], [], [], b"")
    at += total
    for size, rows, n in ((16, mesh.corners, total), (8, mesh.normals, textured), (32, mesh.uvs, textured),
                          (28, mesh.pool, pool_size)):
        rows += [data[at + size * k:at + size * (k + 1)] for k in range(n)]
        at += size * n
    mesh.repeats = data[at:at + 32 * 16]
    if at + 32 * 16 != len(data):
        raise ValueError(f"map {number}'s mesh is {len(data)} bytes, its block {at + 32 * 16}")
    return mesh


def write_look_mesh(mesh: LookMesh) -> bytes:
    out = bytearray(mesh.header) + b"".join(mesh.names)
    out += struct.pack("<6I", mesh.used, *(mesh.counts[kind] for kind in HD_KINDS), len(mesh.pool)) + mesh.tail
    out += mesh.parts + b"".join(mesh.corners) + b"".join(mesh.normals) + b"".join(mesh.uvs) + b"".join(mesh.pool)
    return bytes(out + mesh.repeats)


def with_panels(data: bytes, polygons: list, tiles: list) -> tuple:
    """An enhanced mesh file with highlight panels over the battle grid `tiles` (on the classic `polygons`) in a part
    of their own, after its own parts: (the file, the part's name slot). Its other records are kept as they are."""
    mesh = read_look_mesh(data)
    names = mesh.name_list
    if any(name.endswith("_panel_ui") for name in names):
        raise ValueError("the mesh has highlight panels already")
    if mesh.used >= 32:
        raise ValueError("the mesh's block has no name slot left for its panels")
    groups = {struct.unpack_from("<I", entry, 8)[0] for entry in mesh.uvs}
    groups |= {struct.unpack_from("<I", entry)[0] for entry in mesh.pool}
    groups |= {int(name.split("_")[1]) for name in names if name.startswith("GT_") and name.split("_")[1].isdigit()}
    group, part = max(groups, default=-1) + 1, mesh.used
    name = PANEL_PART.format(group=group).encode("ascii")
    mesh.names[part] = name + b"\0" + b"\xfe" * (31 - len(name))
    mesh.used += 1
    added = {kind: ([], [], []) for kind in ("tq", "tt")}  # corners, normals, uvs
    for kind, points, normals, uvs, words in panel_faces(polygons, tiles):
        corners, normal_rows, uv_rows = added[kind]
        for point, normal, uv, word in zip(points, normals, uvs, words):
            corners.append(struct.pack("<3f", *point) + word)
            normal_rows.append(struct.pack("<3h", *normal) + bytes(2))
            uv_rows.append(struct.pack("<3I", len(mesh.pool), 0, group) + bytes(20))
            mesh.pool.append(struct.pack("<I2f", group, *uv) + bytes(16))
    quads = mesh.counts["tq"]
    textured = quads + mesh.counts["tt"]
    (quad_corners, quad_normals, quad_uvs), (tri_corners, tri_normals, tri_uvs) = added["tq"], added["tt"]
    mesh.corners = (mesh.corners[:quads] + quad_corners + mesh.corners[quads:textured] + tri_corners
                    + mesh.corners[textured:])
    mesh.parts = (mesh.parts[:quads] + bytes([part]) * len(quad_corners) + mesh.parts[quads:textured]
                  + bytes([part]) * len(tri_corners) + mesh.parts[textured:])
    mesh.normals = mesh.normals[:quads] + quad_normals + mesh.normals[quads:] + tri_normals
    mesh.uvs = mesh.uvs[:quads] + quad_uvs + mesh.uvs[quads:] + tri_uvs
    mesh.counts["tq"] += len(quad_corners)
    mesh.counts["tt"] += len(tri_corners)
    return write_look_mesh(mesh), part
