namespace IvaliceRemixed.Patches;

/// <summary>
/// A guard for the party menu's item lists, whose damage crashed the game each time the menu opened (a player at
/// chapter 4's start on 0.9.118, 2026-12-22: exe+0x32A24C, the draw buffers' pointer [0x1874A18] = 0x7FF704600460).
/// <para>The game keeps the order of the party's items in ten lists of halfwords, saved with the game (a slot's +0x8A6C
/// on): one a kind at 0x7B24B0-0x7B26E1, and again at 0x1874540 with the list of all items last (0x1874726). As the
/// menu opens (0x285F80, a kind at a time; the shop's fitting 0x39684C too) an item newly owned goes in at a list's
/// front, every entry moving one up to the first that is 0xFF or from 0x105, and one no longer owned comes out, the
/// entries behind it moving one down as far. Nothing checks a list's size: in one that has lost its 0xFF the moves run
/// on through what follows. Past the all-items list that is the load screen's data, all zeros in a game started with
/// Continue, then the pointer, whose low halfword (0x0460: the menu's buffers are at exe+0x3760460) stops them: an item
/// in copies it over the next halfword, an item out after it copies it back, 0x....0460 0460, the player's value. The
/// load screen leaves 0x7F7D right behind the list, which stops the moves early, so the same save opened from there
/// needn't crash.</para>
/// <para>What took the 0xFF isn't known (none of 86 saves here has such a list). Each list is checked before the game
/// walks it: one without its 0xFF within its size, or with an entry that's no item or is there twice, is emptied, and
/// the game's own fill puts back every item the party owns, in the game's order.</para>
/// </summary>
internal static unsafe class ItemLists
{
    // Both: mov rax, rsp; four saves; push r12, r14, r15; sub rsp, 0x20; mov r15d, 0xFF; movsxd rsi, ecx; mov ebx, 1;
    // lea r12, [the lists' pointers, or the image]; lea r14d, [r15+6]; movzx ecx, bx; then call, or movzx edi, bx.
    private const string Entry =
        "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 54 41 56 41 57 48 83 EC 20 41 BF FF 00 00 00 "
        + "48 63 F1 BB 01 00 00 00 4C 8D 25 ?? ?? ?? ?? 45 8D 77 06 0F B7 CB ";
    internal const string FillPattern = Entry + "E8", FittingPattern = Entry + "0F B7 FB E8";
    internal const int Kinds = 5;
    internal const ushort End = 0xFF, IdEnd = 0x105;

    /// <summary>The lists: where each starts (RVA) and how many halfwords it has, its 0xFF among them (the sizes the
    /// save copies).</summary>
    internal static readonly (int At, int Size)[] Lists =
    [
        (0x7B2550, 141), (0x7B2678, 30), (0x7B24B0, 38), (0x7B2500, 34), (0x7B26B8, 21),
        (0x1874540, 141), (0x187465A, 30), (0x1874696, 38), (0x18746E2, 34), (0x1874726, 262),
    ];

    internal static nint FillAt, FittingAt;
    private static delegate* unmanaged<int, void> _fill, _fitting;
    private static nint _image;
    private static Log _log = null!;

    public static void Install(Game game)
    {
        var image = game.Image;
        _log = game.Log;
        _image = image.ImageStart;
        FillAt = image.FindUnique(FillPattern);
        FittingAt = image.FindUnique(FittingPattern);
        // The fill's own table of the lists by kind, against the addresses above.
        var table = (nint*)GameImage.Rip(FillAt + 0x2B, 3, 7);
        for (var kind = 0; kind < Kinds; kind++)
            if (image.Pointer(table[kind]) != _image + Lists[kind].At)
                throw new InvalidDataException($"the item list of kind {kind} isn't at 0x{Lists[kind].At:X}");
        _fill = (delegate* unmanaged<int, void>)game.Hooks.Hook(
            FillAt, (nint)(delegate* unmanaged<int, void>)&Fill, "the item lists' fill");
        _fitting = (delegate* unmanaged<int, void>)game.Hooks.Hook(
            FittingAt, (nint)(delegate* unmanaged<int, void>)&Fitting, "the shop fitting's item lists");
    }

    /// <summary>Whether a list is one the game can walk: its 0xFF within its size, each entry before it an item, once.</summary>
    internal static bool Sound(ReadOnlySpan<ushort> list)
    {
        Span<bool> seen = stackalloc bool[IdEnd];
        seen.Clear();
        foreach (var id in list)
        {
            if (id == End)
                return true;
            if (id is 0 or 0xFE or >= IdEnd || seen[id])
                return false;
            seen[id] = true;
        }
        return false;
    }

    /// <summary>Empties each list that isn't <see cref="Sound"/>. Returns the lists emptied, by their RVA.</summary>
    internal static List<int> Repair(nint image)
    {
        var emptied = new List<int>();
        foreach (var (at, size) in Lists)
        {
            var list = new Span<ushort>((void*)(image + at), size);
            if (Sound(list))
                continue;
            list.Clear();
            list[0] = End;
            emptied.Add(at);
        }
        return emptied;
    }

    private static void Check()
    {
        try
        {
            var emptied = Repair(_image);
            if (emptied.Count == 0)
                return;
            _log.Info($"item lists: {emptied.Count} damaged ({string.Join(", ", emptied.Select(at => $"0x{at:X}"))}), "
                      + "made again from the party's items");
            for (var kind = 0; kind < Kinds; kind++)
                _fill(kind);
        }
        catch (Exception e)
        {
            _log.Error($"item lists: the check failed: {e.Message}");
        }
    }

    [System.Runtime.InteropServices.UnmanagedCallersOnly]
    private static void Fill(int kind)
    {
        Check();
        _fill(kind);
    }

    [System.Runtime.InteropServices.UnmanagedCallersOnly]
    private static void Fitting(int kind)
    {
        Check();
        _fitting(kind);
    }
}
