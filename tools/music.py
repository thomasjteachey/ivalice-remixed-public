"""The remaster's music files (sound/music/music_NNNNN.sab) and ReMixed's new piece for track 99.

    python -I tools/music.py extract SAB OUT.hca                 the HCA stream of a .sab
    python -I tools/music.py build TEMPLATE.sab IN.hca OUT.sab   a .sab around IN.hca, with IN.hca's loop

A .sab is Square Enix's SEAD sound bank ("sabf"): a header with the file size at +0xC, a chunk table at +0x20 (16 bytes
an entry: a 4-byte name, its offset at +8) of "snd ", "seq ", "trk " and "mtrl". Every music file holds one sound
playing one track of one material, an HCA stream (codec 7, CRI's; the game's only music codec). Read 2026-11-28 from
the remaster's 100 music files (0006.pac):

- mtrl at its offset: +4 the count (1), +0x10 the entry's offset from mtrl. The entry (0x20 bytes): +4 channels, +5
  codec, +8 the sample rate, +0xC the loop's first sample, +0x10 its last (both 0 for a track that plays once),
  +0x14 the extra data's size, +0x18 the stream's size. The extra data follows: 0x10 bytes (1, 0x10, the HCA header's
  size, its block size, the loop's first and last HCA frame, the samples the encoder put before the music), then the
  HCA header, then the stream's frames.
- The snd entry: +0xC the volume (a float), +0x19 0x04 for a looping track (0 for one that plays once), +0x24 the
  length in seconds (a float: the loop's end). The seq entry's record after its 0x20-byte head (02 04 02 0C): +8 1
  for a looping track, +0xC the length again.

The remaster's own track 99 plays once; ReMixed's piece for it loops whole (recorded from the PS1, 182.02 s: the file
is two passes, looping over the second, so the loop's start has the first pass's tail as the end does).
"""
from __future__ import annotations

import struct
import sys
from pathlib import Path


def chunk(sab: bytes, name: bytes) -> int:
    for at in range(0x20, 0x80, 0x10):
        if sab[at:at + 4] == name:
            return struct.unpack_from("<I", sab, at + 8)[0]
    raise SystemExit(f"no {name!r} chunk")


def material(sab: bytes) -> int:
    """The offset of the (only) material entry."""
    mtrl = chunk(sab, b"mtrl")
    if struct.unpack_from("<H", sab, mtrl + 4)[0] != 1:
        raise SystemExit("this .sab has more than one material")
    return mtrl + struct.unpack_from("<I", sab, mtrl + 0x10)[0]


def extract(sab: bytes) -> bytes:
    entry = material(sab)
    if sab[entry + 5] != 7:
        raise SystemExit(f"codec {sab[entry + 5]}, not HCA (7)")
    extra, size = struct.unpack_from("<II", sab, entry + 0x14)
    return sab[entry + 0x30:entry + 0x20 + extra + size]


def hca_info(hca: bytes) -> dict:
    """The HCA header's fields this needs (big-endian chunks, each name's bytes possibly with bit 7 set)."""
    if hca[:4].translate(bytes(b & 0x7F for b in range(256))) != b"HCA\0":
        raise SystemExit("not an HCA stream")
    header = struct.unpack_from(">H", hca, 6)[0]
    info = {"header": header, "loop": None}
    at = 8
    while at < header:
        name = bytes(b & 0x7F for b in hca[at:at + 4])
        if name == b"fmt\0":
            info["channels"] = hca[at + 4]
            info["rate"] = int.from_bytes(hca[at + 5:at + 8], "big")
            info["frames"], info["insert"], info["append"] = struct.unpack_from(">IHH", hca, at + 8)
            at += 16
        elif name == b"comp":
            info["block"] = struct.unpack_from(">H", hca, at + 4)[0]
            at += 16
        elif name == b"dec\0":
            info["block"] = struct.unpack_from(">H", hca, at + 4)[0]
            at += 12
        elif name == b"loop":
            info["loop"] = struct.unpack_from(">IIHH", hca, at + 4)
            at += 16
        elif name == b"ciph":
            info["cipher"] = struct.unpack_from(">H", hca, at + 4)[0]
            at += 6
        elif name == b"rva\0":
            at += 8
        elif name == b"vbr\0":
            at += 8
        elif name == b"ath\0":
            at += 6
        elif name == b"comm":
            at += 5 + hca[at + 4:].index(b"\0") + 1
        elif name == b"pad\0":
            break
        else:
            raise SystemExit(f"an HCA chunk this doesn't know: {name!r}")
    return info


def build(template: bytes, hca: bytes, volume: float | None = None) -> bytes:
    """The template .sab with its material's stream replaced by `hca`, looping as `hca` does."""
    info = hca_info(hca)
    if info.get("cipher", 0):
        raise SystemExit("the HCA is enciphered; the game's music isn't")
    entry = material(template)
    sab = bytearray(template[:entry + 0x30])
    block, (first, last, before, after) = info["block"], info["loop"] or (0, 0, 0, 0)
    sab[entry + 4] = info["channels"]
    sab[entry + 5] = 7
    struct.pack_into("<I", sab, entry + 8, info["rate"])
    if info["loop"]:
        start = first * 1024 + before - info["insert"]
        end = (last + 1) * 1024 - after - info["insert"] - 1
    else:
        start = end = 0
    struct.pack_into("<IIII", sab, entry + 0xC, start, end, 0x10 + info["header"], len(hca) - info["header"])
    extra = struct.pack("<BBHHHHHI", 1, 0x10, info["header"], block, first, last, info["insert"], 0)
    sab[entry + 0x20:entry + 0x30] = extra
    sab += hca
    sab += bytes(-len(sab) % 0x10)
    struct.pack_into("<I", sab, 0xC, len(sab))
    # The loop's flags and the length (the loop's end, or the whole) in the sound and sequence entries.
    snd, seq = chunk(sab, b"snd "), chunk(sab, b"seq ")
    sound = snd + struct.unpack_from("<I", sab, snd + 0x10)[0]
    track = seq + struct.unpack_from("<I", sab, seq + 0x10)[0] + 0x20  # past the entry's 0x20-byte head
    if sab[sound:sound + 2] != b"\x18\xff" or sab[track:track + 4] != b"\x02\x04\x02\x0c":
        raise SystemExit("the template's sound or sequence entry isn't laid out as this expects")
    seconds = ((end + 1) if info["loop"] else info["frames"] * 1024 - info["insert"] - info["append"]) / info["rate"]
    sab[sound + 0x19] = 0x04 if info["loop"] else 0
    struct.pack_into("<f", sab, sound + 0x24, seconds)
    sab[track + 8] = 1 if info["loop"] else 0
    struct.pack_into("<f", sab, track + 0xC, seconds)
    if volume is not None:
        struct.pack_into("<f", sab, sound + 0xC, volume)
    return bytes(sab)


def main() -> None:
    if len(sys.argv) == 4 and sys.argv[1] == "extract":
        Path(sys.argv[3]).write_bytes(extract(Path(sys.argv[2]).read_bytes()))
    elif len(sys.argv) in (5, 6) and sys.argv[1] == "build":
        volume = float(sys.argv[5]) if len(sys.argv) == 6 else None
        Path(sys.argv[4]).write_bytes(build(Path(sys.argv[2]).read_bytes(), Path(sys.argv[3]).read_bytes(), volume))
    else:
        raise SystemExit(__doc__)


if __name__ == "__main__":
    main()
