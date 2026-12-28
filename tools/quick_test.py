"""Run small, named in-game checks against one warm harness process.

Case files live in tests/quick and contain one command per line. Values use Python-style integers (0x91, 12):

    name Lorne scene looks
    scenario 0x194
    wait unit battle_id=0x91 timeout=20
    expect unit battle_id=0x91 job=0x5b graphic=0x38

For a picture to check by eye, `shot NAME` saves the hidden window to work/harness/quick/CASE/NAME.png at that step;
every case also leaves pass.png (or fail.png) there as it ends. `expect field-visible` checks the battle renderer's
exit flag after a midscene join, where a set flag leaves dialogue over black.
`scenario 0x79 noted` starts a scene-first battle at its battle (its scene counted as seen). `defeat [UNIT...]`
downs the enemies (or those units, or with `defeat job=0x29` the units that match; `defeat but-one` leaves the nearest
enemy at 1 HP for a real hit to end the battle); `expect peek +0x2FCF86C 29 00 00 00`
wants those bytes at an address in the game's image; `expect reply 0x0 call +0x343AF8 9 8` wants that reply to a harness command (here: the world map's start check finds no event at Dorter); `orphan sprite job=0x29` takes that unit's sprite away from it
(no sprite answers for the unit, as once its body has gone to a crystal); `expect roster name_id=0x76` wants exactly one roster record so, and
`count=N` another number of them (`count=0`: a recruit turned down on its join screen isn't there).
`expect not-peek ADDRESS BYTE...` checks that a raw value has changed when the result can vary. `expect log-ms PATTERN
MIN MAX` wants the time in the last mod-log line matching PATTERN (its first "N ms") from MIN to MAX, `expect
log-frames` the same in its first "N frames"; `expect log-count PATTERN MIN MAX` wants that many mod-log lines
matching PATTERN so far (a condition set fired once, not at every walk). `addvar VAR N` adds N to an event variable
(var 0x32, a battle in rounds stepped on to a later round's entry). `show units` gives each unit's roster slot and
tile too. `show slots` (or
`roster`) prints the battle units' roster slots and ids into the case's output, `show units` their
jobs, skillsets, unlocked jobs and job fields (levels, learned abilities, JP); `copy roster 2 3`
copies roster slot 2's record into slot 3, a party member more (`sprites=0x29 job=0x29 name_id=25 level=0` on the end make
the copy someone else: in slot 50, the guest Rafa).
`key K` posts one key to the game's own window (never the desktop's input). `wait log PATTERN press=RETURN every=1`
confirms through dialogue until a log line comes; `wait world depth=D state=S` waits for a world-map menu, and
`wait var 0x27 1 timeout=60` for an event variable's value (the scenario: a hand-off taken).
`send trace on` logs each instruction of a ReMixed event as it's fetched (`wait log "step 0x1FD op 0x10"` waits for
one), and `show state` prints where the event is (its number, its last instruction).
A battle unit matches on its listing's fields (index, id, job, team, primary, secondary, battle_id, ...) and on its
live ones (turn, moved, acted, ability, charge, statuses, hp, right_hand; player and present, 1 or 0; shown, its
sprite drawn, 1, or 0 while erased or added hidden): `wait unit player=1 present=1 turn=1 timeout=300` waits for a
party unit's turn; `FIELD&MASK=V` compares only the
mask's bits (`dark_knight_learned&0xA00000=0xA00000`: those two abilities learned, whatever the rest). `FIELD!=V` wants
another value (`wait unit battle_id=0x8a y!=7`: off row 7). `poke unit FIELD=VALUE... offset=0x13 hex=08` writes bytes into every matching unit (`or=`
ORs them in), to set a unit up for a test: a skillset, a learned ability, a weapon. `ride [foe] [skillset=0xB0]` links the
first party unit on the field as a rider to the next party unit (with `foe`, the first enemy) as its mount, the
mount's primary skillset a monster's (the Chocobo's by default), as boarding would; they keep their own panels.

Waits (`wait log/unit/entry/event`, `advance`) run at the game's ×5 fast-forward (FAST_FORWARD), and fail once the
game has stalled, nothing changed for 45 s (Stall; `stall=S` on a wait, 0 never); docs/TESTING.md has both.

Start or restart the hidden game and print strict PASS/FAIL lines:

    python -I tools/quick_test.py --start tests/quick/lorne-scene.txt
    python -I tools/quick_test.py --restart tests/quick/araguay-entry.txt
"""

from __future__ import annotations

import argparse
import json
import os
import re
import shlex
import sys
import time
from contextlib import contextmanager
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import harness

SHOTS = harness.WORK / "harness" / "quick"


class CaseFailure(RuntimeError):
    pass


# How long a wait goes on with nothing changing (--stall, a wait's stall=S; 0 never) before it fails: no new log
# line, the same `state` (its frame counters aside) and a still screen. A wait that can't match any more (an event stuck
# on a black screen, a prompt nobody answers, a world map idle after the scene) then fails in under a minute instead of
# running out its timeout (batch B, 2026-11-29: three 300 s waits on a black screen, a 120 s one on a Fight/Flee box).
STALL = 45.0
# A case's hard limit in seconds (--case-limit; 0: none). A case that needs longer should start nearer what it checks
# (a scenario straight from the world map, a fixture) rather than play its way there.
CASE_LIMIT = 300.0
# Fast-forward wherever it can be (the harness's `speed 5`: the game's ×5 in battles and their events) while a case
# waits, its shots, films, keys and `wait seconds` at the game's own speed. A case that sets the speed itself (`send
# speed`) or says `fast-forward off` (one that times the game: a film, say) is left alone; --no-fast-forward for all.
FAST_FORWARD = True
# The boot's time (--boot-timeout), for a case's own restart too (run_cases sets it).
BOOT_TIMEOUT = 160.0


class Stall:
    """A wait's watch on the game: `check()` fails the wait once nothing has changed for `seconds` (see STALL). Looked
    at every SAMPLE seconds: the `state` line without its frame counters, how many log lines there are, and the screen
    as a small grid of brightness, which counts as moving once a cell has changed by more than MOVED since the last
    change (idle sprites and water stay under it; a camera, a box, text, a fade go over). On the idle world map the
    screen isn't counted (its animations go on while nothing happens). Anything it can't read counts as a change."""
    SAMPLE = 5.0
    MOVED = 24

    def __init__(self, seconds: float | None = None):
        self.seconds = STALL if seconds is None else seconds
        self.state: tuple | None = None
        self.frame: list[int] | None = None
        self.since = self.next = time.monotonic()

    @staticmethod
    def moved(frame: list[int] | None, before: list[int] | None) -> bool:
        if frame is None or before is None or len(frame) != len(before):
            return True
        return max(abs(a - b) for a, b in zip(frame, before)) > Stall.MOVED

    def check(self) -> None:
        if not self.seconds:
            return
        now = time.monotonic()
        if now < self.next:
            return
        self.next = now + self.SAMPLE
        try:
            text = harness.send("state")
            seen = (re.sub(r"world frames -?\d+, pad polls -?\d+,? ?", "", text), len(harness.log_lines()))
            frame = harness.frame_luma()
        except Exception:  # noqa: BLE001 - whatever can't be read counts as a change, never as a stall
            self.since = now
            return
        idle_world = "running event -1," in text and "world depth 1, top state 0," in text
        if seen != self.state or (not idle_world and self.moved(frame, self.frame)):
            self.state, self.frame, self.since = seen, frame, now
            return
        if now - self.since >= self.seconds:
            screen = ("the idle world map" if idle_world
                      else "a black screen" if frame and max(frame) < 16 else "a still screen")
            raise CaseFailure(f"stalled: nothing changed for {now - self.since:.0f} s (no log line, the same state, "
                              f"{screen}): {text}")


_SPEED_MISSING = False


@contextmanager
def fast_forward(on: bool):
    """The game's ×5 for a wait (FAST_FORWARD), the setting's speed again after it, however the wait ends."""
    global _SPEED_MISSING
    if not on or _SPEED_MISSING:
        yield
        return
    reply = harness.send("speed 5")
    if reply.startswith("error"):
        _SPEED_MISSING = True  # an older build's harness: waits at the game's own speed
        print(f"  (no fast-forward: {reply})")
        yield
        return
    try:
        yield
    finally:
        try:
            harness.send("speed off")
        except OSError:
            pass  # the game is gone: the case's own failure says so


def sets_own_speed(lines: list[str]) -> bool:
    """Whether a case sets the game's speed itself (`send speed ...`) or says `fast-forward off`."""
    return any(re.match(r"\s*(send\s+speed\b|fast-forward\s+off\b)", line, re.IGNORECASE) for line in lines)


def number(text: str) -> int:
    return int(text, 0)


def fields(words: list[str]) -> dict[str, int]:
    out = {}
    for word in words:
        if "=" not in word:
            raise CaseFailure(f"expected FIELD=VALUE, got {word!r}")
        key, value = word.split("=", 1)
        out[key.replace("-", "_")] = number(value)
    return out


def matches(item: dict, wanted: dict[str, int]) -> bool:
    """Every field equal; a `field&MASK` key compares only the mask's bits (`dark_knight_learned&0xA00000=0xA00000`),
    and a `field!` key (`FIELD!=V`) wants it to differ (`y!=7`: off row 7)."""
    def field(key: str) -> int | None:
        name, _, mask = key.rstrip("!").partition("&")
        value = item.get(name)
        return value & number(mask) if mask and value is not None else value
    return all((field(key) != value) if key.endswith("!") else (field(key) == value) for key, value in wanted.items())


def describe(wanted: dict[str, int]) -> str:
    return " ".join(f"{key}=0x{value:X}" for key, value in wanted.items())


# Jobs by the remaster's job index (Squire 0 ... Mime 19, the Dark Knight 20) whose learned abilities, JP and total JP
# are fields. "base" is index 0: the Squire's for a generic unit, a special character's own job's otherwise (Zalbag's
# Blade of Ruin: `base_learned&0xF00000=0xF00000`, its four abilities learned).
JOB_FIELDS = {"base": 0, "archer": 3, "summoner": 8, "thief": 9, "bard": 17, "dancer": 18, "dark_knight": 20}
# Where a record keeps the unlocked jobs (3 bytes, the high first: 0x800000 the Squire), the learned abilities (3 bytes a
# job, the high first), the JP and the total JP (halfwords): a roster record's, and a battle unit's (the PS1's +0x96,
# +0x99, +0xDC and +0x104, moved as the Event Instruction Upgrade's unit fields move them).
ROSTER_JOBS = (0x2F, 0x32, 0x80, 0xAE)
UNIT_JOBS, UNIT_SIZE = (0x9F, 0xA2, 0xF0, 0x11E), 0x200
# Job levels (a nibble a job, the even index high: 12 bytes, the remaster's 22 jobs) as `<job>_level` fields.
LEVEL_FIELDS = {"knight": 2, "black_mage": 6, "bard": 17, "dancer": 18, "dark_knight": 20}
ROSTER_LEVELS, UNIT_LEVELS, ROSTER_ERRAND = 0x74, 0xE4, 0x11E


def job_fields(r: bytes, at: tuple[int, int, int, int]) -> dict[str, int]:
    """A record's unlocked jobs and its Archer's, Bard's and Dancer's learned abilities, JP and total JP."""
    unlocked, learned, jp, total = at
    out = {"unlocked": int.from_bytes(r[unlocked:unlocked + 3], "big")}
    for job, k in JOB_FIELDS.items():
        out[f"{job}_learned"] = int.from_bytes(r[learned + 3 * k:learned + 3 * k + 3], "big")
        out[f"{job}_jp"] = int.from_bytes(r[jp + 2 * k:jp + 2 * k + 2], "little")
        out[f"{job}_total"] = int.from_bytes(r[total + 2 * k:total + 2 * k + 2], "little")
    return out


def level_fields(r: bytes, levels: int) -> dict[str, int]:
    """A record's job levels for LEVEL_FIELDS' jobs."""
    return {f"{job}_level": r[levels + k // 2] >> (0 if k & 1 else 4) & 0xF for job, k in LEVEL_FIELDS.items()}


def roster_records(data: bytes | None = None) -> list[dict]:
    """The roster records in use: slot, sprite set, name id (harness.cmd_roster's fields), job, EXP, level, raw HP and
    PA (+0x20, +0x29: 3 bytes each), and job fields."""
    if data is None:
        data = harness.peek_bytes(harness.image_base() + harness.ROSTER, harness.ROSTER_SIZE * harness.ROSTER_COUNT)
    found = []
    for k in range(len(data) // harness.ROSTER_SIZE):
        r = data[k * harness.ROSTER_SIZE:(k + 1) * harness.ROSTER_SIZE]
        if r[1] == 0xFF or not any(r[:4]):
            continue
        index = job_index(r[2])
        found.append({"slot": k, "sprites": r[0], "job": r[2], "exp": r[0x1C],
                      "raw_pa": int.from_bytes(r[0x29:0x2C], "little"),
                      "name_id": int.from_bytes(r[harness.ROSTER_NAME_ID:harness.ROSTER_NAME_ID + 4], "little"),
                      "errand": r[ROSTER_ERRAND], "gender": r[4], "secondary": r[7], "level": r[0x1D],
                      "brave": r[0x1E], "faith": r[0x1F], "raw_hp": int.from_bytes(r[0x20:0x23], "little"),
                      "jp": int.from_bytes(r[0x80 + 2 * index:0x82 + 2 * index], "little"),
                      "total_jp": int.from_bytes(r[0xAE + 2 * index:0xB0 + 2 * index], "little"),
                      **job_fields(r, ROSTER_JOBS), **level_fields(r, ROSTER_LEVELS)})
    return found


def job_index(job: int) -> int:
    """A job's place among the 22 a roster record keeps JP for: generic jobs 0-19, the Dark Knight and Onion Knight
    20 and 21, any other (a special character's own) the Squire's."""
    if 0x4A <= job < 0x5E:
        return job - 0x4A
    return job - 0x8C if job in (0xA0, 0xA1) else 0


# A battle unit's live fields beyond `units`' listing, read in one peek of the whole array: the turn flag, moved and
# acted, the pending action's ability and charge (0xFF none), the action statuses (+0x61: 8 Charging) and the HP.
UNIT_FIELDS = {"turn": (0x1B8, 1), "moved": (0x1B9, 1), "acted": (0x1BA, 1), "ability": (0x1A2, 2),
               "charge": (0x18D, 1), "statuses": (0x61, 1), "hp": (harness.UNIT_HP, 2), "right_hand": (0x20, 2),
               "bravery": (0x2B, 1), "pa": (0x3E, 1), "ma": (0x3F, 1), "speed": (0x40, 1),
               "flags": (6, 1),  # +6: gender, 0x10 joins at the battle's end, 0x08 from the roster, 0x01 written back
               "slot": (2, 1),  # +2: the roster slot it's written back to (0xFF none)
               "x": (0x4F, 1), "y": (0x50, 1)}  # its tile (PS1 +0x47, +0x48)


def unit_records() -> list[dict]:
    """The battle units (the in-game harness's fields), with their live fields and job fields read from memory."""
    base, units = harness.battle_units()
    if not base or not units:
        return units
    try:
        data = harness.peek_bytes(base, (max(u["index"] for u in units) + 1) * UNIT_SIZE)
    except (OSError, ValueError):
        return units  # no memory read back: the in-game fields only
    for u in units:
        at = u["index"] * UNIT_SIZE
        record = data[at:at + UNIT_SIZE]
        u["address"] = base + at
        for name, (offset, size) in UNIT_FIELDS.items():
            u[name] = int.from_bytes(record[offset:offset + size], "little")
        u["player"] = 1 if u["team"] & 0x08 else 0  # the player's to command (+5 & 8)
        # on the field (a formation's spare records have id 0xFF and no sprite; Grogh Heights' chocobos have id 0xFF
        # and a sprite, as harness.defeat counts them)
        u["present"] = 0 if u["id"] == 0xFF and u["sprite_palette"] == -1 else 1
        # a body that has turned to a crystal (+0x61 & 0x40) or a treasure chest (+0x62 & 1)
        u["gone"] = 1 if record[0x61] & 0x40 or record[0x62] & 0x01 else 0
        u.update(job_fields(record, UNIT_JOBS))
        u.update(level_fields(record, UNIT_LEVELS))
    return units


def show_units(_: object = None) -> None:
    """The battle units' jobs as a case's evidence: job, skillsets, unlocked jobs, and the job fields' levels, learned
    abilities and JP."""
    for u in unit_records():
        jobs = " ".join(f"{job} {u.get(f'{job}_level', '-')}/{u.get(f'{job}_learned', 0):06X}/{u.get(f'{job}_jp', 0)}"
                        for job in JOB_FIELDS)
        print(f"  unit {u['index']:2} battle id 0x{u['battle_id']:02X} sprites 0x{u['sprites']:02X} +1 0x{u['id']:02X} "
              f"roster slot 0x{u.get('slot', 0xFF):02X} tile ({u.get('x', -1)}, {u.get('y', -1)}) present {u['present']} "
              f"job 0x{u['job']:02X} team 0x{u['team']:02X} skillsets 0x{u['primary']:02X} 0x{u['secondary']:02X} unlocked 0x{u.get('unlocked', 0):06X} "
              f"(level/learned/JP) {jobs}")


def records(kind: str) -> list[dict]:
    if kind == "roster":
        return roster_records()
    return unit_records() if kind == "unit" else harness.battle_entries()


def poke_units(args: list[str], case: str) -> None:
    """poke unit FIELD=VALUE... offset=OFF hex=BYTES (or or=BYTES, ORed into what's there, or and=BYTES, ANDed): every
    matching unit."""
    wanted, offset, data, merge = {}, None, b"", ""
    for arg in args:
        key, value = arg.split("=", 1)
        if key == "offset":
            offset = number(value)
        elif key in ("hex", "or", "and"):
            data, merge = bytes.fromhex(value), key if key != "hex" else ""
        else:
            wanted[key.replace("-", "_")] = number(value)
    if offset is None or not data:
        raise CaseFailure("poke unit needs offset= and hex= (or or=)")
    chosen = find("unit", wanted)
    if not chosen:
        raise CaseFailure(f"poke unit: no unit {describe(wanted)}")
    for u in chosen:
        at = u["address"] + offset
        put = data
        if merge:
            was = harness.peek_bytes(at, len(data))
            put = bytes((a | b) if merge == "or" else (a & b) for a, b in zip(was, data))
        reply = harness.send(f"poke 0x{at:X} {put.hex()}")
        if reply.startswith("error"):
            raise CaseFailure(reply)
    print(f"PASS {case}: poked +0x{offset:X} {merge or '='} {data.hex()} on unit(s) {[u['index'] for u in chosen]}")


SPRITES, SPRITE_UNIT, UNIT_INDEX = 0xD3A410, 0x148, 0x1BC  # the unit sprites' list; a sprite's unit; a unit's index


def orphan_sprite(args: list[str], case: str) -> None:
    """orphan sprite FIELD=VALUE...: the matching unit's sprite is handed to an empty unit record, so no sprite answers
    for the unit, as once its body has gone to a crystal or a chest (the game finds a unit's sprite by walking the
    list at 0xD3A410 for the one whose unit, +0x148, has the unit's index, 0x22AA88). The battle isn't played on."""
    wanted = fields(args)
    chosen = find("unit", wanted)
    if len(chosen) != 1:
        raise CaseFailure(f"orphan sprite: {len(chosen)} units {describe(wanted)}")
    unit = chosen[0]
    base, _ = harness.battle_units()
    spare = next((base + k * UNIT_SIZE for k in range(20, -1, -1)
                  if harness.peek_bytes(base + k * UNIT_SIZE + 1, 1)[0] == 0xFF
                  and harness.peek_bytes(base + k * UNIT_SIZE + UNIT_INDEX, 1)[0] not in (unit["index"], 0xFF)), None)
    if spare is None:
        raise CaseFailure("orphan sprite: no empty unit record to hand the sprite to")
    node, moved = int.from_bytes(harness.peek_bytes(harness.image_base() + SPRITES, 8), "little"), 0
    for _ in range(64):
        if not node:
            break
        if int.from_bytes(harness.peek_bytes(node + SPRITE_UNIT, 8), "little") == unit["address"]:
            reply = harness.send(f"poke 0x{node + SPRITE_UNIT:X} {spare.to_bytes(8, 'little').hex(' ')}")
            if reply.startswith("error"):
                raise CaseFailure(reply)
            moved += 1
        node = int.from_bytes(harness.peek_bytes(node, 8), "little")
    if not moved:
        raise CaseFailure(f"orphan sprite: unit {unit['index']} has no sprite")
    print(f"PASS {case}: unit {unit['index']}'s sprite handed to the empty unit record "
          f"{(spare - base) // UNIT_SIZE}")


UNIT_LINK, UNIT_PRIMARY = 0x1B4, 0x12  # a rider's link is 0x80 | its mount's index, a mount's 0x40 | its rider's


def ride(args: list[str], case: str) -> None:
    """ride [foe] [skillset=0xB0]: the first party unit on the field (by battle index) becomes a rider, and the next
    party unit, or with foe the first enemy, its mount."""
    foe = "foe" in args
    skillset = fields([a for a in args if a != "foe"]).get("skillset", 0xB0)
    units = sorted(find("unit", {"present": 1}), key=lambda u: u["index"])
    party = [u for u in units if u["player"]]
    mounts = [u for u in units if not u["player"]] if foe else party[1:]
    if not party or not mounts:
        raise CaseFailure(f"ride needs a party unit and a{'n enemy' if foe else 'nother party unit'} on the field")
    rider, mount = party[0], mounts[0]
    for at, value in ((rider["address"] + UNIT_LINK, 0x80 | mount["index"]),
                      (mount["address"] + UNIT_LINK, 0x40 | rider["index"]),
                      (mount["address"] + UNIT_PRIMARY, skillset)):
        reply = harness.send(f"poke 0x{at:X} {value:02x}")
        if reply.startswith("error"):
            raise CaseFailure(reply)
    print(f"PASS {case}: unit {rider['index']} rides unit {mount['index']}, whose skillset is 0x{skillset:X}")


def find(kind: str, wanted: dict[str, int], items: list[dict] | None = None) -> list[dict]:
    items = records(kind) if items is None else items
    return [item for item in items if matches(item, wanted)]


def expect_record(kind: str, wanted: dict[str, int], case: str, line: int, items: list[dict] | None = None,
                  count: int | None = None) -> None:
    """Exactly one record so, or `count=N` of them (count=0: none)."""
    wanted = dict(wanted)
    count = wanted.pop("count", 1) if count is None else count
    found = find(kind, wanted, items)
    label = f"{kind} {describe(wanted)}" + (f" count={count}" if count != 1 else "")
    if len(found) != count:
        raise CaseFailure(f"{case}:{line}: {label}: expected {'exactly one' if count == 1 else count}, "
                          f"found {len(found)}")
    print(f"PASS {case}: {label}")


def wait_record(kind: str, wanted: dict[str, int], timeout: float, case: str, line: int,
                press: str | None = None, every: float = 1.0, film: Path | None = None,
                film_every: float = 1.0, stall: Stall | None = None) -> list[dict]:
    """Wait for a unit or entry record that matches, pressing `press` every `every` seconds meanwhile; with `film`,
    a frame every `film_every` seconds as wait_log_pressing takes them (a remaster scene, which logs nothing, framed
    up to its battle's first turn: tests/quick/wiegraf-duel-refused.txt)."""
    began = time.monotonic()
    deadline = began + timeout
    next_press = began + every
    next_frame = began
    while time.monotonic() < deadline:
        items = records(kind)
        if find(kind, wanted, items):
            print(f"PASS {case}: {kind} appeared ({describe(wanted)})")
            return items
        if film is not None and time.monotonic() >= next_frame:
            tenths = round((time.monotonic() - began) * 10)
            harness.shot(argparse.Namespace(file=film.with_name(f"{film.name}-{tenths:04d}.png")))
            next_frame = time.monotonic() + film_every
            continue
        if stall:
            stall.check()
        if press and time.monotonic() >= next_press:
            harness.send(f"key {press}")
            next_press = time.monotonic() + every
        time.sleep(0.25)
    raise CaseFailure(f"{case}:{line}: {kind} did not appear in {timeout:g}s ({describe(wanted)})")


def wait_log_pressing(pattern: str, timeout: float, before: int, press: str | None, every: float,
                      film: Path | None = None, film_every: float = 1.0, stall: Stall | None = None) -> bool:
    """Whether a log line matching pattern beyond the first `before` comes within timeout, pressing `press` (if any)
    every `every` seconds meanwhile, as a player confirming through a scene would. With `film` (a path's start), a
    frame every `film_every` seconds while waiting (film-NNNN.png, tenths of a second into the wait): the last one
    is the scene just before the line came, whatever the presses closed on the way."""
    began = time.monotonic()
    deadline = began + timeout
    next_press = began + every
    next_frame = began
    while time.monotonic() < deadline:
        if harness.count_log(pattern) > before:
            return True
        if film is not None and time.monotonic() >= next_frame:
            tenths = round((time.monotonic() - began) * 10)
            harness.shot(argparse.Namespace(file=film.with_name(f"{film.name}-{tenths:04d}.png")))
            next_frame = time.monotonic() + film_every
            continue  # the line may have come while the frame was taken: look before any press
        if stall:
            stall.check()
        if press and time.monotonic() >= next_press:
            harness.send(f"key {press}")
            next_press = time.monotonic() + every
        time.sleep(0.1 if film is not None else 0.25)
    return harness.count_log(pattern) > before


def wait_peek_pressing(at: int, wanted: bytes, timeout: float, press: str | None, every: float,
                      film: Path | None = None, film_every: float = 1.0) -> bool:
    """Whether the bytes at `at` become `wanted` within timeout, pressing and filming as wait_log_pressing does."""
    began = time.monotonic()
    deadline = began + timeout
    next_press = began + every
    next_frame = began
    while time.monotonic() < deadline:
        if harness.peek_bytes(at, len(wanted)) == wanted:
            return True
        if film is not None and time.monotonic() >= next_frame:
            tenths = round((time.monotonic() - began) * 10)
            harness.shot(argparse.Namespace(file=film.with_name(f"{film.name}-{tenths:04d}.png")))
            next_frame = time.monotonic() + film_every
            continue
        if press and time.monotonic() >= next_press:
            harness.send(f"key {press}")
            next_press = time.monotonic() + every
        time.sleep(0.1 if film is not None else 0.25)
    return harness.peek_bytes(at, len(wanted)) == wanted


def path_name(path: Path) -> str:
    return path.stem


SNAPSHOT_KEEPERS = {"expect", "shot", "show"}  # commands after which a wait's listing still holds (run_case)


# The mod's Config.json as it was before a case's `config` step changed it, put back as the case ends.
_config_kept: tuple[Path, bytes | None] | None = None


def mod_config_path() -> Path:
    """The mod's own settings file, where Reloaded-II's Configure Mod saves them."""
    settings = json.loads((Path(os.environ["APPDATA"]) / "Reloaded-Mod-Loader-II" / "ReloadedII.json")
                          .read_text(encoding="utf-8-sig"))
    return Path(settings["ModUserConfigDirectory"]) / harness.MOD_ID / "Config.json"


def set_mod_config(name: str, text: str) -> None:
    """`config NAME VALUE`: one setting in the mod's real Config.json, as Configure Mod saves it with the game open (the
    mod reads the file again: Options.RefreshSettings), not the harness's `option` for the run only. Kept as it was
    and put back as the case ends."""
    global _config_kept
    path = mod_config_path()
    if _config_kept is None:
        _config_kept = (path, path.read_bytes() if path.exists() else None)
    value: object = {"true": True, "false": False}.get(text.lower(), text)
    if isinstance(value, str) and re.fullmatch(r"-?(0x[0-9a-fA-F]+|\d+)", value):
        value = int(value, 0)
    data = json.loads(path.read_text(encoding="utf-8-sig")) if path.exists() else {}
    data[name] = value
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")


def restore_mod_config() -> None:
    global _config_kept
    if _config_kept is None:
        return
    path, kept = _config_kept
    _config_kept = None
    if kept is None:
        path.unlink(missing_ok=True)
    else:
        path.write_bytes(kept)
    print(f"  {path.name} put back as it was")


def run_case(path: Path) -> None:
    try:
        run_case_steps(path)
    finally:
        restore_mod_config()


def run_case_steps(path: Path) -> None:
    case_file = path
    case = path.stem
    started = time.monotonic()
    snapshots: dict[str, list[dict]] = {}
    starting_logs = harness.log_lines()
    log_matches: dict[str, int] = {}
    source_lines = path.read_text(encoding="utf-8").splitlines()
    fast = FAST_FORWARD and not sets_own_speed(source_lines)
    harness.case_deadline = started + CASE_LIMIT if CASE_LIMIT > 0 else None
    for line_number, source in enumerate(source_lines, 1):
        source = source.strip()
        if not source or source.startswith("#"):
            continue
        if source.split(maxsplit=1)[0].lower() == "name":
            case = source[4:].strip()  # as written: an apostrophe in a name ("Luso's") is no quote
            continue
        words = shlex.split(source, comments=True)
        command, args = words[0].lower(), words[1:]
        # A `wait unit` (or entry) keeps the listing it matched for the expects right after it, which check that same
        # moment. Anything else lets the game go on, so the expects after it read the units afresh. Kept for the rest
        # of the case, the snapshot of the double's entrance on Mount Bervenia answered the expects about its copies
        # two waits later (all "not shown" though the copies were drawn; tests/quick/bervenia-copies-entrances.txt).
        if command not in SNAPSHOT_KEEPERS:
            snapshots.clear()
        try:
            if command == "name":
                case = " ".join(args)
            elif command == "scenario":
                if not harness.on_world_map(5):
                    raise CaseFailure("scenario requires the idle world map")
                # scenario N [noted] [event=E]: event= loads E for it (the remaster's own scenes, whose events a
                # requested start doesn't load: tests/quick/lionel-in-sight.txt).
                scenario = number(args[0])
                noted = " noted" if any(a.lower() == "noted" for a in args[1:]) else ""
                event = next((f" event {number(a.split('=', 1)[1]):X}" for a in args[1:] if a.startswith("event=")), "")
                reply = harness.send(f"scenario {scenario:X}{noted}{event}")
                if reply.startswith("error"):
                    raise CaseFailure(reply)
            elif command == "restart":
                # restart [keep-saves] [location=N]: the game stopped and started again within the case, so a save
                # the case made loads (keep-saves) in the same laptop run, with no one else's run between to put the
                # start saves back. Log waits count from the new game.
                keep = any(a.lower() == "keep-saves" for a in args)
                location = next((number(a.split("=", 1)[1]) for a in args if a.startswith("location=")), None)
                harness.stop(argparse.Namespace())
                gone_by = time.monotonic() + 30  # the stop doesn't wait for the process to exit
                while harness.game_running():
                    if time.monotonic() > gone_by:
                        raise CaseFailure("the game was still running 30 s after the stop")
                    time.sleep(0.5)
                start_game(location, BOOT_TIMEOUT, keep_saves=keep)
                starting_logs = harness.log_lines()
                log_matches.clear()
                print(f"PASS {case}: restarted{' with the saves kept' if keep else ''}")
            elif command == "setvar":
                reply = harness.send(f"setvar {number(args[0])} {number(args[1])}")
                if reply.startswith("error"):
                    raise CaseFailure(reply)
            elif command == "addvar":
                # addvar VAR N: the variable N more than it is (var 0x32, the battle entry, stepped on to a later
                # round of a mission in rounds, whose entries are consecutive slots: brave-story-zalbag-rounds.txt)
                variable = number(args[0])
                reply = harness.send(f"var {variable}")
                if reply.startswith("error"):
                    raise CaseFailure(reply)
                value = number(reply.rsplit(" ", 1)[1]) + number(args[1])
                reply = harness.send(f"setvar {variable} {value}")
                if reply.startswith("error"):
                    raise CaseFailure(reply)
                print(f"  var 0x{variable:X} = 0x{value:X}")
            elif command == "send":
                reply = harness.send(" ".join(args))
                if reply.startswith("error"):
                    raise CaseFailure(reply)
                print("\n".join(f"  {line}" for line in reply.splitlines()))  # what it says, as evidence
            elif command == "poke" and args and args[0] == "unit":
                poke_units(args[1:], case)
            elif command == "ride":
                ride(args, case)
            elif command == "orphan" and args and args[0] == "sprite":
                orphan_sprite(args[1:], case)
            elif command == "copy" and args and args[0] == "roster":
                # copy roster FROM TO [sprites=S] [job=J] [name_id=N] [level=N] [right_hand=I] [free=1]: a party member more, or with those fields
                # someone else (a guest in slots 50-53: sprites=0x29 job=0x29 name_id=25 is the guest Rafa)
                source, target = number(args[1]), number(args[2])
                base = harness.image_base() + harness.ROSTER
                record = bytearray(harness.peek_bytes(base + source * harness.ROSTER_SIZE, harness.ROSTER_SIZE))
                record[1] = target  # a roster unit's id is its slot
                for arg in args[3:]:
                    field, _, value = arg.partition("=")
                    if field == "sprites":
                        record[0] = number(value)
                    elif field == "job":
                        record[2] = number(value)  # +0x02 (roster_records' job)
                    elif field == "name_id":
                        record[harness.ROSTER_NAME_ID:harness.ROSTER_NAME_ID + 4] = number(value).to_bytes(4, "little")
                    elif field == "level":
                        record[0x1D] = number(value)
                    elif field == "free":
                        # free=1: the record left as DismissUnit leaves one, its place marked empty (+1 0xFF) and the
                        # rest as it was (an earlier build's guest sent away: bariaus-valley-freed-agrias.txt)
                        if number(value):
                            record[1] = 0xFF
                    elif field == "right_hand":
                        # its weapon (+0x14; 0x13 a Broadsword): the formation stops on a warning box for a unit
                        # whose job command its weapon can't use (a copy of Ramza made a Holy Knight)
                        record[0x14:0x16] = number(value).to_bytes(2, "little")
                    else:
                        raise CaseFailure(f"copy roster: unknown field {field!r}")
                reply = harness.send(f"poke 0x{base + target * harness.ROSTER_SIZE:X} {record.hex(' ')}")
                if reply.startswith("error"):
                    raise CaseFailure(reply)
            elif command == "show":  # a listing into the case's output, as evidence: slots, roster, units or state
                if args[0].lower() == "state":  # where the running event is: its number, its last instruction
                    print(f"  state: {harness.send('state')}")
                elif args[0].lower() == "learned":  # show learned [SLOT]: a roster record's learned abilities, by job
                    slot = number(args[1]) if len(args) > 1 else 0
                    record = harness.peek_bytes(harness.image_base() + harness.ROSTER + slot * harness.ROSTER_SIZE,
                                                harness.ROSTER_SIZE)
                    learned = ROSTER_JOBS[1]
                    print(f"  roster slot {slot} learned: " + " ".join(
                        record[learned + 3 * k:learned + 3 * k + 3].hex() for k in range(22)))
                else:
                    {"slots": harness.cmd_slots, "roster": harness.cmd_roster, "units": show_units,
                     "sprites": harness.cmd_sprites, "sprite-positions": harness.cmd_sprite_positions}[args[0].lower()](None)
            elif command == "advance":
                # advance world|opening|event N [timeout=S] [every=S] [shots=1]: with shots, a frame of the scene
                # before each press, in the case's folder (advance-NNNN.png, tenths of a second in).
                timeout, every, shots = 45.0, 0.25, False
                positional = []
                for arg in args:
                    if arg.startswith("timeout="):
                        timeout = float(arg.split("=", 1)[1])
                    elif arg.startswith("every="):
                        every = float(arg.split("=", 1)[1])
                    elif arg.startswith("shots="):
                        shots = arg.split("=", 1)[1] not in ("0", "no")
                    else:
                        positional.append(arg)
                reached = " ".join(positional)
                with fast_forward(fast and not shots):
                    result = harness.advance(reached, timeout, every=every, shots=shots,
                                             shot_dir=SHOTS / path_name(case_file) if shots else None)
                if reached == "world" and not harness.on_world_map(2):
                    raise CaseFailure("world map was not reached")
                if reached == "opening" and result["op"] != 0xDB:
                    raise CaseFailure("battle opening END was not reached")
            elif command == "formation":
                options = fields(args)
                if not harness.formation(options.get("units", 1), options.get("second", 0),
                                         "yes" if options.get("reveal", 0) else "no", ask_wait=1):
                    raise CaseFailure("formation did not commence")
            elif command == "wait":
                kind = args[0].lower()
                if kind in ("unit", "entry"):
                    wanted = {}
                    timeout, press, every, film, film_every, stall = 20.0, None, 1.0, None, 1.0, None
                    for arg in args[1:]:
                        key, value = arg.split("=", 1)
                        key = key.replace("-", "_")
                        if key == "timeout":
                            timeout = float(value)
                        elif key == "stall":
                            stall = float(value)
                        elif key == "press":
                            press = value
                        elif key == "every":
                            every = float(value)
                        elif key == "film":
                            film = SHOTS / path_name(case_file) / value
                        elif key == "film_every":
                            film_every = float(value)
                        else:
                            wanted[key] = number(value)
                    with fast_forward(fast and film is None):
                        snapshots[kind] = wait_record(kind, wanted, timeout, case, line_number, press, every, film,
                                                      film_every, Stall(stall))
                elif kind == "log":
                    # wait log PATTERN [timeout=S] [press=KEY every=S] [film=NAME [film_every=S]]: with film, frames
                    # NAME-NNNN.png in the case's folder while waiting (tenths of a second in), the last one just
                    # before the line came.
                    timeout, press, every, film, film_every, stall = 20.0, None, 1.0, None, 1.0, None
                    patterns = []
                    for arg in args[1:]:
                        if arg.startswith("timeout="):
                            timeout = float(arg.split("=", 1)[1])
                        elif arg.startswith("stall="):
                            stall = float(arg.split("=", 1)[1])
                        elif arg.startswith("press="):
                            press = arg.split("=", 1)[1]
                        elif arg.startswith("every="):
                            every = float(arg.split("=", 1)[1])
                        elif arg.startswith("film="):
                            film = SHOTS / path_name(case_file) / arg.split("=", 1)[1]
                        elif arg.startswith("film_every="):
                            film_every = float(arg.split("=", 1)[1])
                        else:
                            patterns.append(arg)
                    pattern = " ".join(patterns)
                    if pattern not in log_matches:
                        log_matches[pattern] = harness.count_log(pattern, starting_logs)
                    with fast_forward(fast and film is None):
                        found = wait_log_pressing(pattern, timeout, log_matches[pattern], press, every, film,
                                                  film_every, Stall(stall))
                    if not found:
                        raise CaseFailure(f"log did not match {pattern!r} in {timeout:g}s")
                    log_matches[pattern] += 1
                    print(f"PASS {case}: log matched {pattern!r}")
                elif kind == "peek":
                    # wait peek +ADDRESS BYTE... [timeout=S] [press=KEY every=S] [film=NAME [film_every=S]]: until
                    # those bytes are at an address in the game's image (the game mode at +0xC6B1CC, say), pressing
                    # and filming meanwhile as `wait log` does.
                    timeout, press, every, film, film_every = 20.0, None, 1.0, None, 1.0
                    hexes = []
                    for arg in args[2:]:
                        if arg.startswith("timeout="):
                            timeout = float(arg.split("=", 1)[1])
                        elif arg.startswith("press="):
                            press = arg.split("=", 1)[1]
                        elif arg.startswith("every="):
                            every = float(arg.split("=", 1)[1])
                        elif arg.startswith("film="):
                            film = SHOTS / path_name(case_file) / arg.split("=", 1)[1]
                        elif arg.startswith("film_every="):
                            film_every = float(arg.split("=", 1)[1])
                        else:
                            hexes.append(arg)
                    wanted = bytes.fromhex("".join(hexes))
                    at = harness.image_base() + number(args[1][1:]) if args[1].startswith("+") else number(args[1])
                    if not wait_peek_pressing(at, wanted, timeout, press, every, film, film_every):
                        got = harness.peek_bytes(at, len(wanted))
                        raise CaseFailure(f"peek {args[1]} not {wanted.hex(' ')} in {timeout:g}s (it's {got.hex(' ')})")
                    print(f"PASS {case}: peek {args[1]} = {wanted.hex(' ')}")
                elif kind == "seconds":
                    time.sleep(float(args[1]))
                elif kind == "lit":
                    # wait lit [timeout=S]: until the window shows more than a black screen (a slow boot's version
                    # select or title: a fixed wait sent its keys at black frames, 2026-12-16), no keys sent.
                    timeout = float(next((a.split("=", 1)[1] for a in args[1:] if a.startswith("timeout=")), "240"))
                    until = time.monotonic() + timeout
                    while not ((frame := harness.frame_luma()) and sum(v > 24 for v in frame) >= 3):
                        if time.monotonic() > until:
                            raise CaseFailure(f"the screen stayed black for {timeout:g}s")
                        time.sleep(1)
                    print(f"PASS {case}: the screen is lit")
                elif kind == "event":
                    # wait event none timeout=S: until no event runs (one that holds on a line fails it), no keys sent.
                    timeout = float(next((a.split("=", 1)[1] for a in args[2:] if a.startswith("timeout=")), "60"))
                    stall = Stall(next((float(a.split("=", 1)[1]) for a in args[2:] if a.startswith("stall=")), None))
                    until = time.monotonic() + timeout
                    with fast_forward(fast):
                        while harness.game_state()["event"] != -1:
                            if time.monotonic() > until:
                                raise CaseFailure(f"an event still runs after {timeout:g}s")
                            stall.check()
                            time.sleep(1)
                    print(f"PASS {case}: no event runs")
                elif kind == "world":
                    options = {key: float(value) for key, value in (arg.split("=", 1) for arg in args[1:])}
                    try:
                        harness.wait_world_state(int(options["depth"]), int(options["state"]),
                                                 options.get("timeout", 15.0))
                    except RuntimeError as error:
                        raise CaseFailure(str(error)) from error
                    print(f"PASS {case}: world menu depth {int(options['depth'])}, state {int(options['state'])}")
                elif kind == "var":
                    # wait var N VALUE [timeout=S]: until an event variable has that value (var 0x27 the scenario: a
                    # hand-off taken, however long the event's closing fade runs), no keys sent.
                    variable, expected = number(args[1]), number(args[2])
                    timeout = float(next((a.split("=", 1)[1] for a in args[3:] if a.startswith("timeout=")), "20"))
                    until = time.monotonic() + timeout
                    with fast_forward(fast):
                        while (actual := number(harness.send(f"var {variable}").rsplit(" ", 1)[1])) != expected:
                            if time.monotonic() > until:
                                raise CaseFailure(f"var 0x{variable:X} not 0x{expected:X} in {timeout:g}s "
                                                  f"(it's 0x{actual:X})")
                            time.sleep(0.5)
                    print(f"PASS {case}: var 0x{variable:X} came to 0x{expected:X}")
                else:
                    raise CaseFailure("wait supports unit, entry, log, peek, var, world, event, lit, or seconds")
            elif command == "config":
                set_mod_config(args[0], args[1])
                print(f"  {args[0]} = {args[1]} in the mod's Config.json")
            elif command == "fast-forward":
                pass  # `fast-forward off`: this case's waits at the game's own speed (read before the case runs)
            elif command == "key":
                pause = 0.5
                for arg in args[1:]:
                    if arg.startswith("wait="):
                        pause = float(arg.split("=", 1)[1])
                for _ in range(int(next((a.split("=", 1)[1] for a in args[1:] if a.startswith("times=")), "1"))):
                    reply = harness.send(f"key {args[0]}")
                    if reply.startswith("error"):
                        raise CaseFailure(reply)
                    time.sleep(pause)
            elif command == "shot":
                path = SHOTS / path_name(case_file) / f"{args[0]}.png"
                harness.shot(argparse.Namespace(file=path))
            elif command == "film":
                # film NAME SECONDS [every=S] [press=KEY]: frames NAME-NNNN.png (tenths of a second in) for that long, an
                # action's animation and the numbers it shows over its targets; with press, KEY after each frame (a
                # quote box an ability may bring up waits for it).
                every = float(next((a.split("=", 1)[1] for a in args[2:] if a.startswith("every=")), "0.5"))
                press = next((a.split("=", 1)[1] for a in args[2:] if a.startswith("press=")), None)
                start = next_frame = time.monotonic()
                while next_frame < start + float(args[1]):
                    tenths = round((time.monotonic() - start) * 10)
                    harness.shot(argparse.Namespace(file=SHOTS / path_name(case_file) / f"{args[0]}-{tenths:04d}.png"))
                    if press:
                        harness.send(f"key {press}")
                    next_frame += every
                    time.sleep(max(0.0, next_frame - time.monotonic()))
            elif command == "defeat":
                # defeat [UNIT...] or defeat FIELD=VALUE...: the enemies, those battle units, or the units that match
                # (`defeat job=0x29`: a guest downed, whatever its place among the units).
                # defeat but-one: the enemies but the nearest, which is left at 1 HP for a real hit to end the battle.
                if [a.lower() for a in args] == ["but-one"]:
                    chosen = harness.defeat(None, but_one=True)
                    if not chosen:
                        raise CaseFailure("defeat found no active enemy units")
                    print(f"PASS {case}: defeated units {chosen[:-1]}, unit {chosen[-1]} at 1 HP")
                    continue
                if any("=" in a for a in args):
                    chosen = [u["index"] for u in find("unit", fields(args))]
                    if not chosen:
                        raise CaseFailure(f"defeat: no unit {describe(fields(args))}")
                    chosen = harness.defeat(chosen)
                else:
                    chosen = harness.defeat([number(a) for a in args] or None)
                if not chosen:
                    raise CaseFailure("defeat found no active enemy units")
                print(f"PASS {case}: defeated units {chosen}")
            elif command == "expect":
                kind = args[0].lower()
                if kind in ("unit", "entry", "roster"):
                    wanted = fields(args[1:])
                    count = wanted.pop("count", 1)
                    expect_record(kind, wanted, case, line_number, snapshots.get(kind), count)
                elif kind == "reply":
                    # expect reply EXPECTED COMMAND...: the harness's reply to a command, exactly (its first line):
                    # `expect reply 0x0 call +0x343AF8 9 8`, no world-map start at Dorter
                    expected, command = args[1], " ".join(args[2:])
                    reply = harness.send(command).splitlines()
                    actual = reply[0].strip() if reply else ""
                    if actual != expected:
                        raise CaseFailure(f"{command}: expected {expected}, got {actual}")
                    print(f"PASS {case}: {command} -> {actual}")
                elif kind == "var":
                    variable, expected = number(args[1]), number(args[2])
                    reply = harness.send(f"var {variable}")
                    actual = number(reply.rsplit(" ", 1)[1])
                    if actual != expected:
                        raise CaseFailure(f"var 0x{variable:X}: expected 0x{expected:X}, got 0x{actual:X}")
                    print(f"PASS {case}: var 0x{variable:X}=0x{actual:X}")
                elif kind in ("peek", "not-peek"):
                    # expect peek/not-peek ADDRESS BYTE...: the bytes there (hex; `+0x2FCF86C` in the game's image,
                    # `[[+0x3CC96B8]+0x24280]+0x18` one behind pointers, as `send peek` takes it)
                    expected_bytes = bytes.fromhex("".join(args[2:]))
                    if args[1].startswith("["):
                        text = harness.send(f"peek {args[1]} {len(expected_bytes)}")
                        if text.startswith("error"):
                            raise CaseFailure(f"peek {args[1]}: {text}")
                        actual_bytes = b"".join(bytes.fromhex(line[6:6 + 47].strip())
                                                for line in text.splitlines()[1:])[:len(expected_bytes)]
                    else:
                        at = harness.image_base() + number(args[1][1:]) if args[1].startswith("+") else number(args[1])
                        actual_bytes = harness.peek_bytes(at, len(expected_bytes))
                    if kind == "peek" and actual_bytes != expected_bytes:
                        raise CaseFailure(f"peek {args[1]}: expected {expected_bytes.hex(' ')}, got {actual_bytes.hex(' ')}")
                    if kind == "not-peek" and actual_bytes == expected_bytes:
                        raise CaseFailure(f"peek {args[1]}: expected a value other than {expected_bytes.hex(' ')}")
                    print(f"PASS {case}: peek {args[1]} {'=' if kind == 'peek' else '!='} {actual_bytes.hex(' ')}")
                elif kind == "log-count":
                    # expect log-count PATTERN MIN MAX: how many mod-log lines match PATTERN (a regex) so far, from MIN
                    # to MAX: `expect log-count "condition set 4 fires" 1 2`, a set fired once (a walk may log it
                    # twice as it hands on) and not again at every walk (brave-story-zalbag-rounds.txt)
                    pattern, low, high = args[1], int(args[2]), int(args[3])
                    hits = sum(1 for line in harness.log_lines() if re.search(pattern, line))
                    if not low <= hits <= high:
                        raise CaseFailure(f"{pattern!r}: {hits} log line(s), expected {low} to {high}")
                    print(f"PASS {case}: {pattern!r} {hits} log line(s)")
                elif kind in ("log-ms", "log-frames"):
                    # expect log-ms PATTERN MIN MAX: the last mod-log line matching PATTERN (a regex) gives a time, its
                    # first "N ms" (log-frames: "N frames"), from MIN to MAX: `expect log-frames "Our master.*starts
                    # typing" 0 30`, how soon a line came in after the one before it was typed in full (TextProgress)
                    unit = kind[4:]
                    pattern, low, high = args[1], float(args[2]), float(args[3])
                    hits = [line for line in harness.log_lines() if re.search(pattern, line)]
                    if not hits:
                        raise CaseFailure(f"no log line matched {pattern!r}")
                    timed = re.search(r"(\d+) " + unit, hits[-1])
                    if not timed:
                        raise CaseFailure(f"{hits[-1].strip()!r} gives no time in {unit}")
                    value = int(timed.group(1))
                    if not low <= value <= high:
                        raise CaseFailure(f"{pattern!r}: {value} {unit}, expected {low:g} to {high:g}")
                    print(f"PASS {case}: {pattern!r} {value} {unit}")
                elif kind == "field-visible":
                    flag = int.from_bytes(harness.peek_bytes(harness.image_base() + 0x2FF9E00, 4), "little")
                    if flag:
                        raise CaseFailure(f"battle renderer exit flag is {flag}; the field is hidden")
                    print(f"PASS {case}: battle renderer remains active")
                else:
                    raise CaseFailure("expect supports unit, entry, roster, var, peek, not-peek, log-count, log-ms, log-frames, "
                                      "or field-visible")
            else:
                raise CaseFailure(f"unknown command {command!r}")
        except (IndexError, ValueError) as error:
            raise CaseFailure(f"{path}:{line_number}: {error}") from error
        except harness.CaseTimeLimit as error:
            raise CaseFailure(f"{case}:{line_number}: {error}, {CASE_LIMIT:g}s") from error
        except CaseFailure as error:
            if str(error).startswith(f"{case}:") or str(error).startswith(str(path)):
                raise
            raise CaseFailure(f"{case}:{line_number}: {error}") from error
    harness.case_deadline = None
    print(f"PASS {case}: complete in {time.monotonic() - started:.1f}s")


def start_game(location: int | None = None, boot_timeout: float = 160, new_game_plus: bool = False,
               title: bool = False, keep_saves: bool = False, cleared: str | None = None,
               no_saves: bool = False, saves: Path | None = None) -> None:
    """Start the hidden game from the clean save and wait for its world map; with title, leave it at the title (no
    autopilot to the world map: the title's own cases, such as tests/quick/title-plaque.txt); with keep_saves, from the
    saves as the last run left them; with saves, from a player's own save files (Continue loads the newest)."""
    if harness.game_running():
        if not harness.answering():
            raise CaseFailure("the game is running without the quick-test harness; stop it first")
        return
    loaded = keep_saves or saves is not None
    args = argparse.Namespace(world=not title, script=None, timeout=120.0, keep_saves=keep_saves, location=location,
                              new_game_plus=new_game_plus, until_loaded=loaded, cleared=cleared,
                              boot=boot_timeout, no_saves=no_saves, saves=saves)
    harness.start(args)
    if title:
        return
    if not loaded:
        try:
            harness.wait_world_ready(boot_timeout)
        except RuntimeError as error:  # a case's failure, so that a batch goes on and the stuck screen is kept
            raise CaseFailure(str(error)) from error
        return
    # A save the last run made can load somewhere other than the idle world map (one made between scenarios loads
    # into the between-battles menu): the boot presses Enter only until a save is in, and only its end is waited for.
    deadline = time.time() + boot_timeout
    while "autopilot done true" not in (state := harness.send("state")):
        if time.time() > deadline:
            raise CaseFailure(f"the boot script did not finish: {state}")
        time.sleep(0.5)


def final_frame(case: Path, outcome: str) -> None:
    """Every case's evidence: the hidden window as the case ends, work/harness/quick/CASE/pass.png (or fail.png), so a
    result can be checked by eye afterwards. Only a picture: nothing is driven from it."""
    if not harness.game_running():
        return
    try:
        harness.shot(argparse.Namespace(file=SHOTS / path_name(case) / f"{outcome}.png"))
    except (OSError, SystemExit) as error:
        print(f"  (no {outcome} frame: {error})")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("cases", nargs="+", type=str,
                        help="case files; with --restart-each, LOC@CASE starts that case at world location LOC")
    parser.add_argument("--start", action="store_true", help="start the hidden game if needed and wait for its world map")
    parser.add_argument("--restart", action="store_true", help="stop any prior hidden game, then start from a clean save")
    parser.add_argument("--restart-each", action="store_true",
                        help="a clean save before every case (a batch of cases that each start from the world map); "
                             "a failed case doesn't stop the rest")
    parser.add_argument("--stop", action="store_true", help="stop the hidden game after the cases")
    parser.add_argument("--location", type=lambda text: int(text, 0), default=None,
                        help="start the save at this world location (2 is Eagrose, which has a tavern)")
    parser.add_argument("--new-game-plus", action="store_true",
                        help="start the save as a New Game+ (the remaster's, as from a cleared save)")
    parser.add_argument("--title", action="store_true",
                        help="leave the started game at the title instead of going on to the world map")
    parser.add_argument("--cleared", nargs="?", const="", metavar="ID=VALUE,...",
                        help="start the save as a cleared game (the title's New Game+ lists it), with these event "
                             "variables and flags in it (harness.py start --cleared)")
    parser.add_argument("--no-saves", action="store_true",
                        help="with --title: no saves for the run, so the title has no Continue and Enter is New Game")
    parser.add_argument("--keep-saves", action="store_true",
                        help="start from the saves as the last run left them (one it made itself loads with Continue)")
    parser.add_argument("--saves", type=Path, metavar="DIR",
                        help="start from a player's save files in DIR (a tester's enhanced.png, autoenhanced.png, "
                             "system.png): Continue loads the newest, a mid-battle autosave included")
    parser.add_argument("--boot-timeout", type=float, default=160,
                        help="seconds to wait for the started game's world map (more on a busy PC)")
    parser.add_argument("--stall", type=float, default=STALL,
                        help=f"fail a wait once nothing has changed for this many seconds (0: never; {STALL:g} by default)")
    parser.add_argument("--case-limit", type=float, default=CASE_LIMIT,
                        help=f"fail a case that runs longer than this many seconds (0: never; {CASE_LIMIT:g} by default)")
    parser.add_argument("--no-fast-forward", action="store_true",
                        help="every wait at the game's own speed (by default a wait runs at x5 where the game can)")
    args = parser.parse_args()
    configure(args)
    code = 1
    try:
        code = run_cases(args)
    finally:
        if args.stop:  # whatever happened, and whether or not the game still reads as running
            problem = harness.stop_game()
            print(f"FAIL stop: {problem}" if problem else "stopped: no FFT_enhanced.exe left")
            code = 1 if problem else code
    return code


def configure(args: argparse.Namespace) -> None:
    """--stall and --no-fast-forward, for every case of this run."""
    global STALL, FAST_FORWARD, CASE_LIMIT
    STALL = args.stall
    CASE_LIMIT = args.case_limit
    FAST_FORWARD = not args.no_fast_forward


def case_and_location(text: str, default: int | None) -> tuple[Path, int | None]:
    """A case argument: PATH, or LOC@PATH (a world location of its own for --restart-each; the argument still ends in
    the case's .txt, which tools/laptop.py looks for)."""
    location, at, path = text.partition("@")
    return (Path(path), int(location, 0)) if at else (Path(text), default)


def run_each(args: argparse.Namespace) -> int:
    """--restart-each: every case from a clean save (at its own location if it names one), all of them run."""
    failed = []
    began = time.monotonic()
    booting = 0.0
    for text in args.cases:
        case, location = case_and_location(text, args.location)
        started = time.monotonic()
        booted = started
        try:
            problem = harness.stop_game()
            if problem:
                raise CaseFailure(f"the old game could not be stopped: {problem}")
            start_game(location, args.boot_timeout, args.new_game_plus, args.title, cleared=args.cleared,
                       saves=args.saves)
            booted = time.monotonic()
            run_case(case)
            final_frame(case, "pass")
            verdict = "PASS"
        except (CaseFailure, OSError) as error:
            harness.case_deadline = None  # the fail frame and the rest still talk to the game
            try:
                final_frame(case, "fail")
            except Exception as shot_error:  # the game may be gone: the verdict still counts
                print(f"  no final frame: {shot_error}")
            print(f"FAIL {error}")
            verdict = "FAIL"
            failed.append(case.stem)
        booting += booted - started
        print(f"CASE {verdict} {case.stem} ({timing(started, booted)})")
    print(f"cases: {len(args.cases) - len(failed)} passed, {len(failed)} failed{': ' + ', '.join(failed) if failed else ''}"
          f" in {(time.monotonic() - began) / 60:.1f} min ({booting / 60:.1f} min of it restarting the game)")
    return 1 if failed else 0


def timing(started: float, booted: float) -> str:
    """A case's time: the game's restart, then the case itself."""
    return f"restart {booted - started:.0f} s, case {time.monotonic() - booted:.0f} s"


def run_cases(args: argparse.Namespace) -> int:
    global BOOT_TIMEOUT
    BOOT_TIMEOUT = args.boot_timeout
    if args.restart_each:
        if args.start or args.restart:
            print("FAIL choose --restart-each alone, not with --start or --restart")
            return 1
        return run_each(args)
    args.cases = [Path(text) for text in args.cases]
    try:
        if args.start and args.restart:
            raise CaseFailure("choose --start or --restart, not both")
        if args.restart:
            problem = harness.stop_game()
            if problem:
                raise CaseFailure(f"the old game could not be stopped: {problem}")
        if args.start or args.restart:
            try:
                start_game(args.location, args.boot_timeout, args.new_game_plus, args.title, args.keep_saves,
                           args.cleared, args.no_saves, args.saves)
            except CaseFailure:
                final_frame(args.cases[0], "fail")  # what the boot stands at
                raise
        elif not harness.answering():
            raise CaseFailure("no warm harness game; pass --start")
        for case in args.cases:
            try:
                run_case(case)
            except CaseFailure:
                harness.case_deadline = None
                final_frame(case, "fail")
                raise
            final_frame(case, "pass")
        return 0
    except (CaseFailure, OSError) as error:
        print(f"FAIL {error}")
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
