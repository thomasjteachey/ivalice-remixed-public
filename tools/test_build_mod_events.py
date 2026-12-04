from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parent))

import build_mod  # noqa: E402


class StockEventRepairsTests(unittest.TestCase):
    def stock(self) -> bytearray:
        # A small event with the same sequence as Riovanes event 281: the unit lookup, the six battle-end screens with
        # their waits, DismissUnit, END.
        code = bytearray([0xC3, 0x19, 0])
        for state in range(2, 8):
            code += bytes([0x78, state, 60, 0xE5, 0x38, 0])
        code += bytes([0x7A, 0x19, 0, 0xDB])
        return code

    def test_an_earlier_builds_guard_comes_out(self) -> None:
        # 0.9.32 to 0.9.38 put upgrade instructions around the screens of a script the remaster's own interpreter
        # runs, which ends an event at an opcode below 0x10: the scene stopped at the guard's first byte.
        before, after = build_mod.STRIPPED_SCREEN_GUARDS["event281.e"]
        stock = self.stock()
        code = bytearray(stock)
        code[-4:-4] = after
        code[3:3] = before
        self.assertTrue(build_mod.strip_world_unit_screen_guard(code, "event281.e"))
        self.assertEqual(bytes(stock), bytes(code))
        self.assertFalse(build_mod.strip_world_unit_screen_guard(code, "event281.e"))
        self.assertEqual(bytes(stock), bytes(code))

    def test_half_a_guard_stops_the_build(self) -> None:
        before, _ = build_mod.STRIPPED_SCREEN_GUARDS["event281.e"]
        code = self.stock()
        code[3:3] = before
        with self.assertRaises(ValueError):
            build_mod.strip_world_unit_screen_guard(code, "event281.e")

    def test_unrelated_event_is_untouched(self) -> None:
        before, after = build_mod.STRIPPED_SCREEN_GUARDS["event281.e"]
        code = bytearray(before + after + bytes([0xDB]))
        self.assertFalse(build_mod.strip_world_unit_screen_guard(code, "event280.e"))
        self.assertEqual(before + after + bytes([0xDB]), bytes(code))


class GuestDepartureTests(unittest.TestCase):
    """Lionel's and Riovanes's DismissUnit of a guest moved onto the party's sprite set takes the guest alone
    (DISMISS_GUEST_ONLY), and an earlier build's output of the step is made again from the stock script."""

    def table(self) -> bytes:
        table = bytearray(256)
        for op in (0xC3, 0x78, 0xE5, 0x7A):
            table[op] = 2
        return bytes(table)

    def stock(self) -> bytes:
        return bytes([0xC3, 0x19, 0, 0x78, 2, 60, 0x7A, 0x19, 0, 0xDB])  # event 281: the lookup, a screen, DismissUnit

    def test_a_guests_dismissal_is_found_and_its_moved_bytes_are_the_id(self) -> None:
        uses = build_mod.remaster_sprite_set_uses(self.table(), self.stock(), "event281.e")
        self.assertEqual([(6, 0x7A)], uses)
        self.assertEqual({7, 8}, build_mod.moved_sprite_set_bytes(uses))
        self.assertIn(0x19, build_mod.REMASTER_OLD_GUESTS)

    def test_an_earlier_builds_output_is_made_again(self) -> None:
        stock = self.stock()
        unmarked = bytearray(stock)
        unmarked[7] = 0x29  # 0.9.55's: moved, not marked
        marked = bytearray(unmarked)
        marked[8] = build_mod.DISMISS_GUEST_ONLY
        other = bytearray(unmarked)
        other[5] = 61
        for code, own in ((unmarked, True), (marked, True), (other, False), (bytearray(stock), False)):
            self.assertEqual(own, build_mod.own_sprite_set_moves(self.table(), bytes(code), stock, "event281.e"))
        # A marked DismissUnit no longer counts as naming a moved sprite set (the build's last proof).
        self.assertEqual([], build_mod.remaster_sprite_set_uses(self.table(), bytes(marked), "event281.e"))

    def test_lionel_and_goug_keep_their_guests(self) -> None:
        # Lionel's Agrias (0x34, moved) and Goug's Mustadio (0x22, not moved) stay; Riovanes's Rafa goes, a guest only.
        self.assertEqual(build_mod.DISMISS_GUEST_STAYS, build_mod.GUEST_DEPARTURES[0x34])
        self.assertEqual(build_mod.DISMISS_GUEST_STAYS, build_mod.GUEST_DEPARTURES[0x22])
        self.assertEqual(build_mod.DISMISS_GUEST_ONLY, build_mod.GUEST_DEPARTURES[0x19])
        self.assertNotIn(0x22, build_mod.REMASTER_MOVED_SPRITE_SETS)
        self.assertNotEqual(build_mod.DISMISS_GUEST_STAYS & build_mod.DISMISS_GUEST_ONLY, build_mod.DISMISS_GUEST_STAYS)
        goug = bytes([0x7A, 0x22, 0, 0x78, 2, 60, 0xDB])  # event 165: DismissUnit 0x22, then a screen
        self.assertEqual([0], build_mod.unmoved_guest_departures(self.table(), goug, "event165.e"))
        self.assertEqual({2}, build_mod.own_script_bytes(self.table(), goug, "event165.e"))
        marked = bytearray(goug)
        marked[2] = build_mod.DISMISS_GUEST_STAYS
        self.assertEqual([], build_mod.unmoved_guest_departures(self.table(), bytes(marked), "event165.e"))
        self.assertTrue(build_mod.own_sprite_set_moves(self.table(), bytes(marked), goug, "event165.e"))
        # Agrias's guest is left until her return at Bariaus Valley (event 179 sets 0x1C), not Lionel's 0x16.
        self.assertEqual((0x34, 0x1C), build_mod.REMASTER_OLD_GUESTS[0x34])


class SceneEndTests(unittest.TestCase):
    """Beowulf's camp by Lionel (0x09C): the passes that took its walk freezes and its black screen out."""
    LENGTHS = bytes(256)

    def lengths(self) -> bytes:
        lengths = bytearray(self.LENGTHS)
        for op, size in ((0x43, 1), (0xCD, 3), (0xB0, 4), (0xBE, 2), (0x28, 8), (0x3B, 12), (0x6F, 2), (0x29, 2),
                         (0x79, 4), (0xDB, 0)):
            lengths[op] = size
        return bytes(lengths)

    def test_the_call_before_the_world_map_word_goes(self) -> None:
        queue = bytes([0xBE, 0x55, 0, 0xB0, 0x55, 0, 0xD6, 0x01])
        code = queue + bytes([0x43, 0x06, 0xCD, 0x80, 0, 0, 0xDB])
        out, made = build_mod.queue_calls_dropped(code, self.lengths())
        self.assertEqual((out, made), (queue + bytes([0xCD, 0x80, 0, 0, 0xDB]), 1))

    def test_other_calls_stay(self) -> None:
        code = bytes([0x43, 0x06, 0xCD, 0x81, 0xD6, 0x01, 0x43, 0x01, 0xCD, 0x80, 0, 0, 0xDB])
        self.assertEqual(build_mod.queue_calls_dropped(code, self.lengths()), (code, 0))

    def test_a_move_back_onto_the_tile_goes_before_the_walk(self) -> None:
        walk = bytes([0x28, 0x0F, 0, 5, 9, 0, 0, 7, 1])
        move = bytes([0x3B, 0x0F, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0x50, 0])
        code = walk + move + bytes([0x79, 0x0F, 0, 2, 0, 0x29, 0x0F, 0, 0xDB])
        out, made = build_mod.sprite_moves_off_walks(code, self.lengths())
        self.assertEqual(made, 1)
        self.assertEqual(out[:13], move[:11] + bytes([0x10, 0]))  # at most SPRITE_MOVE_BEFORE_WALK frames
        self.assertEqual(out[13:16], bytes([0x6F, 0x0F, 0]))
        self.assertEqual(out[16:25], walk)

    def test_a_move_to_an_offset_goes_after_the_walks_wait(self) -> None:
        walk = bytes([0x28, 0x0F, 0, 1, 4, 0, 0, 12, 1])
        move = bytes([0x3B, 0x0F, 0, 8, 0, 0, 0, 0x14, 0, 0, 1, 0x28, 0])
        wait = bytes([0x29, 0x0F, 0])
        out, made = build_mod.sprite_moves_off_walks(walk + move + wait + bytes([0xDB]), self.lengths())
        self.assertEqual((out, made), (walk + wait + move + bytes([0x6F, 0x0F, 0, 0xDB]), 1))


class HiddenAddsTests(unittest.TestCase):
    """Units the battle setup draws that an event adds hidden for a later entrance (hidden_adds_erased): Delita at
    Zeltennia (0x09B), the gate's archers (0x09D)."""

    def lengths(self) -> bytes:
        lengths = bytearray(256)
        for op, size in ((0x45, 3), (0x44, 2), (0x46, 2), (0x5F, 6), (0x32, 7), (0x10, 13), (0x48, 0), (0x49, 0),
                         (0x4A, 0), (0x4B, 0), (0x3D, 2), (0x0E, 1), (0xDB, 0)):
            lengths[op] = size
        return bytes(lengths)

    @staticmethod
    def unit(battle_id: int, presence: int) -> bytes:
        unit = bytearray(build_mod.UNIT_SIZE)
        unit[0], unit[build_mod.ENTD_PRESENCE], unit[build_mod.ENTD_BATTLE_ID] = 0x1E, presence, battle_id
        return bytes(unit)

    def test_the_setup_draws_units_present_without_the_hidden_bit(self) -> None:
        units = (self.unit(0x0C, 0x88) + self.unit(0x06, 0x88) + self.unit(0x34, 0x00) + self.unit(0x81, 0xD0)
                 + self.unit(0x07, 0x40) + bytes(build_mod.UNIT_SIZE * 11))
        self.assertEqual(build_mod.drawn_at_setup(units), {0x0C, 0x06, 0x07})

    def test_a_lone_add_is_erased_after_its_wait(self) -> None:
        # 0x09B's opening: Agrias (0x34, off the field) and Delita (0x06, drawn by the setup), each added hidden and
        # waited for, warped and darkened; their Draws come with their entrances.
        add = bytes([0x45, 0x34, 0, 1, 0x48, 0x45, 0x06, 0, 1, 0x48])
        rest = bytes([0x5F, 0x06, 0, 4, 0, 0, 2, 0x32, 0x06, 0, 4, 0xE1, 0xE1, 0xE1, 0, 0x44, 0x34, 0,
                      0x10] + [0] * 13 + [0x44, 0x06, 0, 0xDB])
        out, erased = build_mod.hidden_adds_erased(add + rest, self.lengths(), {0x0C, 0x06})
        self.assertEqual(erased, [0x06])
        self.assertEqual(out, add + bytes([0x46, 0x06, 0]) + rest)

    def test_a_group_is_erased_after_its_end(self) -> None:
        group = bytes([0x49, 0x45, 0x80, 0, 1, 0x45, 0x81, 0, 1, 0x4A])
        rest = bytes([0x5F, 0x80, 0, 8, 8, 0, 1, 0x44, 0x80, 0, 0x44, 0x81, 0, 0xDB])
        out, erased = build_mod.hidden_adds_erased(group + rest, self.lengths(), {0x80, 0x81})
        self.assertEqual(erased, [0x80, 0x81])
        self.assertEqual(out, group + bytes([0x46, 0x80, 0, 0x46, 0x81, 0]) + rest)
        waited = group + bytes([0x4B])
        out, _ = build_mod.hidden_adds_erased(waited + rest, self.lengths(), {0x80, 0x81})
        self.assertEqual(out, waited + bytes([0x46, 0x80, 0, 0x46, 0x81, 0]) + rest)

    def test_units_left_as_they_are(self) -> None:
        # Added in the visible mode; hidden by the setup (not in drawn); never drawn after; erased by the event first.
        for code, drawn in ((bytes([0x45, 0x06, 0, 0, 0x48, 0x44, 0x06, 0, 0xDB]), {0x06}),
                            (bytes([0x45, 0x06, 0, 1, 0x48, 0x44, 0x06, 0, 0xDB]), set()),
                            (bytes([0x45, 0x06, 0, 1, 0x48, 0xDB]), {0x06}),
                            (bytes([0x45, 0x06, 0, 1, 0x48, 0x46, 0x06, 0, 0x44, 0x06, 0, 0xDB]), {0x06})):
            self.assertEqual(build_mod.hidden_adds_erased(code, self.lengths(), drawn), (code, []))

    def test_only_a_units_first_staging_counts(self) -> None:
        # 0x0FB removes a unit, then adds it hidden again for a later entrance: it isn't as the setup made it.
        code = bytes([0x3D, 0x99, 0, 0x45, 0x99, 0, 1, 0x48, 0x44, 0x99, 0, 0xDB])
        self.assertEqual(build_mod.hidden_adds_erased(code, self.lengths(), {0x99}), (code, []))

    def test_a_draw_after_a_label_is_another_phase(self) -> None:
        code = bytes([0x45, 0x06, 0, 1, 0x48, 0x0E, 0x02, 0x44, 0x06, 0, 0xDB])
        self.assertEqual(build_mod.hidden_adds_erased(code, self.lengths(), {0x06}), (code, []))


class ScenarioObjectiveTests(unittest.TestCase):
    """The System Menu's objective row for one of ReMixed's battles (SCENARIO_OBJECTIVES, BATTLE_WINS)."""

    @staticmethod
    def preset(*sets: list[int]) -> bytes:
        offsets, words = [], []
        for condition_set in sets:
            offsets.append(2 * len(words))
            words += condition_set
        data = b"".join(o.to_bytes(2, "little") for o in offsets).ljust(build_mod.REMIXED_PRESET_OFFSETS, b"\0")
        data += b"".join(w.to_bytes(2, "little") for w in words)
        return data.ljust(build_mod.REMIXED_PRESET_BYTES, b"\0")

    @staticmethod
    def lengths() -> bytes:
        lengths = bytearray(256)
        lengths[build_mod.DISPLAY_CONDITIONS] = 2
        return bytes(lengths)

    # Mount Bervenia's second fight (preset 0xF7): its opening, then the double's fall (flag 0x85 clear, unit 0x80's
    # HP 0) running 0x0F7, and a copy's fall (0x83) running 0x117. No plain victory.
    BERVENIA = ([1, 0x1FD, 1, 0x19, 0xF8], [1, 0x85, 0, 6, 0x80, 0, 0x19, 0xF7], [1, 0x86, 0, 6, 0x83, 0, 0x19, 0x117])

    def test_a_fall_with_no_win_given_is_blank(self) -> None:
        self.assertEqual(build_mod.scenario_objective(b"\xdb", self.lengths(), self.preset(*self.BERVENIA)),
                         build_mod.NO_OBJECTIVE)

    def test_the_bervenia_doppelganger(self) -> None:
        win = build_mod.BATTLE_WINS[0x0F8]
        self.assertEqual(build_mod.scenario_objective(b"\xdb", self.lengths(), self.preset(*self.BERVENIA), win),
                         build_mod.DEFEAT_DOPPELGANGER)
        self.assertEqual(build_mod.OBJECTIVE_ROWS[win[0]], "Defeat the doppelganger!")

    def test_plain_victory_and_shown_conditions_come_first(self) -> None:
        plain = self.preset([1, 0x1FD, 1, 0x19, 0xF7], [0x16, 0x19, 0xF7])
        self.assertEqual(build_mod.scenario_objective(b"\xdb", self.lengths(), plain), build_mod.ALL_ENEMIES_OBJECTIVE)
        shown = bytes([build_mod.DISPLAY_CONDITIONS, build_mod.CONDITIONS_OBJECTIVE_BASE + 24, 0x3C, 0xDB])
        self.assertEqual(build_mod.scenario_objective(shown, self.lengths(), plain), 24)
        with self.assertRaises(SystemExit):  # a win given where the battle's own conditions answer: out of date
            build_mod.scenario_objective(b"\xdb", self.lengths(), plain, build_mod.BATTLE_WINS[0x0F8])

    def test_a_win_on_a_unit_the_preset_doesnt_watch_stops_the_build(self) -> None:
        with self.assertRaises(SystemExit):
            build_mod.scenario_objective(b"\xdb", self.lengths(), self.preset(*self.BERVENIA),
                                         (build_mod.DEFEAT_DOPPELGANGER, (0x81,)))

    def test_the_mods_own_rows_follow_the_table(self) -> None:
        # The remaster's BattleObjective ends at key 68 (rows 35-68 blank); the mod's rows are 69 on, unbroken.
        own = sorted(row for row in build_mod.OBJECTIVE_ROWS if row > 68)
        self.assertEqual(own, list(range(69, 69 + len(own))))
        self.assertNotIn(build_mod.NO_OBJECTIVE, build_mod.OBJECTIVE_ROWS)
        self.assertTrue({row for row, _ in build_mod.BATTLE_WINS.values()} <= set(build_mod.OBJECTIVE_ROWS))


class MapMovementTests(unittest.TestCase):
    """The redrawn maps' moving parts in ReMixed's scenes (MAP_MOVEMENT_SCENES): made-up events on made-up maps."""
    LENGTHS = bytes(256)[:0x55] + bytes([2]) + bytes(256)[0x56:]  # only 0x55 has parameters (two bytes)
    THEIRS = next(iter(build_mod.REMIXED_SCENARIOS))
    OURS = build_mod.REMIXED_SCENARIOS[THEIRS]

    def rows(self, code: bytes, where: int, scenes: dict) -> dict[int, int]:
        records = {theirs: bytes([0, 0, 99]) for theirs in build_mod.REMIXED_SCENARIOS}
        records[self.THEIRS] = bytes([0, 0, where])
        remaster_maps = {scene: 200 for scene in build_mod.REMASTER_MAP_MOVEMENTS}
        remaster_maps[0x1B2] = 1
        return dict(build_mod.map_movement_rows(lambda n: code if n == self.THEIRS else bytes([0xDB]), self.LENGTHS,
                                                records, remaster_maps, scenes))

    def test_field_objects_are_read_from_the_code(self) -> None:
        self.assertEqual({1, 4}, build_mod.field_objects(bytes([0x55, 1, 0, 0x57, 0x55, 4, 0, 0xDB]), self.LENGTHS))

    def test_a_scene_takes_its_stand_in_and_the_rest_none(self) -> None:
        rows = self.rows(bytes([0x55, 1, 0, 0xDB]), 1, {self.THEIRS: 0x1B2})
        self.assertEqual(0x1B2, rows[self.OURS])
        self.assertTrue(all(scene == 0 for ours, scene in rows.items() if ours != self.OURS))
        self.assertTrue(set(build_mod.REMIXED_SCENARIOS.values()) <= set(rows))

    def test_a_moving_part_on_a_listed_map_needs_its_scene(self) -> None:
        with self.assertRaises(SystemExit):
            self.rows(bytes([0x55, 1, 0, 0xDB]), 1, {})
        self.assertEqual(0, self.rows(bytes([0x55, 1, 0, 0xDB]), 2, {})[self.OURS])  # no listed scene on map 2
        self.assertEqual(0, self.rows(bytes([0x55, 1, 0, 0xDB]), 1, {self.THEIRS: None})[self.OURS])

    def test_a_stand_in_on_another_map_or_for_other_objects_stops_the_build(self) -> None:
        with self.assertRaises(SystemExit):
            self.rows(bytes([0x55, 1, 0, 0xDB]), 2, {self.THEIRS: 0x1B2})
        with self.assertRaises(SystemExit):
            self.rows(bytes([0x55, 3, 0, 0xDB]), 1, {self.THEIRS: 0x1B2})

    def test_the_remasters_own_instruction_is_a_routine_call_after_its_object(self) -> None:
        call = build_mod.map_animation_call(5, 0)
        self.assertEqual(bytes.fromhex("ae 7e 0b 05 00 ae 7f 0b 00 00 cf c8 00 00 00"), call)
        self.assertIn((bytes([0x55, 6, 0]), call), build_mod.EVENT_CODE_INSERTS[0x9D])
        for event in build_mod.MAP_ANIMATION_CALLS:
            self.assertIn(event, build_mod.MAP_MOVEMENT_SCENES)

    def test_zeakdens_door_is_shut_from_the_start_and_opened_after_its_object(self) -> None:
        shut = build_mod.map_animation_call(0, build_mod.MAP_ANIMATION_AT_END)
        opened = build_mod.map_animation_call(0, 1)
        self.assertEqual(bytes.fromhex("ae 7e 0b 00 00 ae 7f 0b 02 00 cf c8 00 00 00"), shut)
        self.assertIn((bytes([0x0E, 0x00]), shut), build_mod.EVENT_CODE_INSERTS[0x102])
        self.assertIn((bytes([0x55, 0, 0]), opened), build_mod.EVENT_CODE_INSERTS[0x102])
        self.assertIn((bytes([0x55, 0, 0]), opened), build_mod.EVENT_CODE_INSERTS[0x103])
        # Each is found in ReMixed's code by the first instruction of those bytes: the event's own, not the calls'.
        lengths = bytearray(256)
        lengths[0x55], lengths[0xAE], lengths[0xCF], lengths[0x0D] = 2, 4, 4, 1
        code = bytes([0x0D, 0xFF, 0x0E, 0x00, 0x55, 0, 0, 0x57, 0xDB])
        out = build_mod.insert_code(code, bytes(lengths), [(bytes([0x0E, 0x00]), shut), (bytes([0x55, 0, 0]), opened)])
        self.assertEqual(bytes([0x0D, 0xFF, 0x0E, 0x00]) + shut + bytes([0x55, 0, 0]) + opened + bytes([0x57, 0xDB]), out)


class WorldQueueTests(unittest.TestCase):
    # ReMixed's parameter bytes for the opcodes used here: SET 4, ZERO 2, ADD 4, load preset 2, map word 3, 0x43 1.
    LENGTHS = bytes(0x43) + bytes([1]) + bytes(0xAE - 0x44) + bytes([4]) + bytes(0xB0 - 0xAF) + bytes([4]) \
        + bytes(0xBE - 0xB1) + bytes([2]) + bytes(0xCD - 0xBF) + bytes([3, 2]) + bytes(256 - 0xCF)

    @staticmethod
    def set_var(var: int, value: int) -> bytes:
        return bytes([0xAE]) + var.to_bytes(2, "little") + value.to_bytes(2, "little")

    def test_gollund_queues_the_next_battle_and_opens_the_native_sortie_prompt(self) -> None:
        # The remaster's closing scene queues the next battle for saves and names it in the world-map hand-off.
        code = (self.set_var(0x3A, 0x80) + bytes([0xBE, 0x3B, 0]) + self.set_var(0x3C, 0x92)
                + bytes([0xCE, 7, 0, 0xCD, 0, 0, 0, 0xDB]))
        out, target = build_mod.location_scenario_code(code, self.LENGTHS, {7}, 0x1FF, {})
        self.assertEqual(0x1D7, target)
        zero = bytes([0xBE, 0x3A, 0])
        world = bytes.fromhex("cd 80 d7 01")
        self.assertIn(build_mod.AFTER_BATTLE_HOME + zero + build_mod.world_queue(0x1D7) + world, out)
        self.assertNotIn(bytes([0xCD, 0x81]), out)
        # 471 as the remaster's 470 writes it: 200 + 200 + 71.
        self.assertEqual(bytes.fromhex("be 55 00 b0 55 00 c8 00 b0 55 00 c8 00 b0 55 00 47 00"),
                         build_mod.world_queue(0x1D7))

    def test_a_scenes_queue_is_renumbered_and_keeps_its_world_map_word(self) -> None:
        # Beowulf's 0x09C leaves 0x09D in var 0x55 and goes to the world map.
        code = bytes([0xBE, 0x55, 0, 0xB0, 0x55, 0, 0x9D, 0, 0x43, 6, 0xCD, 0x80, 0, 0, 0xDB])
        out, _ = build_mod.location_scenario_code(code, self.LENGTHS, set(), 0x1FF, {0x9D: 0x1D6})
        self.assertEqual(bytes([0xBE, 0x55, 0, 0xB0, 0x55, 0, 0xD6, 0x01, 0x43, 6, 0xCD, 0x80, 0, 0, 0xDB]), out)

    def test_a_scripted_failure_goes_to_the_game_over_screen(self) -> None:
        # The Guarded Temple's self-destruct: an idle preset (ReMixed's own game-over menu) and a 0 word after it go to
        # the remaster's Game Over screen (Retry this battle?), not the world map.
        code = bytes([0xCE, 4, 0, 0xCD, 0, 0, 0, 0xDB])
        out, target = build_mod.location_scenario_code(code, self.LENGTHS, set(), 0x1FF, {}, idle={4})
        self.assertIsNone(target)
        self.assertEqual(bytes([0xCE, 0xFF, 0x01, 0xBE, 0x3A, 0, 0xCD, 0x82, 0, 0, 0xDB]), out)


class BoxBranchesTests(unittest.TestCase):
    def test_a_branch_that_jumps_away_leaves_no_opener_behind(self) -> None:
        # Bryn and Lorne's scene (0x0ED): box 1 is Bryn's; an IF's ELSE (turned away) opens it with Lorne's line and
        # jumps to the end; past the ENDIF her line goes into box 1, which is still hers (bug 21).
        boxes = build_mod.BoxBranches({1: "Bryn"}, dict)
        boxes.step(0x01)
        boxes.step(0x03)
        boxes.state[1] = "Lorne"
        boxes.step(0x0D, 0xF0)
        boxes.step(0x04)
        self.assertEqual({1: "Bryn"}, boxes.state)
        boxes.step(0xDB)
        boxes.step(0x0E, 0xF0)  # the GOTO is the only way in: Lorne's box
        self.assertEqual({1: "Lorne"}, boxes.state)

    def test_branches_that_reach_the_endif_keep_the_last(self) -> None:
        boxes = build_mod.BoxBranches({}, dict)
        boxes.step(0x01)
        boxes.state[2] = "Agrias"
        boxes.step(0x03)
        self.assertEqual({}, boxes.state)
        boxes.state[1] = "Bryn"
        boxes.step(0x04)
        self.assertEqual({1: "Bryn"}, boxes.state)


class PickedMessageTests(unittest.TestCase):
    """message_numbers' choices and fitted_boxes' pages for a message the run picks (0x09D: Aliste's last words)."""

    @staticmethod
    def lengths() -> bytes:
        lengths = bytearray(256)
        for op, size in {0x05: 1, 0x06: 2, 0x0D: 1, 0x0E: 1, 0x10: 14, 0x51: 5, 0xA2: 0, 0xAE: 4, 0xE5: 2,
                         0xE6: 2}.items():
            lengths[op] = size
        return bytes(lengths)

    @staticmethod
    def message(number: int, unit: int = 0xA6) -> bytes:
        return bytes([0x10, 0x10, 0x70]) + number.to_bytes(2, "little") + bytes([unit, 0, 0]) + bytes(7)

    @staticmethod
    def set_var(var: int, value: int) -> bytes:
        return bytes([0xAE, var, 0]) + value.to_bytes(2, "little")

    def last_words(self) -> bytes:
        # 0x09D's SWITCH on var 0x15 (who was taken): Reis (2) and Beowulf (1) get message 33, Reis's (DEFAULT) 19.
        switch = (bytes([0x05, 0x15, 0x06, 2, 0]) + self.set_var(0x75, 33) + bytes([0x08, 0x06, 1, 0])
                  + self.set_var(0x75, 33) + bytes([0x08, 0x07]) + self.set_var(0x75, 19) + bytes([0x08, 0x09]))
        return switch + bytes([0xE6, 0x42, 0x75]) + self.message(19) + build_mod.WAIT_FOR_MESSAGES + bytes([0xDB])

    def test_a_switchs_cases_are_all_choices_and_the_number_stays_the_last(self) -> None:
        code = self.last_words()
        choices: dict = {}
        numbers = build_mod.message_numbers(code, self.lengths(), choices=choices)
        at = code.index(self.message(19))
        self.assertEqual({at: 19}, numbers)
        self.assertEqual({at: (0x75, frozenset({19, 33}))}, choices)

    def test_a_gotos_constant_meets_its_label(self) -> None:
        # 0x09D's start: var 0x15 is 0 or 1 by a GOTO past the 2 that follows, to LABEL 0x15.
        code = (bytes([0xA2, 0x01]) + self.set_var(0x15, 1) + bytes([0x0D, 0x15, 0x04]) + self.set_var(0x15, 2)
                + bytes([0x0E, 0x15, 0xE6, 0x42, 0x15]) + self.message(3) + bytes([0xDB]))
        choices: dict = {}
        build_mod.message_numbers(code, self.lengths(), choices=choices)
        self.assertEqual([(0x15, frozenset({1, 2}))], list(choices.values()))

    def test_the_picked_messages_own_page_follows_it(self) -> None:
        # Message 19's second page is line 35 and 33's is 36: after the first page the event shows the page of the
        # one it picked, not 19's for both (a tester's "Farewell, Beowulf... my lord..." said to Reis).
        code = self.last_words()
        pages = {19: [35], 33: [36]}
        out, _, paged, _ = build_mod.fitted_boxes(code, self.lengths(), {19: 150, 33: 160, 35: 100, 36: 140}, pages)
        page = build_mod.WAIT_FOR_MESSAGES + self.message(35)
        self.assertEqual(2, paged)
        self.assertIn(bytes([0xE6, 0x42, 0x75]) + self.message(19) + bytes([0x05, 0x75, 0x06, 19, 0]) + page
                      + bytes([0x08, 0x06, 33, 0]) + build_mod.WAIT_FOR_MESSAGES + self.message(36)
                      + bytes([0x08, 0x09]), out)
        self.assertEqual(1, out.count(page))


class VariableWriteTests(unittest.TestCase):
    """message_numbers forgets a variable the event code writes with a value it can't know (VARIABLE_WRITES)."""

    @staticmethod
    def lengths() -> bytes:
        lengths = bytearray(256)
        for op, size in {0x0A: 1, 0x0C: 1, 0x10: 14, 0xAE: 4, 0xC1: 5, 0xC7: 3, 0xE6: 2}.items():
            lengths[op] = size
        return bytes(lengths)

    @staticmethod
    def message(number: int) -> bytes:
        return bytes([0xE6, 0x42, 0x71, 0x10, 0x10, 0x11]) + number.to_bytes(2, "little") + bytes(11)

    @staticmethod
    def set_var(var: int, value: int) -> bytes:
        return bytes([0xAE, var, 0]) + value.to_bytes(2, "little")

    def both_ways(self, check: bytes) -> bytes:
        """var 0 set to 0, then check, and an IF on it: message 40's number written in, else 58's."""
        return (self.set_var(0, 0) + check + bytes([0x01]) + self.set_var(0x71, 40) + self.message(50)
                + bytes([0x03]) + self.set_var(0x71, 58) + self.message(50) + bytes([0x04, 0xDB]))

    def numbers(self, code: bytes) -> list[int | None]:
        shown: list = []
        build_mod.message_numbers(code, self.lengths(), shown)
        return [number for _, number in shown]

    def test_an_if_on_has_character_runs_both_ways(self) -> None:
        # 0xEB, Luso at Mandalia: "roster has room?" (C7 c0 12 00) after an earlier var 0 = 0. Its ELSE's 14 lines
        # counted as never run kept their template's number: no speaker's name, and no second page for two.
        self.assertEqual([40, 58], self.numbers(self.both_ways(bytes([0xC7, 0xC0, 0x12, 0x00]))))

    def test_a_peek_into_var_0_is_unknown(self) -> None:
        self.assertEqual([40, 58], self.numbers(self.both_ways(bytes([0xC1, 0x00, 0x48, 0x00, 0x00, 0x01]))))

    def test_a_peek_into_another_variable_leaves_var_0(self) -> None:
        self.assertEqual([58], self.numbers(self.both_ways(bytes([0xC1, 0x05, 0x48, 0x00, 0x00, 0x01]))))

    def test_an_if_after_a_call_tests_what_its_function_left(self) -> None:
        function = bytes([0x0A, 0x07]) + self.set_var(0, 1) + bytes([0x0B])
        self.assertEqual([40], self.numbers(function + self.both_ways(bytes([0x0C, 0x07]))))

    def test_a_call_to_no_function_leaves_var_0_unknown(self) -> None:
        self.assertEqual([40, 58], self.numbers(self.both_ways(bytes([0x0C, 0x07]))))


class PickedLineTests(unittest.TestCase):
    """0x107, Luso's thanks after Araguay Woods: Ramza's answer is message 26, less 2 after a roster check (B2 71 00 02
    00), in the PSP script (PSX: 25, then 23). Neither had a speaker's name."""

    @staticmethod
    def lengths() -> bytes:
        lengths = bytearray(256)
        for op, size in {0x10: 14, 0x51: 5, 0xAE: 4, 0xAF: 4, 0xB2: 4, 0xC7: 3, 0xE6: 2}.items():
            lengths[op] = size
        return bytes(lengths)

    @staticmethod
    def message(number: int, unit: int = 0x02, style: int = 0x11) -> bytes:
        return bytes([0x10, 0x10, style]) + number.to_bytes(2, "little") + bytes([unit]) + bytes(9)

    @staticmethod
    def set_var(var: int, value: int) -> bytes:
        return bytes([0xAE, var, 0]) + value.to_bytes(2, "little")

    def answer(self) -> bytes:
        """ReMixed's: the script's flag picks 26 or 25, a roster check takes 2 off, and the MESSAGE shows var 0x71."""
        return (build_mod.SCRIPT_VERSION[0] + bytes([0x01]) + self.set_var(0x71, 26) + bytes([0x03])
                + self.set_var(0x71, 25) + bytes([0x04, 0xC7, 0xC1, 0x76, 0x00, 0x01, 0xB2, 0x71, 0x00, 0x02, 0x00, 0x04,
                                                  0xE6, 0x42, 0x71]) + self.message(0xFFFF))

    def test_a_subtraction_is_followed(self) -> None:
        shown, choices = [], {}
        build_mod.message_numbers(self.answer().replace(*build_mod.SCRIPT_VERSION), self.lengths(), shown, choices)
        self.assertEqual([24], [number for _, number in shown])
        self.assertEqual([(0x71, frozenset({24, 26}))], list(choices.values()))

    def test_each_choice_has_its_twin(self) -> None:
        self.assertEqual({24: 23, 26: 25}, build_mod.script_twins(self.answer(), self.lengths()))

    def test_bare_lines_take_their_units_speaker(self) -> None:
        # 0x107's Luso (unit 0x90): "Thanks again for the help, Ramza!..." names him, "Huh, it has?" doesn't
        code = self.message(1, 0x90) + self.message(2, 0x90) + self.message(3, 0x90, style=0x63) + self.message(4, 0xFF)
        lines = [("Luso", "Thanks again"), ("", "Huh, it has?"), ("", "A notice"), ("", "Unit 0xFF")]
        out, named = build_mod.unit_speakers(code, self.lengths(), lines, {}, {})
        self.assertEqual(["Luso", "Luso", "", ""], [speaker for speaker, _ in out])
        self.assertEqual(1, named)

    def test_a_unit_of_two_speakers_names_no_one(self) -> None:
        # 0x105: Argath's unit shows Tietra's "Delita!" too
        code = self.message(1, 0x07) + self.message(2, 0x07) + self.message(3, 0x07)
        lines = [("Argath", "My own house"), ("Tietra Heiral", "Delita!"), ("", "At least, until my grandfather")]
        self.assertEqual("", build_mod.unit_speakers(code, self.lengths(), lines, {}, {})[0][2][0])

    def test_a_name_and_its_full_one_are_one_speaker(self) -> None:
        # 0x105: "Alma Beoulve" first, then "Alma"
        code = self.message(1, 0x30) + self.message(2, 0x30) + self.message(3, 0x30)
        lines = [("Alma Beoulve", "Ramza, you've come home!"), ("Alma", "Tietra puts on a brave face"), ("", "Ramza...")]
        self.assertEqual("Alma", build_mod.unit_speakers(code, self.lengths(), lines, {}, {})[0][2][0])

    def test_a_line_in_a_box_takes_its_openers_speaker(self) -> None:
        code = self.message(1, 0x90) + bytes([0x51, 0x01]) + (2).to_bytes(2, "little") + bytes(2)
        lines = [("Luso", "Thanks again"), ("", "Huh, it has?")]
        self.assertEqual("Luso", build_mod.unit_speakers(code, self.lengths(), lines, {}, {})[0][1][0])


class LaidOutPageTests(unittest.TestCase):
    """split_rows pages a laid-out line (LAID_OUT) as the PS1 does: at two blank rows, and every so many rows."""

    def test_the_welcome_pages_as_on_the_ps1(self) -> None:
        # 0x0A2's welcome: "...* No Future: 99", two blank rows, "You don't have to spend...", 8 rows to the PS1's box
        rows = [f"row {k}" for k in range(1, 11)]
        text = "\n".join(rows) + "\n\n\nYou don't have to spend\nall of your CP\n\n\nWhenever\n\nWe hope"
        self.assertEqual(["\n".join(rows[:8]), "row 9\nrow 10", "You don't have to spend\nall of your CP",
                          "Whenever\n\nWe hope"], build_mod.split_rows(text, 8))

    def test_a_page_starts_with_no_blank_row(self) -> None:
        self.assertEqual(["a\nb", "c"], build_mod.split_rows("a\nb\n\nc", 2))

    def test_the_chart_pages_between_rows_and_keeps_its_spaces(self) -> None:
        # 0x0A3's Change Zodiac Sign chart, 14 rows, two pages of 7: its headings' leading space kept
        signs = [f"<icon={450 + k}>  <icon=451>" for k in range(12)]
        chart = " ?     ♥     ×\n" + "\n".join(signs) + "\nCost: {n} CP"
        self.assertEqual([" ?     ♥     ×\n" + "\n".join(signs[:6]), "\n".join(signs[6:]) + "\nCost: {n} CP"],
                         build_mod.split_rows(chart, build_mod.LAID_OUT[0xA3][36]))

    def test_a_colour_split_across_pages_stops_the_build(self) -> None:
        with self.assertRaises(ValueError):
            build_mod.split_rows("<color=61>a\nb</color>", 1)


class RemixedGlyphTests(unittest.TestCase):
    """ReMixed's two-byte glyphs as its font draws them (REMIXED_TEXT_PAIRS), in plain and markup lines."""

    @staticmethod
    def text(*parts: str | bytes) -> bytes:
        return b"".join(build_mod.fft_text.encode(p) if isinstance(p, str) else p for p in parts) + b"\xfe"

    def test_the_review_link_keeps_its_slashes_and_arrows(self) -> None:
        # 0x0A2's second message: "TLW 2.0 ♥" ... "→ https://tlw.ffhacktics.com/review ←" (it showed
        # "https:tlw.ffhacktics.comreview")
        slash = b"\xd9\xc6"
        message = self.text(b"\xd9\xbb", " https:", slash, slash, "tlw.ffhacktics.com", slash, "review ", b"\xd9\xba")
        self.assertEqual("→ https://tlw.ffhacktics.com/review ←", build_mod.remixed_line(message)[1])

    def test_a_cross_isn_t_a_v(self) -> None:
        self.assertEqual("♥ ×", build_mod.remixed_line(self.text(b"\xd9\xca", " ", b"\xd1\x1f"))[1])

    def test_an_unknown_pair_shows_nothing_in_either_kind_of_line(self) -> None:
        message = self.text("A", b"\xd8\x44", "B")  # 0x44 alone is a slash
        self.assertEqual("AB", build_mod.remixed_line(message)[1])
        self.assertEqual("AB", build_mod.remixed_line(message, markup=True)[1])

    def test_the_depths_sale_reads_as_on_the_ps1(self) -> None:
        # 0x0A3's "CP: 200 → 230" (it read "to" there); corner brackets, not in the remaster's fonts, are square
        self.assertEqual("CP: 200 → 230 [3 CP]", build_mod.remixed_line(
            self.text("CP: 200 ", b"\xd9\xbb", " 230 ", b"\xd9\xc2", "3 CP", b"\xd9\xc3"), markup=True)[1])


class KnightSorryTests(unittest.TestCase):
    """0x11B's knight 0x88 (KNIGHT_SORRY): the answer after his "Oh! Terribly sorry" tests who stood in his door again,
    not the script-version flag ReMixed's own check left in var 0."""

    @staticmethod
    def lengths() -> bytes:
        lengths = bytearray(256)
        for op, size in {0x10: 14, 0xAE: 4, 0xAF: 4, 0xB0: 4, 0xC1: 5, 0xE6: 2}.items():
            lengths[op] = size
        return bytes(lengths)

    @staticmethod
    def numbered(number: int) -> bytes:
        """var 0x78 = number, +0x17 in the PSP script (ReMixed's check: var 0 = flag 0xB2), then its PATCH_NEXT."""
        return (bytes([0xAE, 0x78, 0, number, 0]) + build_mod.SCRIPT_VERSION[0]
                + bytes([0x01, 0xB0, 0x78, 0, 0x17, 0, 0x04, 0xE6, 0x42, 0x78]))

    def line(self, number: int) -> bytes:
        return self.numbered(number) + bytes([0x10, 0x10, 0x11, number, 0, 0xFF]) + bytes(8) + bytes([0x01])

    def code(self) -> bytes:
        door = bytes.fromhex("c1 72 ba 01 70 01 af 00 00 72 00")  # var 0x72 = the door unit's base team; var 0 = it
        return (door + bytes([0x01]) + self.line(7) + bytes([0x03]) + self.line(6) + bytes([0x04])
                + self.numbered(8) + build_mod.KNIGHT_SORRY
                + bytes([0x01]) + self.line(9) + bytes([0x03]) + self.line(10) + bytes([0x04, 0xDB]))

    def test_the_answer_follows_the_door_unit(self) -> None:
        code = build_mod.patched_instructions(self.code(), self.lengths(), build_mod.EVENT_CODE_PATCHES[0x11B])
        shown: list = []
        build_mod.message_numbers(code.replace(*build_mod.SCRIPT_VERSION), self.lengths(), shown)
        self.assertEqual([30, 29, 31, 32, 33], [number for _, number in shown])
        self.assertEqual({29: 6, 30: 7, 31: 8, 32: 9, 33: 10}, build_mod.script_twins(code, self.lengths()))

    def test_remixed_code_answers_by_the_script_version(self) -> None:
        # the PSP script's 32 ("T-that is not what I meant, you addlepated fool!!") for either, with no PSX twin
        shown: list = []
        build_mod.message_numbers(self.code().replace(*build_mod.SCRIPT_VERSION), self.lengths(), shown)
        self.assertEqual([30, 29, 31, 32], [number for _, number in shown])
        self.assertNotIn(32, build_mod.script_twins(self.code(), self.lengths()))


class DepthsStateTests(unittest.TestCase):
    """var 0x6C, the Depths of Murond's state, which its New Game+ keeps: the story reads it as 0, as after the title's
    New Game+ (STORY_EXTRAS), and the Depths' own events read it as it is."""

    @staticmethod
    def lengths() -> bytes:
        lengths = bytearray(256)
        for op in range(0xAC, 0xBE):
            lengths[op] = 4
        lengths[0xBE] = 2
        lengths[0x10] = 14
        return bytes(lengths)

    @staticmethod
    def offer() -> bytes:
        """1-A's start as ReMixed has it: SET_VAR var 0, var 0x6C; IF (its own way, the guest slots' check); ELSE (the
        first game's); then SET_VAR var 0, var 0x6C; IF; ELSE; MESSAGE 26, the explanation; ENDIF."""
        read = bytes([0xAF, 0x00, 0x00, 0x6C, 0x00])
        explanation = bytes([0x10, 0x10, 0xE1, 0x1A, 0x00]) + bytes(10)
        return (read + bytes([0x01]) + bytes([0xAE, 0x17, 0x00, 0x12, 0x12]) + bytes([0x03, 0x04])
                + read + bytes([0x01, 0x03]) + explanation + bytes([0x04, 0xDB]))

    def test_the_story_reads_it_as_after_the_titles_new_game_plus(self) -> None:
        code = self.offer()
        self.assertEqual([0, 13], build_mod.depths_state_reads(code, self.lengths()))
        for event in (0xEC, 0x111, 0x0EE, 0x11A, 0x006, 0x106):
            shipped = build_mod.patched_instructions(code, self.lengths(), build_mod.story_reads(event))
            self.assertEqual([], build_mod.depths_state_reads(shipped, self.lengths()))
            self.assertEqual(2, shipped.count(build_mod.STORY_EXTRAS[1]))
            self.assertEqual(len(code), len(shipped))  # nothing moves: the labels and jumps stay where they were

    def test_the_depths_and_its_welcome_read_its_bits(self) -> None:
        # The Depths packs its flags and CP into var 0x6C (SET_VAR var 0x6C, var 0x7D; OR_VAR var 0x6C, var 0x7E) and
        # reads them back (SET_VAR var 0x7E, var 0x6C); its welcome tests the 0x40000 of a clear counted.
        depths = bytes([0xAF, 0x6C, 0x00, 0x7D, 0x00, 0xBD, 0x6C, 0x00, 0x7E, 0x00, 0xAF, 0x7E, 0x00, 0x6C, 0x00])
        welcome = bytes([0xAF, 0x00, 0x00, 0x6C, 0x00, 0xAD, 0x01, 0x00, 0x04, 0x00, 0xBB, 0x00, 0x00, 0x01, 0x00])
        for event, code in ((0xA3, depths), (0xA2, welcome)):
            self.assertEqual(code, build_mod.patched_instructions(code, self.lengths(), build_mod.story_reads(event)))
        self.assertEqual([10], build_mod.depths_state_reads(depths, self.lengths()))
        self.assertEqual([0], build_mod.depths_state_reads(welcome, self.lengths()))

    def test_every_event_still_reads_the_script_version(self) -> None:
        for event in (0x111, 0xA2, 0xA3):
            self.assertEqual(build_mod.SCRIPT_VERSION, build_mod.story_reads(event)[0])


class ScenePortraitTests(unittest.TestCase):
    def test_rescue_uses_the_speaker_portrait_and_patches_the_message_number(self) -> None:
        # Agrias's "You were cast down" message in 0x112. The port resolves her face from the unit at runtime.
        lengths = bytearray(256)
        lengths[0x10], lengths[0xE6] = 14, 2
        source = bytes.fromhex("e6 42 71 10 10 11 02 00 22 00 00 00 00 00 00 00 00 03")
        out, _, _ = build_mod.remaster_message_layout(source, bytes(lengths), build_mod.LINE_ID_BASE)
        self.assertEqual(bytes.fromhex("e6 42 71 10"), out[:4])
        self.assertEqual(0x22, out[3 + 7])
        self.assertEqual(0, out[3 + 9])
        self.assertEqual((1, 1, 0), build_mod.audit_event_messages(out, bytes(lengths), None, [], {}))


class EventGraphicRoutingTests(unittest.TestCase):
    """route_event_graphics: ReMixed's redrawn event graphics loaded from their private slots."""

    @staticmethod
    def lengths() -> bytes:
        lengths = bytearray(256)
        lengths[0x58], lengths[0xE6], lengths[0xAE], lengths[0xB0] = 3, 2, 4, 4
        return bytes(lengths)

    def test_a_graphic_patched_in_from_a_variable_is_routed(self) -> None:
        # 0x0A0's way (Reis's poses after Bremondt's castle): one SWITCH sets var 0 and var 1, then PATCH_NEXT byte 1
        # from var 0 and LoadEVTCHR(0, ...), then the same from var 1 and LoadEVTCHR(1, 0x19). Var 1's SET is routed
        # though another load comes between; var 0 is no redraw; an ADD isn't followed; and a SET of var 1 before its
        # earlier patch belongs to that load, not this one (it isn't a redraw there either: 0x87).
        redraw = 0x19
        alias = build_mod.EVENT_GRAPHIC_ALIASES[redraw]
        first = bytes([0xAE, 1, 0, 0x87, 0, 0xE6, 1, 1, 0x58, 1, 0x87, 0])
        code = first + bytes([0xAE, 0, 0, 0x88, 0, 0xAE, 1, 0, redraw, 0, 0xB0, 1, 0, 0, 0, 0xE6, 1, 0, 0x58, 0, 0x88, 0,
                              0xE6, 1, 1, 0x58, 1, redraw, 0, 0xDB])
        out, made = build_mod.route_event_graphics(code, self.lengths())
        self.assertEqual(2, made)  # the SET of var 1 and the LoadEVTCHR's own byte, nothing else
        self.assertEqual(first + bytes([0xAE, 0, 0, 0x88, 0, 0xAE, 1, 0, alias, 0, 0xB0, 1, 0, 0, 0, 0xE6, 1, 0, 0x58, 0,
                                        0x88, 0, 0xE6, 1, 1, 0x58, 1, alias, 0, 0xDB]), out)

    def test_a_variable_set_to_a_redraws_slot_stops_the_build(self) -> None:
        alias = build_mod.EVENT_GRAPHIC_ALIASES[0x19]
        code = bytes([0xAE, 1, 0, alias, 0, 0xE6, 1, 1, 0x58, 1, 0, 0, 0xDB])
        with self.assertRaises(SystemExit):
            build_mod.route_event_graphics(code, self.lengths())


class DepthsBoxesTests(unittest.TestCase):
    """The Depths of Murond's boxes (build_mod.depths_boxes): ReMixed's place-6 boxes, which the remaster drew in its
    frameless layer, in the top speech window, and that window closed after each wait."""

    @staticmethod
    def lengths() -> bytes:
        lengths = bytearray(256)
        lengths[0x10], lengths[0xE5], lengths[0x51] = 14, 2, 5
        return bytes(lengths)

    @staticmethod
    def message(style: int, number: int) -> bytes:
        return bytes([0x10, 0x10, style]) + number.to_bytes(2, "little") + bytes([1, 0, 9]) + bytes(7)

    def event(self, *parts: bytes) -> bytes:
        notices = b"".join(self.message(0x63, n) + build_mod.WAIT_FOR_MESSAGES
                           for n in sorted(build_mod.DEPTHS_NOTICES - {7}))
        info = b"".join(self.message(0x61, n) for n in sorted(build_mod.DEPTHS_INFO - {20}))
        return (self.message(0x03, 7) + build_mod.WAIT_FOR_MESSAGES + notices + info + b"".join(parts)
                + bytes([0xDB]))

    def test_the_sale_shows_its_summary_beside_its_question_until_answered(self) -> None:
        sale = self.message(0x61, 20) + self.message(0x62, 21) + build_mod.WAIT_FOR_MESSAGES
        out, notices, info, closes = build_mod.depths_boxes(self.event(sale), self.lengths())
        self.assertEqual((len(build_mod.DEPTHS_NOTICES), len(build_mod.DEPTHS_INFO), notices + 1),
                         (notices, info, closes))
        self.assertIn(self.message(build_mod.DEPTHS_INFO_STYLE, 20) + self.message(0x62, 21)
                      + build_mod.WAIT_FOR_MESSAGES + build_mod.DEPTHS_CLOSE, out)
        # The notices move to box 1, their place kept (the first-clear bonus's narration 0, the others' 6).
        self.assertIn(self.message(0x01, 7) + build_mod.WAIT_FOR_MESSAGES + build_mod.DEPTHS_CLOSE, out)
        self.assertIn(self.message(0x61, 40) + build_mod.WAIT_FOR_MESSAGES + build_mod.DEPTHS_CLOSE, out)

    def test_a_close_already_there_is_not_doubled(self) -> None:
        sale = (self.message(0x61, 20) + self.message(0x62, 21) + build_mod.WAIT_FOR_MESSAGES
                + build_mod.DEPTHS_CLOSE)
        out, _, _, closes = build_mod.depths_boxes(self.event(sale), self.lengths())
        self.assertEqual(1, out.count(build_mod.WAIT_FOR_MESSAGES + build_mod.DEPTHS_CLOSE + bytes([0xDB])))
        self.assertEqual(len(build_mod.DEPTHS_NOTICES), closes)

    def test_a_missing_box_stops_the_build(self) -> None:
        code = self.event().replace(self.message(0x61, 18), b"")
        with self.assertRaises(SystemExit):
            build_mod.depths_boxes(code, self.lengths())

    def test_the_depths_menus_keep_their_info_box_open(self) -> None:
        # An info box in box 1, then a menu in box 2: no close of box 1 between them for the Depths.
        code = self.message(0x61, 20) + self.message(0x62, 21) + build_mod.WAIT_FOR_MESSAGES + bytes([0xDB])
        sizes = {20: 60, 21: 40}
        switched_out, _, _, switched = build_mod.fitted_boxes(code, self.lengths(), sizes, {}, close_at_end=False)
        kept_out, _, _, kept = build_mod.fitted_boxes(code, self.lengths(), sizes, {}, close_at_end=False,
                                                      switch_speakers=False)
        self.assertEqual((1, 0), (switched, kept))
        self.assertEqual(code, kept_out)
        self.assertNotEqual(code, switched_out)


class CutLineTests(unittest.TestCase):
    """whole_lines_before_cuts: a MESSAGE into the box of a line the event closes, still typing there, waits for the
    line typed in full first (LINE_DONE_WAIT)."""

    def lengths(self) -> bytes:
        table = bytearray(256)
        for op, n in {0x10: 14, 0xF1: 2, 0x7E: 4, 0x11: 5, 0xE6: 2, 0xE5: 2, 0x01: 0, 0x04: 0, 0x0D: 1, 0xBE: 2}.items():
            table[op] = n
        return bytes(table)

    @staticmethod
    def message(number: int, box: int = 1) -> bytes:
        return bytes([0x10, 0x10, 0x10 | box, number, 0, 0x80]) + bytes(8) + bytes([3])

    def test_the_line_types_in_full_before_the_next_in_its_box(self) -> None:
        # Grogh Heights' knight (0x113): ZERO, his line 40, a wait for 48 characters, Bryn's gesture, her line 41.
        gesture = bytes([0x11, 0x91, 0, 0x22, 0, 0])
        code = (bytes([0xBE, 0x57, 0]) + self.message(40) + bytes([0x7E, 0x57, 0, 0x30, 0]) + gesture
                + self.message(41) + bytes([0xDB]))
        out, cuts = build_mod.whole_lines_before_cuts(code, self.lengths(), {40})
        self.assertEqual([(40, 41)], cuts)
        at = out.index(self.message(41))
        self.assertEqual(build_mod.LINE_DONE_WAIT, out[at - len(build_mod.LINE_DONE_WAIT):at])
        self.assertEqual(code, out.replace(build_mod.LINE_DONE_WAIT, b""))

    def test_the_wait_goes_before_the_patch_nexts_aimed_at_the_message(self) -> None:
        patch = bytes([0xE6, 0x02, 0x71])
        code = self.message(4) + bytes([0xF1, 0x1E, 0]) + patch + patch + self.message(5) + bytes([0xDB])
        out, cuts = build_mod.whole_lines_before_cuts(code, self.lengths(), {4})
        self.assertEqual(1, len(cuts))
        self.assertIn(build_mod.LINE_DONE_WAIT + patch + patch + self.message(5), out)

    def test_other_boxes_lines_waited_for_and_jumps_are_left_alone(self) -> None:
        lengths = self.lengths()
        for between, closed in ((b"", {7}),                           # another box: no cut
                                (bytes([0xE5, 0x01, 0]), {1}),        # a wait for the boxes: the line ended there
                                (bytes([0x0D, 0x05]), {1}),           # a jump: what follows may not run after it
                                (b"", set())):                        # a line closed by a press
            second = self.message(8, box=2) if closed == {7} else self.message(2)
            first = self.message(7) if closed == {7} else self.message(1)
            code = first + between + second + bytes([0xDB])
            out, cuts = build_mod.whole_lines_before_cuts(code, lengths, closed)
            self.assertEqual([], cuts)
            self.assertEqual(code, out)


if __name__ == "__main__":
    unittest.main()
