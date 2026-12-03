"""Spin the Treasure Wheel offline, ReMixed's and the port's, and compare what they give.

    python -I tools/treasure_wheel.py                       # 1,000 Wheels a mission and stage, the armor
    python -I tools/treasure_wheel.py --kind weapon --runs 300
    python -I tools/treasure_wheel.py --progress 47 53 --built path/to/event872.e

The Wheel (ReMixed's event 0x0C3, the port's event file for it, REMIXED_SCENARIOS) picks every prize in its own
script, so this runs the two scripts as they are: ReMixed's from its disc (TEST.EVT, with BATTLE.BIN's instruction
lengths) and the port's as built (MOD_DIR, the lengths the Event Instruction Upgrade gives it: MESSAGE and 0x51
widened). A small interpreter runs the upgrade's control flow (as code/eiu's EventScript.cs: IF, SWITCH, CALL, GOTO,
PATCH_NEXT, RANDOM, PEEK and POKE), vanilla's variable arithmetic, compares and forward and back jumps (0xD0-0xD5:
0xD0 n on to the next 0xD2 n when var 0 is 0, 0xD1 n always; 0xD3 n back to the last 0xD5 n), with a fake PS1 memory
for the chests' records (battle unit k, 0x801908CC + 0x1C0 k: +0x36 the kind, +0x37 the base list, +0x31 the
upper list) and a player who turns the ring to the rare chest, then to unopened chests at random, and opens each
until the tries are spent (no gold chests).
Everything else (messages, sprites, waits) is passed over. A prize is what the inventory instruction (0x8D) adds,
with the kind of the chest it came from and whether it came from the chest's upper list (flag 0x82: a rare chest's
always, an ordinary one's on the loot set's small chance; the list a gold chest gives from too).

Each mission hands the Wheel its loot set (var 0x15: ReMixed's battle entry, LOOT_SET), found here from ReMixed's
events and their scenario records. The story stage comes in through the missions' unlocks: ReMixed's flags 0x1A4 +
entry for the missions posted by then, the port's story progress (var 0x6E), which its build reads instead
(mission_unlock_reads). Be A Beta borrows another mission's set by the stage and isn't spun here.

Both versions get the same rolls (a seed per Wheel), so where the two scripts pick alike, every Wheel gives the same
prizes in the same order. The tool exits 1 when any Wheel doesn't, and lists the first few.
"""

from __future__ import annotations

import argparse
import random
import sys
from collections import Counter, defaultdict
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

BUTTONS = 0x80045944  # the pad (ReMixed's var 0x25)
UNITS, UNIT_SIZE = 0x801908CC, 0x1C0
WORDS = 0x80165EF4  # ReMixed's words: vars 0xB00-0xB7F and the 0x9A-0x9E list
OPEN, RIGHT = 0x0020, 0x2000  # the Wheel's open (its CASE 0x20, as 0x40) and turn right (CASE 0x2000)
LOOT_SET = bytes([0xAF, 0x15, 0x00, 0x32, 0x00])  # SET_VAR var 0x15, var 0x32 (build_mod.LOOT_SET)
KINDS = {1: "Weapon", 2: "Armor", 3: "Accessory", 4: "Consumable", 5: "Rare Weapon", 6: "Rare Armor",
         7: "Rare Accessory", 8: "Rare Consumable"}
# ReMixed's missions by their first event (build_mod.MISSIONS)
NAMES = {0xA8: "Chocobo Defense", 0xA9: "Chicken Race", 0xAA: "Treasure Hunt", 0xAB: "Teioh", 0xAC: "Lost Heirloom",
         0xAD: "The Ball", 0xAE: "Desert Minefield", 0xAF: "Littering", 0xB0: "Shades of the Past",
         0xB1: "The Shrine Knights", 0xB5: "All-Star Melee", 0xB6: "The Guarded Temple", 0xB7: "Nightmares",
         0xB8: "Brave Story", 0xC2: "An Ill Wind", 0xC4: "Mirror Match", 0xC5: "Of Vagrants"}
STAGES = {20: "chapter 2", 36: "chapter 3", 47: "chapter 4, to Mullonde", 53: "late chapter 4, every mission posted"}


class Stuck(Exception):
    pass


class Wheel:
    """One run of the Wheel's script, from its LABEL 00 (where its start goes) to its END."""

    _cache: dict = {}

    def __init__(self, code: bytes, lengths: bytes, variables: dict[int, int], flags: set[int], rng: random.Random):
        self.code = bytearray(code)
        self.lengths = lengths
        self.key = (bytes(code), bytes(lengths))
        self.vars = dict(variables)
        self.flags = set(flags)
        self.mem: dict[int, int] = {}
        self.rng = rng
        self.calls: list[int] = []
        self.prizes: list[tuple[int, bool, int, int]] = []  # (the chest's kind, from its upper list, item, count)
        self.player = random.Random(rng.random())  # the player's picks, apart from the Wheel's rolls
        self.target: int | None = None
        self.pc = 0

    def kind(self, chest: int) -> int:
        """Chest 0-11's kind as the Wheel keeps it (battle unit +0x36): 1-4, 5-8 rare, 0 opened."""
        return self.mem.get(UNITS + UNIT_SIZE * chest + 0x36, 0)

    def press(self) -> int:
        """A player: the rare chest first, then unopened chests at random; turn right to it, then open it."""
        if self.target is None or self.kind(self.target) == 0:
            closed = [k for k in range(12) if self.kind(k)]
            rare = [k for k in closed if self.kind(k) > 4]
            self.target = (rare or [self.player.choice(closed)])[0] if closed else None
        return OPEN if self.target is None or self.get(0x23) - 0x90 == self.target else RIGHT

    def get(self, v: int) -> int:
        if v >= 0xB00:
            return self.read(WORDS + 4 * (v - 0xB00), 4)
        if v >= 0x80:
            return 1 if v in self.flags else 0
        return self.vars.get(v, 0)

    def set(self, v: int, value: int) -> None:
        value &= 0xFFFFFFFF
        if value & 0x80000000:
            value -= 1 << 32
        if v >= 0xB00:
            self.write(WORDS + 4 * (v - 0xB00), 4, value)
        elif v >= 0x80:
            (self.flags.add if value else self.flags.discard)(v)
        else:
            self.vars[v] = value

    def read(self, address: int, size: int) -> int:
        if address == BUTTONS:
            # Only the input loop's read (a SWITCH on it follows) takes a press; its other reads (is the turn still
            # held?) see nothing pressed.
            return self.press() if self.code[self.next(self.pc)] == 0x05 else 0
        return sum(self.mem.get(address + k, 0) << (8 * k) for k in range(size))

    def write(self, address: int, size: int, value: int) -> None:
        for k in range(size):
            self.mem[address + k] = (value >> (8 * k)) & 0xFF

    def next(self, at: int) -> int:
        return at + 1 + self.lengths[self.code[at]]

    def cached(self, key: tuple, work):
        """Scans depend only on the opcodes, which PATCH_NEXT never changes."""
        key = (self.key, *key)
        if key not in Wheel._cache:
            Wheel._cache[key] = work()
        return Wheel._cache[key]

    def find(self, op: int, param: int) -> int | None:
        """ReMixed's CALL and GOTO: the first `op param` from the start; the offset after it."""
        def work():
            at = 0
            while at < len(self.code):
                if self.code[at] == op and self.code[at + 1] == param:
                    return self.next(at)
                at = self.next(at)
            return None
        return self.cached(("find", op, param), work)

    def scan(self, pc: int, opset: int) -> tuple[int, int]:
        at = pc
        while True:
            n = self.next(at)
            if n >= len(self.code) or self.code[n] == 0xDB:
                return at, -1
            at = n
            for k in range(4):
                if self.code[at] == (opset >> (8 * k)) & 0xFF:
                    return at, self.code[at]

    def skip(self, pc: int, opset: int, value: int) -> int:
        """A false IF or a SWITCH: on to the branch taken (EventScript.Skip)."""
        depth, looking, at = 0, opset, pc
        while True:
            found, op = self.scan(at, looking)
            if op < 0:
                return self.next(at) if found == at else self.next(found)
            at = found
            n = self.next(at)
            if op == 0x01:
                looking, depth = 0xFFFF0401, depth + 1
            elif op == 0x05:
                looking, depth = 0xFFFF0905, depth + 1
            elif op in (0x04, 0x09):
                if depth == 0:
                    return n
                depth -= 1
                looking = opset if depth == 0 else opset & 0xFFFF
            elif op == 0x02:
                if self.get(self.code[at + 1]) != 0:
                    return n
                looking = opset
            elif op == 0x06:
                if (self.code[at + 1] | self.code[at + 2] << 8) != value:
                    looking = opset
                    continue
                return n
            else:
                return n

    def skip_to_close(self, pc: int, opset: int) -> int:
        """ELSE or BREAK reached: past the closing ENDIF or ENDSWITCH (EventScript.SkipToClose)."""
        depth, at = 0, pc
        while True:
            found, op = self.scan(at, opset)
            if op < 0:
                return self.next(at) if found == at else self.next(found)
            at = found
            if op in (0x01, 0x05):
                depth += 2
            if depth == 0:
                return self.next(at)
            depth -= 1

    def forward(self, pc: int, target: int) -> int:
        def work():
            at = self.next(pc)
            while at < len(self.code) and self.code[at] != 0xDB:
                if self.code[at] == 0xD2 and self.code[at + 1] == target:
                    return self.next(at)
                at = self.next(at)
            return at
        return self.cached(("forward", pc, target), work)

    def back(self, pc: int, target: int) -> int:
        def work():
            at, found = 0, None
            while at < pc:
                if self.code[at] == 0xD5 and self.code[at + 1] == target:
                    found = self.next(at)
                at = self.next(at)
            if found is None:
                raise Stuck(f"no 0xD5 {target:02X} before 0x{pc:X}")
            return found
        return self.cached(("back", pc, target), work)

    def run(self, pc: int, limit: int = 1_000_000) -> None:
        c = self.code
        for _ in range(limit):
            if pc >= len(c) or c[pc] == 0xDB:
                return
            op = c[pc]
            self.pc = pc
            p = c[pc + 1:pc + 4 + self.lengths[op]]  # a byte or two past it, read as the PS1 does
            n = self.next(pc)
            pc = n
            if op == 0x00:
                self.set(0, 1 if self.get(0) == 0 else 0)
            elif op == 0x01:
                if self.get(0) == 0:
                    pc = self.skip(self.pc, 0x03020401, 0)
            elif op in (0x02, 0x03):
                pc = self.skip_to_close(self.pc, 0x0401)
            elif op == 0x05:
                pc = self.skip(self.pc, 0x07060509, self.get(p[0]))
            elif op == 0x08:
                pc = self.skip_to_close(self.pc, 0x0905)
            elif op == 0x0A:  # a FUNCTION's body is passed over
                pc = self.cached(("body", self.pc), lambda: self.skip_function(self.pc)) or n
            elif op == 0x0B:
                pc = self.calls.pop() if self.calls else n
            elif op == 0x0C:
                target = self.find(0x0A, p[0])
                if target is None:
                    raise Stuck(f"CALL {p[0]:02X}: no such function")
                self.calls.append(n)
                pc = target
            elif op == 0x0D:
                target = self.find(0x0E, p[0])
                if target is None:
                    raise Stuck(f"GOTO {p[0]:02X}: no such label")
                pc = target
            elif 0xAC <= op <= 0xBE:
                self.arithmetic(op, p)
            elif 0xA0 <= op <= 0xA5:
                a, b = self.get(0), self.get(1)
                self.set(0, int({0xA0: a <= b, 0xA1: a >= b, 0xA2: a == b, 0xA3: a != b, 0xA4: a < b,
                                 0xA5: a > b}[op]))
            elif op == 0xBF:  # RANDOM: var = rand() % n (rand() 0-0x7FFF, as the PS1's and the port's)
                limit_n = p[1] | p[2] << 8
                roll = self.rng.randrange(0x8000)
                self.set(p[0] & 0x7F, roll if limit_n == 0 else roll % limit_n)
            elif op in (0xC1, 0xC4):  # PEEK, POKE
                at = self.get(p[3] & 0x7F)
                if at != -1:
                    address = (at + (p[1] | p[2] << 8)) & 0xFFFFFFFF
                    size = 1 if p[4] == 0 else min(p[4], 4)
                    if op == 0xC1:
                        self.set(p[0], self.read(address, size))
                    else:
                        self.write(address, size, self.get(p[0] & 0x7F))
            elif op == 0xC2:  # UNIT_ADDRESS: chest 0x90 + k is battle unit k
                self.set(p[1] & 0x7F, UNITS + UNIT_SIZE * (p[0] - 0x90) if 0x90 <= p[0] <= 0x9B else 0)
            elif op == 0xE6:  # PATCH_NEXT
                target = self.pc + 3
                while target < len(c) and c[target] == 0xE6:
                    target += 3
                value = self.get(p[1])
                for k in range((p[0] >> 6) + 1):
                    c[target + 1 + (p[0] & 0x3F) + k] = (value >> (8 * k)) & 0xFF
            elif op in (0x9D, 0x9E):  # a number for a message, at index p0
                self.write(WORDS + 4 * p[0], 4, self.get(p[1]) if op == 0x9E else p[1] | p[2] << 8)
            elif op == 0x8D and p[0] & 0xF in (6, 0xA):  # ITEMS: add p2 (or var p2) of item p1
                self.prizes.append((self.get(0x34), bool(self.get(0x82)), p[1],
                                    p[2] if p[0] & 0xF == 6 else self.get(p[2])))
            elif op == 0xD0:
                if self.get(0) == 0:
                    pc = self.forward(self.pc, p[0])
            elif op == 0xD1:
                pc = self.forward(self.pc, p[0])
            elif op == 0xD3:
                pc = self.back(self.pc, p[0])
        else:
            raise Stuck(f"still running after {limit} instructions (at 0x{pc:X})")

    def skip_function(self, pc: int) -> int | None:
        at = pc
        while at < len(self.code):
            if self.code[at] == 0x0B:
                return self.next(at)
            at = self.next(at)
        return None

    def arithmetic(self, op: int, p: bytes) -> None:
        var = p[0] | p[1] << 8
        if op == 0xBE:
            self.set(var, 0)
            return
        value = p[2] | p[3] << 8
        if op & 1:
            value = self.get(value)
        current = self.get(var)
        base = op & ~1
        if base == 0xAC:
            result = value << 16
        elif base == 0xAE:
            result = value
        elif base == 0xB0:
            result = current + value
        elif base == 0xB2:
            result = current - value
        elif base == 0xB4:
            result = current * value
        elif base == 0xB6:
            result = int(current / value) if value else 0
        elif base == 0xB8:
            result = current % value if value else 0
        elif base == 0xBA:
            result = current & value
        else:
            result = current | value
        self.set(var, result)


def start_of(code: bytes, lengths: bytes) -> int:
    """After the Wheel's LABEL 00, where its opening GOTO goes."""
    at = 0
    while at < len(code):
        if code[at] == 0x0E and code[at + 1] == 0x00:
            return at + 2
        at += 1 + lengths[code[at]]
    raise SystemExit("the Wheel's script has no LABEL 00")


def remixed_side(event: int) -> tuple[bytes, bytes, dict[int, int]]:
    """ReMixed's instruction lengths, the Wheel's code, and each event's loot set (by its scenario record's entry)."""
    from codemap import LOAD_ADDRESS
    from psxdisc import Disc
    from remixed import load_config, remixed_bin, vanilla_bin
    from tables import FilePair
    cfg = load_config()
    with Disc(vanilla_bin(cfg)) as v, Disc(remixed_bin(cfg)) as p:
        files = FilePair(v, p)
        battle = files.get("BATTLE.BIN")[1]
        attack = files.get("EVENT/ATTACK.OUT")[1]
        test = p.read(p.find("EVENT/TEST.EVT"))
    base = LOAD_ADDRESS["BATTLE.BIN"]
    lengths = bytes(battle[0x8014D170 - base:0x8014D170 - base + 256])

    def code_of(n: int) -> bytes:
        text_at = int.from_bytes(test[n * 0x2000:n * 0x2000 + 4], "little")
        return test[n * 0x2000 + 4:n * 0x2000 + text_at] if 4 <= text_at <= 0x2000 else b""

    entries = {}
    for k in range(0x1F4):  # the scenario records (build_mod.SCENARIO_TABLE): +0 the event, +7 the battle entry
        at = 0x10938 + 24 * k
        entries.setdefault(int.from_bytes(attack[at:at + 2], "little"), int.from_bytes(attack[at + 7:at + 9], "little"))
    loot = {}
    for n in range(len(test) // 0x2000):
        code, at = code_of(n), 0
        while at < len(code):
            if code[at:at + 5] == LOOT_SET and entries.get(n):
                loot[n] = entries[n]
            at += 1 + lengths[code[at]]
    return lengths, code_of(event), loot


def spin(code: bytes, lengths: bytes, loot: int, variables: dict[int, int], flags: set[int], seed: str
         ) -> list[tuple[int, bool, int, int]]:
    """One Wheel's prizes: (the chest's kind, from its upper list, item, count), in the order opened."""
    wheel = Wheel(code, lengths, {0x15: loot, **variables}, flags, random.Random(seed))
    wheel.run(start_of(code, lengths))
    return wheel.prizes


def prizes(found: list[tuple[int, bool, int, int]]) -> str:
    return ", ".join(f"{KINDS.get(kind, kind)}{' (upper)' * upper} 0x{item:02X} x{count}"
                     for kind, upper, item, count in found)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--runs", type=int, default=1000, help="Wheels per mission and stage (default 1000)")
    parser.add_argument("--progress", type=int, nargs="+", default=list(STAGES),
                        help="story progress values to spin at (default: chapters 2, 3, 4 and late 4)")
    parser.add_argument("--kind", default="armor", choices=["weapon", "armor", "accessory", "consumable"],
                        help="the chests to list (default armor)")
    parser.add_argument("--built", type=Path, help="the port's built Wheel event (default: the mod's)")
    parser.add_argument("--seed", default="1")
    args = parser.parse_args()

    import build_mod
    from names import Names
    from remixed import WORK
    names = Names(WORK / "cache" / "fftpatcher")
    built = args.built or (build_mod.MOD_DIR / "FFTIVC" / "data" / "enhanced" / "script" / "enhanced"
                           / f"event{build_mod.REMIXED_SCENARIOS[build_mod.WHEEL]}.e")
    if not built.exists():
        raise SystemExit(f"{built} isn't built: run build_mod.py, or give --built")
    ps1_lengths, ps1_code, loot_sets = remixed_side(build_mod.WHEEL)
    port_lengths = bytearray(ps1_lengths)  # the upgrade's (EventScript.Lengths): MESSAGE and 0x51 widened
    port_lengths[0x10] += 3
    port_lengths[0x51] += 2
    port_code = built.read_bytes()
    missions = {entry: (event, progress) for entry, (event, progress, _) in build_mod.MISSIONS.items()
                if event in loot_sets}
    kind = next(k for k, n in KINDS.items() if n.lower() == args.kind)  # its rare chests are kind + 4
    rare, plain = KINDS[kind + 4], KINDS[kind]
    failures = []
    for progress in args.progress:
        print(f"\n== {STAGES.get(progress, 'story')} (progress {progress}): {args.runs} Wheels a mission ==")
        posted = {entry for entry, (_, at) in missions.items() if at <= progress}
        totals = {"ReMixed": Counter(), "port": Counter()}  # the kind's prizes from the upper list
        for entry in sorted(posted):
            event = missions[entry][0]
            name = NAMES.get(event, f"event 0x{event:03X}")
            chests = {"ReMixed": Counter(), "port": Counter()}  # rare chests opened, ordinary ones raised
            for run in range(args.runs):
                seed = f"{args.seed}-{progress}-{entry}-{run}"  # the same rolls for both
                found = {"ReMixed": spin(ps1_code, ps1_lengths, loot_sets[event], {},
                                         {0x1A4 + e for e in posted}, seed),
                         "port": spin(port_code, bytes(port_lengths), loot_sets[event],
                                      {build_mod.STORY_PROGRESS: progress}, set(), seed)}
                if found["ReMixed"] != found["port"]:
                    failures.append(f"progress {progress}, {name}, Wheel {run}: ReMixed gives "
                                    f"{prizes(found['ReMixed'])}; the port {prizes(found['port'])}")
                for version, given in found.items():
                    for chest, upper, item, _ in given:
                        if chest in (kind, kind + 4) and upper:
                            totals[version][item] += 1
                            chests[version][chest] += 1
            print(f"  {name} (loot set 0x{loot_sets[event]:03X}): {rare} chests opened, ReMixed "
                  f"{chests['ReMixed'][kind + 4]}, port {chests['port'][kind + 4]}; {plain} chests raised to the "
                  f"upper list, ReMixed {chests['ReMixed'][kind]}, port {chests['port'][kind]}")
        theirs, ours = totals["ReMixed"], totals["port"]
        a, b = sum(theirs.values()), sum(ours.values())
        print(f"  {plain} from the upper list ({rare} and raised {plain} chests), the missions posted by then, "
              f"{args.runs} Wheels each (ReMixed {a} prizes, the port {b}):")
        for item in sorted(set(theirs) | set(ours), key=lambda i: -(theirs[i] + ours[i])):
            print(f"    {names.label('items', item):<24} ReMixed {theirs[item] / max(a, 1):6.1%}"
                  f"   port {ours[item] / max(b, 1):6.1%}")
    if failures:
        print(f"\nThe port's Wheel gave other prizes than ReMixed's in {len(failures)} Wheels, the first:\n  "
              + "\n  ".join(failures[:10]))
        sys.exit(1)
    print("\nEvery Wheel gave the same prizes, chest by chest, in the port as in ReMixed.")


if __name__ == "__main__":
    main()
