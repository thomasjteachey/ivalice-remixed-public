namespace IvaliceRemixed.Patches;

/// <summary>
/// A job is mastered when every ability a unit can learn in it is learned (a tester's report, 2026-12-03: no unit could
/// master Thief or Time Mage). The remaster calls a job mastered when its count of the job's abilities the unit hasn't
/// learned is 0, and counts every ability in the skillset, even one nobody can learn. ReMixed puts such abilities into
/// skillsets the players' jobs use, for the enemies that use them (no JP price, not learned on hit): the Monk's Stop
/// Bracelet (0xB7), the Time Mage's Teleport 2 (0x1F3), the Summoner's Non-charge (0x1E3, which ReMixed's Cast Time
/// option gives everyone), the Thief's Shadow Stitch (0xB6), and Ramza's Ultima and All-ultima (0xE5, 0xE6, the
/// enemies' own). The PS1 has no mastery to count, so in ReMixed they block nothing; here they blocked those jobs'
/// "Master". The count now leaves out an ability the unit can't buy (flags bit 7) and can't learn on hit (bit 5), so
/// Zodiac (0x4B) and Ultima (0x9A), learned on hit, still count, as they do in the remaster, and so do the Hell Knight's
/// sixteen monster skills. Installed by <see cref="Rules"/> with "mastery-count".
/// </summary>
/// <remarks>
/// <para>The count is mode 3 of the list builder 0x2867BC (unit, job, kind, list, mode), from 0x2869B9: lea eax,
/// [rdi + 1]; test r8d, r8d (learned); cmovne; the same for rsi; jmp to the loop's next ability (inc rbp, 0x286A37).
/// Its callers: the job menu's Master mark (0x3688AE), the learn screen's (0x2B90B8), the job-mastery achievements
/// (0x0DC77C, from 0x0DCFE4 and the routine before it) and, after a purchase, the Onion Knight's level (0x289463, a job
/// the port doesn't show). Mode 3 stores no entries, so rsi (the store index) needn't move. rbx holds the ability, r10
/// the image base and r9 0, as for mode 2's flag test just after (0x2869D6). The other builders' counts of abilities not
/// learned (0x28A474's mode 3) have no callers.</para>
/// <para>The build checks that no ability in a skillset is learned on hit with a learn rate of 0, which this test would
/// still count (build_mod.py <c>mastery_skipped</c>).</para>
/// </remarks>
internal static unsafe class MasteryCount
{
    // cmp edx, 1 (mode 3); jne next; mode 3 (24 bytes); mode 2's start: test r8d, r8d; jne; cmp [r10 + rbx × 8 + flags], r9b.
    private const string Count =
        "83 FA 01 75 7E 8D 47 01 45 85 C0 0F 45 C7 8B F8 48 8D 46 01 48 0F 45 C6 48 8B F0 EB 66 45 85 C0 75 2D 45 38 8C DA ?? ?? ?? ??";
    internal const int CountAt = 5, FlagsAt = 38, Length = 24;
    /// <summary>The loop's next ability (inc rbp), from the site.</summary>
    internal const int NextAt = 0x7E;
    /// <summary>The flags an ability nobody can learn has, of those the test reads: can't learn with JP, not on hit.</summary>
    internal const byte Tested = 0xA0, Never = 0x80;

    // For the offline check.
    internal static nint Site { get; private set; }

    /// <summary>The new mode 3, for the flags at <paramref name="flags"/> (r10 + rbx × 8 + it).</summary>
    internal static byte[] Code(int flags)
    {
        var d = BitConverter.GetBytes(flags);
        return
        [
            0x45, 0x85, 0xC0,                       // test r8d, r8d: learned
            0x75, NextAt - 5,                       // jne next: not counted
            0x41, 0x8A, 0x84, 0xDA, d[0], d[1], d[2], d[3], // mov al, [r10 + rbx × 8 + flags]
            0x24, Tested,                           // and al, 0xA0
            0x3C, Never,                            // cmp al, 0x80: can't buy, not learned on hit
            0x74, NextAt - 19,                      // je next: nobody can learn it, not counted
            0xFF, 0xC7,                             // inc edi: counted
            0xEB, NextAt - 23,                      // jmp next
            0x90,
        ];
    }

    public static void Install(Game game)
    {
        var match = game.Image.FindUnique(Count);
        var flags = *(int*)(match + FlagsAt);
        Site = match + CountAt;
        GameImage.WriteCode(Site, Code(flags));
    }
}
