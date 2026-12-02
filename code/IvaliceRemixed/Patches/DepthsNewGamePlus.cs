namespace IvaliceRemixed.Patches;

/// <summary>
/// The Depths of Murond's New Game+ (ReMixed's 0x0A3, the port's 0x1B4) in the remaster. It is ReMixed's own, offered
/// every time the story's ending brings the party to the Depths (nothing in it is once only, so the story loops as
/// often as it's finished, as on the PS1): its event clears the story's flags and variables, the dispatch groups and
/// the hidden items found, takes the errand byte off the PS1's 20 roster slots, makes Ramza chapter 1's again and
/// hands on to scenario 1, the party and its goods kept. Three things it can't reach in the remaster, which a routine
/// of the mod's does just before the hand-off (tools/build_mod.py DEPTHS_NEW_GAME_PLUS):
/// <para>The remaster's own mark of a New Game+ (the GameFlowManager's byte, <see cref="RemixedScenarios.NewGamePlus"/>).
/// The title's New Game+ sets it as it starts and takes the cleared byte off (0x21DE98); the Depths' never did, so the
/// remaster took the new story for a first game: chapter 1's join (its instruction 0x43 with the scenario below 0x4E,
/// 0x23xxxx) sets the starting consumables' counts over the party's (0x2842CC) and has the starting recruits join
/// again, the saves went unmarked, and the mod's own New Game+ rules (1-A's knights at Agrias's level) didn't
/// apply.</para>
/// <para>The errand byte of the roster slots past the PS1's 20 (the remaster's +0x11E; a big party's 20-49, its guests
/// 50-53): the event steps a PS1 address over 20 slots and clears the groups, so a unit past them that was out on a
/// dispatch mission stayed away with no group to come back from.</para>
/// <para>The hidden items found (the PS1's 0x80059414, 0x40 bytes: a nibble a map, <see cref="MoveFind"/>). The event
/// clears them so each map's rare item can be found again; the address had no place in the remaster, so its found
/// bits (0x11A7680) stayed set.</para>
/// </summary>
internal static unsafe class DepthsNewGamePlus
{
    /// <summary>The routine's number (NATIVE_CALL; no PS1 address is that small, as <see cref="RemixedEvents.MirrorCopy"/>).</summary>
    internal const uint Routine = 0x000000D0;
    /// <summary>The found bits ReMixed's event clears: 0x10 words, maps 0-127.</summary>
    internal const int FoundBytes = 0x40;

    /// <summary>Does the three (a null place is left out). Returns what it did, for the log.</summary>
    internal static string Begin(nint manager, byte* roster, byte* found)
    {
        var done = new List<string>();
        if (manager != 0)
        {
            RemixedScenarios.MarkNewGamePlus(manager);
            done.Add("marked a New Game+ for the remaster");
        }
        else
            done.Add("the remaster's New Game+ mark isn't found, so it isn't set");
        if (roster != null)
        {
            var freed = 0;
            for (var slot = SideChapterRoster.Ps1Slots; slot < UnitTables.RosterSlots; slot++)
            {
                var record = roster + slot * UnitTables.RosterSize;
                if (record[1] == 0xFF || record[OldGuests.RosterErrand] == 0)
                    continue;
                record[OldGuests.RosterErrand] = 0;
                freed++;
            }
            done.Add($"{freed} unit(s) past the PS1's 20 slots back from dispatch");
        }
        if (found != null)
        {
            var maps = 0;
            for (var k = 0; k < FoundBytes; k++)
            {
                maps += (found[k] >> 4 != 0 ? 1 : 0) + ((found[k] & 0xF) != 0 ? 1 : 0);
                found[k] = 0;
            }
            done.Add($"{maps} map(s)' hidden items to find again");
        }
        else
            done.Add("the hidden items found aren't located, so they stay found");
        return "the Depths' New Game+: " + string.Join("; ", done);
    }
}
