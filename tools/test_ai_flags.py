"""The enhanced build's abilities' AI flags against ReMixed's (build_mod.new_ability_ai_flags, check_ai_flags).

    python -I tools/test_ai_flags.py

Synthetic PS1 tables run through the build's own merge (build_table), as the enhanced build does, onto a template of
the remaster's values.
"""

from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parent))

import build_mod as B  # noqa: E402

SPEC = next(s for s in B.SPECS if s.xml == "AbilityData")
SIZE = B.ABILITY_ATTRIBUTES + 0x170 * 14


def flags(*names: str) -> int:
    return sum(1 << B.AI_FLAGS.index(n) for n in names)


def put(scus: bytearray, ability: int, ai: int = 0, jp: int = 0) -> None:
    at = B.ABILITIES + ability * 8
    scus[at : at + 2] = jp.to_bytes(2, "little")
    scus[at + 4 : at + 8] = ai.to_bytes(4, "little")


def template_row(*names: str) -> dict:
    return {"AIBehaviorFlags": ", ".join(names) or "0"}


class AiFlagsTests(unittest.TestCase):
    def setUp(self) -> None:
        self.old, self.new = bytearray(SIZE), bytearray(SIZE)
        self.template: dict[int, dict] = {}

    def build(self) -> B.TableResult:
        result = B.build_table(SPEC, bytes(self.old), bytes(self.new), self.template)
        result.whole_ai_flags = B.new_ability_ai_flags(SPEC, result, bytes(self.old), bytes(self.new), self.template)
        return result

    def check(self, result: B.TableResult, exempt: set[int] | None = None) -> int:
        return B.check_ai_flags(SPEC, result, bytes(self.old), bytes(self.new), self.template, exempt or set())

    def test_a_new_ability_in_an_empty_slot_gets_remixeds_flags_whole(self) -> None:
        # Sanctus Flare (0x16E): the PS1's slot is empty, the remaster's leftover entry there says it only hits allies
        # and isn't the AI's; merged, the AI was told ReMixed's weapon skill hits only allies.
        put(self.new, 0x16E, flags("TargetEnemies", "HP", "PhysicalAttack", "UsableByAI"))
        self.template[0x16E] = template_row("TargetEnemies", "PhysicalAttack", "OnlyHitsAlliesOrSelf")
        result = self.build()
        self.assertEqual(result.entries[0x16E]["AIBehaviorFlags"],
                         frozenset({"TargetEnemies", "HP", "PhysicalAttack", "UsableByAI"}))
        self.assertEqual(result.whole_ai_flags, [0x16E])
        self.assertEqual(self.check(result), 1)

    def test_an_empty_slot_remixed_fills_without_flags_is_not_the_ais(self) -> None:
        # 0x0DC: ReMixed gives it attributes but no AI flags (its AI never uses it); the remaster's entry is the AI's.
        at = B.ABILITY_ATTRIBUTES + 0x0DC * 14
        self.new[at + 8] = 0x1A
        self.template[0x0DC] = template_row("TargetEnemies", "MP", "PhysicalAttack", "UsableByAI")
        result = self.build()
        self.assertEqual(result.entries[0x0DC]["AIBehaviorFlags"], frozenset())
        self.assertEqual(self.check(result), 1)

    def test_the_remasters_own_extras_on_a_vanilla_ability_stay(self) -> None:
        # Magic Ruin: ReMixed adds TargetAllies, HP and UndeadReverse; the remaster's flags match vanilla's here, but
        # where it adds one of its own, the merge keeps it.
        put(self.old, 0x0C4, flags("TargetEnemies", "MP", "AffectedByFaith", "MagicalAttack", "UsableByAI"))
        put(self.new, 0x0C4, flags("TargetAllies", "TargetEnemies", "MP", "HP", "AffectedByFaith", "UndeadReverse",
                                   "MagicalAttack", "UsableByAI"))
        self.template[0x0C4] = template_row("TargetEnemies", "MP", "AffectedByFaith", "MagicalAttack",
                                            "EvadeWithMotion", "UsableByAI")
        result = self.build()
        self.assertEqual(result.entries[0x0C4]["AIBehaviorFlags"],
                         frozenset({"TargetAllies", "TargetEnemies", "MP", "HP", "AffectedByFaith", "UndeadReverse",
                                    "MagicalAttack", "EvadeWithMotion", "UsableByAI"}))
        self.assertEqual(result.whole_ai_flags, [])
        self.assertEqual(self.check(result), 1)

    def test_an_ability_ReMixed_leaves_alone_is_not_checked(self) -> None:
        put(self.old, 0x010, flags("TargetEnemies", "HP", "UsableByAI"))
        put(self.new, 0x010, flags("TargetEnemies", "HP", "UsableByAI"))
        self.template[0x010] = template_row("TargetEnemies", "HP")
        self.assertEqual(self.check(self.build()), 0)

    def test_the_check_stops_on_an_ability_the_ai_cant_use(self) -> None:
        put(self.old, 0x0C5, flags("TargetEnemies", "Stats", "UsableByAI"))
        put(self.new, 0x0C5, flags("TargetAllies", "TargetEnemies", "Stats", "UsableByAI"))
        self.template[0x0C5] = template_row("TargetEnemies", "Stats", "UsableByAI")
        result = self.build()
        result.entries[0x0C5]["AIBehaviorFlags"] = frozenset({"TargetAllies", "TargetEnemies", "Stats"})
        with self.assertRaises(SystemExit) as stop:
            self.check(result)
        self.assertIn("0x0C5 is not usable by the AI", str(stop.exception))

    def test_the_check_stops_on_leftover_flags_and_leaves_the_remasters_own_slots(self) -> None:
        put(self.new, 0x167, flags("TargetEnemies", "HP", "UsableByAI"))
        self.template[0x167] = template_row("PhysicalAttack", "OnlyHitsEnemies", "OnlyHitsAlliesOrSelf")
        result = B.build_table(SPEC, bytes(self.old), bytes(self.new), self.template)  # merged, not fixed
        with self.assertRaises(SystemExit) as stop:
            self.check(result)
        self.assertIn("0x167 has", str(stop.exception))
        self.assertEqual(self.check(result, exempt={0x167}), 0)  # a slot the remaster keeps for its own ability


if __name__ == "__main__":
    unittest.main()
