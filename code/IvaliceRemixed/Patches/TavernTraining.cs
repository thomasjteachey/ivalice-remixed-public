namespace IvaliceRemixed.Patches;

/// <summary>The Tavern's two level courses. Training grows the existing stats by up to three levels toward the
/// roster's highest. Retraining rebuilds the stats from level one in the unit's current job and catches it up to that
/// level. ReMixed's posting promises the latter's whole career in the current job (TEST.EVT 0x0E7).</summary>
internal static unsafe class TavernTraining
{
    private static byte* _jobGrowths;
    private static delegate* unmanaged<byte**, int, void> _baseStats;

    internal static void Find(GameImage image)
    {
        _jobGrowths = Growth.FindJobGrowths(image);
        // The same native level-one stat initializer used by LevelScaling.Rebuild.
        _baseStats = (delegate* unmanaged<byte**, int, void>)GameImage.Rip(
            image.FindUnique("48 8D 83 87 00 00 00 48 89 44 24 40 E8") + 12, 1, 5);
    }

    internal static int Apply(int course, ReadOnlySpan<byte> slots, byte* roster) =>
        Apply(course, slots, roster, _jobGrowths, _baseStats);

    /// <summary>Apply a level course with supplied native data, also used by the offline check.</summary>
    internal static int Apply(int course, ReadOnlySpan<byte> slots, byte* roster, byte* jobs,
                              delegate* unmanaged<byte**, int, void> baseStats)
    {
        if (roster == null || jobs == null || course is not (93 or 94) || course == 94 && baseStats == null)
            return 0;
        var highest = 1;
        for (var slot = 0; slot < UnitTables.RosterSlots; slot++)
        {
            var record = roster + slot * UnitTables.RosterSize;
            if (record[1] != 0xFF)
                highest = Math.Max(highest, Math.Min((int)record[OldGuests.RosterLevel], 99));
        }
        var changed = 0;
        Span<byte> raw = stackalloc byte[15];
        var stats = stackalloc byte*[5];
        foreach (var slot in slots)
        {
            if (slot >= UnitTables.RosterSlots)
                continue;
            var record = roster + slot * UnitTables.RosterSize;
            if (record[1] == 0xFF || record[OldGuests.RosterLevel] is < 1 or > 99)
                continue;
            var before = record[OldGuests.RosterLevel];
            var target = course == 93 ? Math.Min(highest, before + 3) : Math.Max(highest, before);
            if (course == 93 && target == before)
                continue;

            if (course == 93)
                new ReadOnlySpan<byte>(record + SideChapterRoster.RosterRaw, raw.Length).CopyTo(raw);
            else
            {
                fixed (byte* first = raw)
                {
                    for (var k = 0; k < 5; k++)
                        stats[k] = first + 3 * k;
                    var gender = record[4];
                    var kind = (gender & 0x80) != 0 ? 0 : (gender & 0x40) != 0 ? 1 : 3;
                    baseStats(stats, kind);
                }
            }
            var own = jobs + record[OldGuests.RosterJob] * Growth.JobRecord;
            var twoJobs = Options.Current.JobStats == Options.JobStatRule.JobAndSecondary
                          || *(ushort*)(record + SideChapterRoster.RosterSupport) == Growth.TwoJobs;
            var second = Growth.SecondJob(record[0], record[SideChapterRoster.RosterSecondary], twoJobs);
            var other = second >= 0 ? jobs + second * Growth.JobRecord : own;
            var from = course == 93 ? before : 1;
            for (var level = from; level < target; level++)
                for (var k = 0; k < 5; k++)
                {
                    var at = 3 * k;
                    var value = (uint)(raw[at] | raw[at + 1] << 8 | raw[at + 2] << 16);
                    var growth = Math.Max(1, Math.Min((int)own[2 * k], other[2 * k]));
                    value = Math.Min(value + value / (uint)(growth + level), 0xFFFFFFu);
                    (raw[at], raw[at + 1], raw[at + 2]) = ((byte)value, (byte)(value >> 8), (byte)(value >> 16));
                }
            var oldRaw = new ReadOnlySpan<byte>(record + SideChapterRoster.RosterRaw, raw.Length);
            if (target != before || !raw.SequenceEqual(oldRaw))
                changed++;
            fixed (byte* first = raw)
                new ReadOnlySpan<byte>(first, raw.Length).CopyTo(new Span<byte>(record + SideChapterRoster.RosterRaw, raw.Length));
            record[OldGuests.RosterLevel] = (byte)target;
            record[SideChapterRoster.RosterExp] = 99; // ReMixed's course report puts EXP one point from the next level.
        }
        return changed;
    }
}
