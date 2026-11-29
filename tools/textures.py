"""The remaster's textures (.tex) read back as pictures, and texture-parts files (.utexpt) written.

A .tex (as the game ships it, and as FF16Tools' img-conv writes the mod's): "TEX " and a header of 0x28 bytes, a
texture record of 0x20 at +0x28 (+4 the pixel format, +8 the mip count, +0xA and +0xC its width and height, +0x1C its
first chunk and +0x1E their count), then 0x10 a chunk (+0 where it is, +4 its size << 2 with 2 type bits, +8 its
size unpacked). A chunk whose sizes differ is GDeflate, which DirectStorage's codec (dstorage.dll, beside FF16Tools'
exe) unpacks; the pixels' rows are padded to 256 bytes. The formats read: BC7 (0x167430: blocks of 4 x 4, decoded
by Pillow) and R8G8B8A8 (0xA1450). FF16Tools' tex-conv reads the mod's own textures but not the game's BC7 ones.
"""

from __future__ import annotations

import ctypes
import io
import os
import site
import struct
import sys
import uuid
from pathlib import Path

BC7, RGBA8 = 0x167430, 0xA1450
_CODEC_IID = "84ef5121-9b43-4d03-b5c1-cc34606b262d"  # IDStorageCompressionCodec
_GDEFLATE = 1  # DSTORAGE_COMPRESSION_FORMAT_GDEFLATE
_codec = None
_decompress = None


def pillow():
    """Pillow, from the user's site-packages (which python -I leaves out), as tools/exe.py adds them for capstone."""
    try:
        from PIL import Image
    except ImportError:
        user_site = site.getusersitepackages()
        if user_site not in sys.path:
            sys.path.append(user_site)
        from PIL import Image
    return Image


def _gdeflate(tools_dir: Path, data: bytes, size: int) -> bytes:
    global _codec, _decompress
    if _codec is None:
        os.add_dll_directory(str(tools_dir))
        ctypes.WinDLL(str(tools_dir / "dstoragecore.dll"))
        dll = ctypes.WinDLL(str(tools_dir / "dstorage.dll"), winmode=0x1100)  # its own folder and system32

        class Guid(ctypes.Structure):
            _fields_ = [("bytes", ctypes.c_byte * 16)]
        iid = Guid()
        ctypes.memmove(iid.bytes, uuid.UUID(_CODEC_IID).bytes_le, 16)
        codec = ctypes.c_void_p()
        result = dll.DStorageCreateCompressionCodec(_GDEFLATE, 4, ctypes.byref(iid), ctypes.byref(codec))
        if result != 0 or not codec:
            raise RuntimeError(f"DirectStorage's GDeflate codec not made (0x{result & 0xFFFFFFFF:08X})")
        table = ctypes.cast(ctypes.cast(codec, ctypes.POINTER(ctypes.c_void_p))[0], ctypes.POINTER(ctypes.c_void_p))
        _decompress = ctypes.WINFUNCTYPE(ctypes.c_long, ctypes.c_void_p, ctypes.c_void_p, ctypes.c_size_t,
                                         ctypes.c_void_p, ctypes.c_size_t,
                                         ctypes.POINTER(ctypes.c_size_t))(table[4])  # DecompressBuffer
        _codec = codec
    out = ctypes.create_string_buffer(size)
    written = ctypes.c_size_t()
    result = _decompress(_codec, data, len(data), out, size, ctypes.byref(written))
    if result != 0 or written.value != size:
        raise RuntimeError(f"a GDeflate chunk didn't unpack (0x{result & 0xFFFFFFFF:08X}, {written.value} of {size})")
    return out.raw


def read_tex(path: Path, tools_dir: Path):
    """A .tex's first texture's top mip as a Pillow RGBA picture."""
    image = pillow()
    data = path.read_bytes()
    if data[:4] != b"TEX ":
        raise ValueError(f"{path} isn't a texture")
    pixel_format, _, width, height, _ = struct.unpack_from("<IHHHH", data, 0x2C)
    first, count = struct.unpack_from("<HH", data, 0x44)
    texture_count = data[8]
    pixels = b""
    for k in range(first, first + count):
        at, packed, size = struct.unpack_from("<III", data, 0x28 + 0x20 * texture_count + 0x10 * k)
        chunk = data[at:at + (packed >> 2)]
        pixels += chunk if packed >> 2 == size else _gdeflate(tools_dir, chunk, size)
    if pixel_format == BC7:
        pitch, rows = (width + 3) // 4 * 16, (height + 3) // 4
    elif pixel_format == RGBA8:
        pitch, rows = width * 4, height
    else:
        raise ValueError(f"{path}: pixel format 0x{pixel_format:X} isn't one this reads")
    padded = (pitch + 255) // 256 * 256
    raw = b"".join(pixels[r * padded:r * padded + pitch] for r in range(rows))
    if pixel_format == RGBA8:
        return image.frombytes("RGBA", (width, height), raw)
    header = struct.pack("<4s7I44s8I5I", b"DDS ", 124, 0x81007, height, width, len(raw), 0, 1, bytes(44),
                         32, 4, 0x30315844, 0, 0, 0, 0, 0, 0x1000, 0, 0, 0, 0)  # a DDS with a DX10 header
    picture = image.open(io.BytesIO(header + struct.pack("<5I", 98, 3, 0, 1, 0) + raw))  # 98: BC7_UNORM
    picture.load()
    return picture.convert("RGBA")


def texture_parts_file(texture_path: str, parts: list[tuple[str, tuple[int, int, int, int]]]) -> bytes:
    """A .utexpt (tools/sprites.py texture_parts reads one): the parts, then the texture's path, then their names."""
    table_at = 12
    path_at = table_at + 20 * len(parts)
    strings = texture_path.encode("ascii") + b"\0"
    names_at = []
    for name, _ in parts:
        names_at.append(path_at + len(strings))
        strings += name.encode("ascii") + b"\0"
    out = bytearray(struct.pack("<3I", path_at, table_at, len(parts)))
    for k, (_, corners) in enumerate(parts):
        out += struct.pack("<iIIII", names_at[k] - (table_at + 20 * k), *corners)
    return bytes(out + strings)
