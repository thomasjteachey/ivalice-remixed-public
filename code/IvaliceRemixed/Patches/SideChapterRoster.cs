namespace IvaliceRemixed.Patches;

/// <summary>
/// Side chapter 1-A's roster on a remaster's roster, which is bigger than the PS1's (54 slots to its 20), and with a
/// party that may have 1-A's characters already (New Game+). Two routines of the mod's own, which the build has 1-A's
/// start (0x0EC and its PSP copy 0x111) and end (0x11A) call (tools/build_mod.py SIDE_CHAPTER_A_ROSTER).
/// <para>ReMixed's start sets Ramza aside (slot 0 into 19) and marks every other unit away (+0xD0 |= 0x08) by stepping
/// a PS1 address over the PS1's 20 slots; its end takes the mark off them the same way (+0xD0 &amp;= 1). The remaster's
/// slots past the PS1's 20 (a big party's 20-49 and its guests, 50-53, where the PS1 keeps its guests in 16-19) have no
/// such address, so a New Game+ party's later recruits stayed in 1-A's battles (a tester on 0.9.45: "Some monsters and
/// unique units were immune to the Errand lockout"). <see cref="Aside"/> marks those too, and <see cref="Back"/> takes
/// the mark off them again.</para>
/// <para>ReMixed's start has 1-A's Agrias join only when the roster has no Agrias, as it has the knights Alicia and
/// Lavian join only when it has none of them (those it has are 1-A's, their mark taken off by name: ReMixed's own way,
/// which a New Game+ party's Lv 8 Alicia and Lavian from the last game go through). An Agrias it has stays where she
/// is, though, under the mark it has just given her (it looks her up again as sprite set 0x22, its young Agrias's, to
/// take it off; the build has it look her up as 0x1E, the remaster's), and Ramza's slot 0, the one the remaster's
/// formation won't commence without and calls "Ramza", went to the first who joined: Whitney (the same tester:
/// "Whitney is my main character?", her battles' lines from an Agrias who wasn't there). ReMixed does that in its own
/// way of the chapter (taken with var 0x6C set, which the port's events never take: build_mod.py STORY_EXTRAS), where
/// its roster swap puts the roster's Agrias in Ramza's slot; <see cref="Aside"/> does it in the chapter itself: the
/// roster's Agrias goes into slot 0, empty since Ramza went aside. She stays the Holy Knight she is (ReMixed makes her
/// its young Agrias, job 0x22, which is the remaster's Mustadio's: the build leaves that out), as 1-A's own Agrias is
/// one in the port.</para>
/// </summary>
internal static unsafe class SideChapterRoster
{
    /// <summary>The routines' numbers (NATIVE_CALL; no PS1 address is that small, as <see cref="RemixedEvents.MirrorCopy"/>).</summary>
    internal const uint AsideRoutine = 0x000000C9, BackRoutine = 0x000000CA, RoomRoutine = 0x000000CB,
                        KnightsRoutine = 0x000000CC;
    /// <summary>The PS1's last two roster slots (its guests' 18 and 19), which 1-A's start wants empty: Ramza goes aside
    /// into 19 (and its end put Agrias in 18, where the port has the guest slot instead).</summary>
    internal const int AsideSlot = 19, AgriasSlot = 18;
    /// <summary>ReMixed's "away" mark for 1-A (PS1 +0xD0, the remaster's errand byte +0x11E).</summary>
    internal const byte Away = 0x08;
    /// <summary>The PS1's roster slots, the ones ReMixed's own steps reach.</summary>
    internal const int Ps1Slots = 20;

    /// <summary>After 1-A's start has marked the PS1's 20 slots away: every other unit marked too, and
    /// an Agrias the roster has moved into Ramza's slot 0, which his setting aside left empty, and not away. Returns how
    /// many were marked and the slot Agrias came from (−1: none moved).</summary>
    internal static (int Marked, int Agrias) Aside(byte* roster)
    {
        if (roster == null)
            return (0, -1);
        var marked = 0;
        for (var slot = Ps1Slots; slot < UnitTables.RosterSlots; slot++)
        {
            var record = roster + slot * UnitTables.RosterSize;
            if (record[1] == 0xFF || (record[OldGuests.RosterErrand] & Away) != 0)
                continue;
            record[OldGuests.RosterErrand] |= Away;
            marked++;
        }
        var first = roster;
        if (first[1] != 0xFF)
            return (marked, -1); // Ramza wasn't set aside (or someone is there already)
        for (var slot = 1; slot < UnitTables.RosterSlots; slot++)
        {
            var record = roster + slot * UnitTables.RosterSize;
            if (record[1] == 0xFF || !IsAgrias(record))
                continue;
            for (var k = 0; k < UnitTables.RosterSize; k++)
                if (k != 1)
                    (first[k], record[k]) = (record[k], first[k]);
            first[1] = 0;
            record[1] = 0xFF;
            first[OldGuests.RosterErrand] &= unchecked((byte)~Away); // 1-A's: not away (the start's own write does it too)
            return (marked, slot);
        }
        return (marked, -1);
    }

    /// <summary>Whether a roster record is Agrias: her sprite set (the party's 0x1E or the guest's 0x34) with her name.</summary>
    internal static bool IsAgrias(byte* record) =>
        record[0] is OldGuests.Agrias or OldGuests.OldAgrias
        && RosterGuard.Character(*(int*)(record + OldGuests.RosterName)) == OldGuests.Agrias;

    /// <summary>After 1-A's end has taken the mark off the PS1's 20 slots: the mark off every other unit too (the
    /// others' bits, a real errand's among them, left as they are). Returns how many.</summary>
    internal static int Back(byte* roster)
    {
        if (roster == null)
            return 0;
        var back = 0;
        for (var slot = Ps1Slots; slot < UnitTables.RosterSlots; slot++)
        {
            var record = roster + slot * UnitTables.RosterSize;
            if (record[1] == 0xFF || (record[OldGuests.RosterErrand] & Away) == 0)
                continue;
            record[OldGuests.RosterErrand] &= unchecked((byte)~Away);
            back++;
        }
        return back;
    }

    /// <summary>Before 1-A's start looks at the roster (not in a replay): units in slots 18 and 19 moved to the first
    /// empty party slots after the PS1's 20. ReMixed's start declines the chapter outright, with no question, when its
    /// guest slots 18 or 19 aren't empty (it needs 19 for Ramza); the remaster's 18 and 19 are party slots, so a party of
    /// 20 or more (New Game+) never had the offer. Returns the slots moved from and to.</summary>
    internal static List<(int From, int To)> MakeRoom(byte* roster)
    {
        var moved = new List<(int, int)>();
        if (roster == null)
            return moved;
        foreach (var slot in (int[])[AgriasSlot, AsideSlot])
        {
            var record = roster + slot * UnitTables.RosterSize;
            if (record[1] == 0xFF)
                continue;
            for (var to = Ps1Slots; to < OldGuests.FirstGuestSlot; to++)
            {
                var free = roster + to * UnitTables.RosterSize;
                if (free[1] != 0xFF)
                    continue;
                new Span<byte>(record, UnitTables.RosterSize).CopyTo(new Span<byte>(free, UnitTables.RosterSize));
                free[1] = (byte)to;
                record[1] = 0xFF;
                moved.Add((slot, to));
                break;
            }
        }
        return moved;
    }

    /// <summary>A roster record's raw stats (5 × 3 bytes: HP, MP, Speed, PA, MA; the PS1's +0x19), EXP, secondary
    /// skillset and support (docs/REMASTER.md "A roster unit's fields").</summary>
    internal const int RosterRaw = 0x20, RosterExp = 0x1C, RosterSecondary = 7, RosterSupport = 0x0A;

    /// <summary>
    /// New Game+ only (a tester's idea, which the user took, 2026-11-29: "Maybe in New Game + their levels scale with
    /// Agrias?"): after 1-A's start has made its party join, the knights Alicia and Lavian who are 1-A's (not away) are
    /// raised to the level of the roster's Agrias, who leads the chapter at her own level (<see cref="Aside"/>), each
    /// level grown as the game's level-up grows it (0x278C1C: every raw stat + raw / (the job's growth + the level
    /// before), a growth of 0 taken as 1; the two-job growth of 0x1E5 too, as <see cref="Growth"/> has it), EXP to 0.
    /// A knight already at Agrias's level or higher keeps hers: nobody's level goes down (the tester's worry: "people
    /// who actually USE Lavian and Alicia"). Returns each knight raised: slot, from, to.
    /// </summary>
    internal static List<(int Slot, int From, int To)> RaiseKnights(byte* roster, byte* jobGrowths)
    {
        var raised = new List<(int, int, int)>();
        if (roster == null || jobGrowths == null)
            return raised;
        var agrias = AgriasLevel(roster);
        if (agrias <= 0)
            return raised;
        for (var slot = 0; slot < UnitTables.RosterSlots; slot++)
        {
            var record = roster + slot * UnitTables.RosterSize;
            if (record[1] == 0xFF || (record[OldGuests.RosterErrand] & Away) != 0
                || *(int*)(record + OldGuests.RosterName) is not (OldGuests.Alicia or OldGuests.Lavian))
                continue;
            int from = record[OldGuests.RosterLevel];
            if (from >= agrias || from == 0)
                continue;
            var growths = Growths(record, jobGrowths);
            for (var level = from; level < agrias; level++)
                for (var k = 0; k < 5; k++)
                {
                    var raw = record + RosterRaw + 3 * k;
                    var value = (uint)(raw[0] | raw[1] << 8 | raw[2] << 16);
                    value = Math.Min(value + value / (uint)(Math.Max(growths[k], (byte)1) + level), 0xFFFFFFu);
                    (raw[0], raw[1], raw[2]) = ((byte)value, (byte)(value >> 8), (byte)(value >> 16));
                }
            record[OldGuests.RosterLevel] = (byte)agrias;
            record[RosterExp] = 0;
            raised.Add((slot, from, agrias));
        }
        return raised;
    }

    /// <summary>The level of the roster's Agrias who leads 1-A: Ramza's slot 0 once <see cref="Aside"/> has moved her
    /// there, else the first not away (1-A's own, joined). 0 for none.</summary>
    internal static int AgriasLevel(byte* roster)
    {
        if (roster[1] != 0xFF && IsAgrias(roster))
            return roster[OldGuests.RosterLevel];
        for (var slot = 1; slot < UnitTables.RosterSlots; slot++)
        {
            var record = roster + slot * UnitTables.RosterSize;
            if (record[1] != 0xFF && IsAgrias(record) && (record[OldGuests.RosterErrand] & Away) == 0)
                return record[OldGuests.RosterLevel];
        }
        return 0;
    }

    /// <summary>The five growth constants a roster record levels up by: its job's (+2), each the lower of its job's and
    /// its secondary's job's when it grows by two jobs (<see cref="Growth.Combine"/>).</summary>
    private static byte[] Growths(byte* record, byte* jobGrowths)
    {
        var own = jobGrowths + record[OldGuests.RosterJob] * Growth.JobRecord;
        var twoJobs = Options.Current.JobStats == Options.JobStatRule.JobAndSecondary
                      || *(ushort*)(record + RosterSupport) == Growth.TwoJobs;
        var second = Growth.SecondJob(record[0], record[RosterSecondary], twoJobs);
        var other = second >= 0 ? jobGrowths + second * Growth.JobRecord : own;
        var growths = new byte[5];
        for (var k = 0; k < 5; k++)
            growths[k] = Math.Min(own[2 * k], other[2 * k]);
        return growths;
    }

    /// <summary>Gives the routines to the Event Instruction Upgrade. They run whenever the chapter's start and end call
    /// them: the events read var 0x6C (the Depths of Murond's state, kept by its New Game+) as 0, as after the title's
    /// New Game+ (build_mod.py STORY_EXTRAS), so ReMixed's own way of the chapter with it set, which left the roster
    /// alone, never runs. Until 2026-12-04 they did nothing with it set, and a New Game+ from the Depths with a roster
    /// of 19 or more had the chapter declined at once (the PS1's slots 18 and 19 not made empty).</summary>
    internal static void AddRoutines(Action<uint, Action> add, byte* roster, Action<string> note, Func<bool> newGamePlus,
                                     byte* jobGrowths)
    {
        add(KnightsRoutine, () =>
        {
            if (!newGamePlus())
                return;
            var raised = RaiseKnights(roster, jobGrowths);
            note(raised.Count == 0
                ? "1-A's start (New Game+): Alicia and Lavian already at Agrias's level or higher"
                : "1-A's start (New Game+): " + string.Join(", ", raised.Select(r => $"slot {r.Slot} from level {r.From} to {r.To}"))
                  + ", Agrias's level");
        });
        add(AsideRoutine, () =>
        {
            var (marked, agrias) = Aside(roster);
            note($"1-A's start: {marked} unit(s) past the PS1's 20 slots marked away"
                 + (agrias >= 0 ? $"; the roster's Agrias moved from slot {agrias} into Ramza's slot 0" : ""));
        });
        add(RoomRoutine, () =>
        {
            foreach (var (from, to) in MakeRoom(roster))
                note($"1-A's start: roster slot {from} moved to slot {to}, as the chapter wants the PS1's 18 and 19 empty");
        });
        add(BackRoutine, () =>
        {
            note($"1-A's end: {Back(roster)} unit(s) past the PS1's 20 slots back from away");
        });
    }
}
