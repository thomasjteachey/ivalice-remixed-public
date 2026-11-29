namespace IvaliceRemixed.Patches;

/// <summary>
/// Alma joins at the end of the final battle, as in ReMixed. ReMixed's final battle (its event 0x07B, map 55, battle
/// entry 0x17F) has Alma on the field as a unit who can join: its sprite set and job 0x30 (its Cleric), taken from the
/// roster and written back (flags 0x49), battle id 0x14. Its opening (TEST.EVT 0x0F6010-0x0F6097) asks whether the
/// roster has her (RosterHasUnit 0xC0 0x30: by sprite set) and, when it hasn't, tells her unit to join instead of being
/// written back (+6: 0x01 off, 0x10 on) and gives her its learned abilities and JP (<see cref="Writes"/>). The battle's
/// closing then shows her join screen (DisplayConditions 7).
/// <para>The port plays the remaster's own final battle (scenarios 0x143-0x145, events 323-325, entry 0x1B9), with
/// ReMixed's Alma in place of the remaster's guest Alma (tools/build_mod.py REMIXED_UNITS_IN_REMASTER_BATTLES), and the
/// remaster's closing (event 325) runs DisplayConditions 7 too. The remaster leaves a unit taken from the roster out
/// when the roster hasn't the character (the PS1 makes it from its data), so hers is made from its data (flags 0x40,
/// WHOLE_UNIT_FLAGS_DROPPED): with an Alma in the roster already, that Alma stays home and this one isn't written back. This does 0x07B's part as each of the battle's events
/// loads (its opening, the second form's change, the closing): once, for her unit, while the roster has no Alma and
/// the unit isn't told to join yet, so a battle continued from a save gets it too. Called by
/// <see cref="RemixedScenarios"/>' event load.</para>
/// </summary>
internal static unsafe class FinalBattleAlma
{
    /// <summary>The remaster's final battle's events: its opening, the change into the second form, its closing.</summary>
    internal static readonly int[] Events = [323, 324, 325];
    internal const int AlmaSpriteSet = 0x30, AlmaBattleId = 0x14, Join = 0x10, WrittenBack = 0x01;
    /// <summary>The remaster's battle unit's battle data id (PS1 +0x161).</summary>
    private const int BattleIdAt = 0x191;
    /// <summary>What 0x07B writes into her unit (PS1 offset, bytes, value): the learned abilities of job indices 0, 5
    /// and 11 (+0x99, 3 bytes a job), their total JP (+0x104) and their JP (+0xDC).</summary>
    internal static readonly (int Offset, int Bytes, int Value)[] Writes =
    [
        (0x99, 3, 0x80C4), (0xA8, 3, 0x400008), (0xBA, 3, 0x40000),
        (0x104, 2, 0x378), (0xDC, 2, 0x58), (0xE6, 2, 0x56), (0x10E, 2, 0x29A), (0x11A, 2, 0x1BC), (0xF2, 2, 0x4A),
    ];

    /// <summary>Whether a roster slot holds Alma (as RosterHasUnit 0x80 0x30 asks: a slot in use, by sprite set).</summary>
    internal static bool RosterHasAlma(byte* roster)
    {
        for (var k = 0; k < UnitTables.RosterSlots; k++)
        {
            var slot = roster + k * UnitTables.RosterSize;
            if (slot[1] != 0xFF && slot[0] == AlmaSpriteSet)
                return true;
        }
        return false;
    }

    /// <summary>0x07B's part for <paramref name="units"/> (the 21 battle units) and <paramref name="roster"/>. Returns
    /// whether it told her to join, and what it found.</summary>
    internal static (bool Done, string Note) Prepare(byte* units, byte* roster)
    {
        if (units == null || roster == null)
            return (false, "no battle units or roster yet");
        if (RosterHasAlma(roster))
            return (false, "the roster has Alma: she's taken from it and written back");
        for (var k = 0; k < Battle.UnitCount; k++)
        {
            var unit = units + k * Battle.UnitSize;
            // Her record is there from the battle's start, off the field (+1 0xFF) until the opening brings her on.
            if (unit[0] == 0 || unit[BattleIdAt] != AlmaBattleId)
                continue;
            if (unit[0] != AlmaSpriteSet || (unit[6] & Join) != 0)
                return (false, $"battle unit {k} (battle id 0x{AlmaBattleId:X}) has sprite set 0x{unit[0]:X2} and flags "
                               + $"0x{unit[6]:X2}: left as it is");
            unit[6] = (byte)(unit[6] & ~WrittenBack | Join);
            foreach (var (offset, bytes, value) in Writes)
                for (var b = 0; b < bytes; b++)
                    unit[Ps1Memory.UnitField(offset + b)] = (byte)(value >> 8 * b);
            return (true, $"battle unit {k} (Alma) joins at the battle's end: her flags 0x{unit[6]:X2}, ReMixed's "
                          + "abilities and JP");
        }
        return (false, $"no battle unit with battle id 0x{AlmaBattleId:X}");
    }
}
