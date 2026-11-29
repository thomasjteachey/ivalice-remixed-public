using System.Runtime.InteropServices;

namespace IvaliceRemixed.Patches;

/// <summary>
/// The battle menu's Abilities panel scrolls, so a unit with five or six commands (Two Spells' extra White and Black
/// Magic; the game's own Equip Change after Defend) sees every one (dashboard bug 46: rows 4–5 were selectable but
/// blank, and the cursor wrapped to Attack without the panel moving).
/// </summary>
/// <remarks>
/// <para>The command list (0x30E010, up to six) is the game's own; the remaster draws it in a four-button widget,
/// "RadioButton01"–"04" (its object at the battle UI's <c>[[[+0x3CD9DA8]+0x10]+0x40]+0x48</c>). The menu's list step
/// (0x2EB174, and its copy 0x2371F8) hands each row's text id (0xB000 + skillset) and flag to 0xE4BDC, which keeps
/// them for rows 0–3 only, at the widget's +0xA4 (8 bytes a row); the widget's titles come from those four slots
/// (0x1560D0, from the UI binding 0xE8728), and the menu's cursor (the menu at +0x1B0, rows up to +0x17E) goes to the
/// widget through its window callback (0xE7C90 and the show callback, both to 0x156730: highlight button n, n at
/// +0x15EC). So rows 4–5 had no slot, no title, no highlight.</para>
/// <para>Here 0xE4BDC's rows all go to a mirror of six, and the slots hold a window of four: when the cursor set
/// (0x156730) gets a row outside it, the window moves (the least it can), the four slots are filled from the mirror
/// and the titles redone, and the widget gets the cursor's place in the window. +0x15EC is the logical row again
/// after that, as the menu loop reads it so (the opened skillset's subtitle, from the command list at that row); the
/// one reader that wants the button (0x156B40, the list's title) gets the window's place for its call. The help box
/// over the command (the menu loop 0x2E38E4 and its copy 0x22CBE4, three places each) read the slot at the logical
/// row, behind a "row below 4" test: those reads go to a stub that reads the mirror (rows 0–5), the test gone. With
/// four commands or fewer nothing changes: the window stays at the top and the mirror is the slots.</para>
/// </remarks>
internal static unsafe class CommandPanel
{
    public const int Rows = 6, Window = 4;
    private const int SlotsAt = 0xA4, SlotSize = 8, ButtonAt = 0x15EC;

    private static Game _game = null!;
    private static byte** _ui;                                              // 0x3CD9DA8
    private static delegate* unmanaged<nint, int, int, int, void> _slot;     // 0xE4BDC's original
    private static delegate* unmanaged<byte*, int, byte, void> _cursor;     // 0x156730's original
    private static delegate* unmanaged<byte*, void> _titles;                // 0x1560D0's original
    private static delegate* unmanaged<byte*, int, void> _listTitle;        // 0x156B40's original
    private static delegate* unmanaged<byte*, int, int> _readBack;          // 0xE62B0's original
    private const int PanelWindow = 4, InputModes = 0x2A20, WidgetMode = 1;
    private static int* _mirror;                                            // Rows × (text id, flag), then spare
    private static int _top, _row = -1;
    private static int _failed;

    /// <summary>For the offline check: the patched reads and the stubs.</summary>
    internal static readonly List<nint> ReadSites = [];
    internal static nint EdiStub { get; private set; }
    internal static nint EbxStub { get; private set; }
    internal static int* Mirror => _mirror;
    internal static int Top => _top;

    public static void Install(Game game)
    {
        _game = game;
        var image = game.Image;
        // 0xE4BDC (ui, row, text id, flag): the row's slot, for rows below 4.
        var slot = image.FindUnique(
            "48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 20 48 8B 05 ?? ?? ?? ?? 41 8B F9 41 8B F0 48 63 DA 48 8B 48 10 48 8B 49 40");
        _ui = (byte**)GameImage.Rip(slot + 15, 3, 7);
        // The titles (0x1560D0) from the UI binding 0xE8728; the cursor set (0x156730) from the window callback 0xE7C90.
        var titlesCall = image.FindUnique("48 8B 48 48 48 85 C9 74 05 E8 ?? ?? ?? ?? B0 01 48 83 C4 38 C3") + 9;
        var cursorCall = image.FindUnique("48 83 78 40 00 74 0A 45 33 C0 8B D3 E8 ?? ?? ?? ?? B0 01") + 12;
        var titles = GameImage.Rip(titlesCall, 1, 5);
        var cursor = GameImage.Rip(cursorCall, 1, 5);
        // 0x156B40 (widget, flag): the opened list's title, from the button at +0x15EC.
        var listTitle = image.FindUnique(
            "48 89 5C 24 08 48 89 74 24 10 48 89 7C 24 18 55 41 56 41 57 48 8D 6C 24 90 48 81 EC 70 01 00 00 48 8B 59 48 8B F2 4C 8B F1 48 85 DB 0F 84");
        // 0xE62B0 (menus, window): the cursor a window's widget reports, which the menu's move takes as its row each
        // frame; in the widget mode (1) the Abilities panel's is its highlighted button (+0x590).
        var readBack = image.FindUnique(
            "48 83 EC 28 41 83 C9 FF 4C 8B D9 85 D2 0F 88 ?? ?? ?? ?? 4C 63 C2 46 8B 94 81 20 2A 00 00");
        // The help box's reads: "row < 4" (a jge to "none"), then mov edi/ebx, [widget + row*8 + 0xA4] (rax the row).
        var ediShort = image.FindExactly("7D F6 49 63 C7 8B BC ?? A4 00 00 00 85 FF 74 E8", 2);
        var ediLong = image.FindUnique("0F 8D ?? ?? ?? ?? 48 0F BF 47 50 8B BC C1 A4 00 00 00 85 FF");
        var ebxShort = image.FindExactly("7D F6 49 63 C7 8B 9C ?? A4 00 00 00 85 DB 74 E8", 2);
        var ebxLong = image.FindUnique("0F 8D ?? ?? ?? ?? 48 0F BF 43 50 8B 9C C1 A4 00 00 00 85 DB");

        var stubs = GameImage.AllocateCodeNear(slot, 0x100);
        _mirror = (int*)(stubs + 0x80);
        new Span<byte>(_mirror, 0x80).Clear();
        EdiStub = (nint)stubs;
        EbxStub = (nint)(stubs + 0x20);
        WriteReadStub(stubs, (nint)_mirror, ebx: false);
        WriteReadStub(stubs + 0x20, (nint)_mirror, ebx: true);
        foreach (var at in ediShort)
            PatchRead(at, 2, at + 5, EdiStub);
        PatchRead(ediLong, 6, ediLong + 11, EdiStub);
        foreach (var at in ebxShort)
            PatchRead(at, 2, at + 5, EbxStub);
        PatchRead(ebxLong, 6, ebxLong + 11, EbxStub);

        _slot = (delegate* unmanaged<nint, int, int, int, void>)game.Hooks.Hook(
            slot, (nint)(delegate* unmanaged<nint, int, int, int, void>)&Slot, "the Abilities panel's row slots");
        _cursor = (delegate* unmanaged<byte*, int, byte, void>)game.Hooks.Hook(
            cursor, (nint)(delegate* unmanaged<byte*, int, byte, void>)&Cursor, "the Abilities panel's cursor");
        _titles = (delegate* unmanaged<byte*, void>)game.Hooks.Hook(
            titles, (nint)(delegate* unmanaged<byte*, void>)&Titles, "the Abilities panel's titles");
        _listTitle = (delegate* unmanaged<byte*, int, void>)game.Hooks.Hook(
            listTitle, (nint)(delegate* unmanaged<byte*, int, void>)&ListTitle, "the opened list's title");
        _readBack = (delegate* unmanaged<byte*, int, int>)game.Hooks.Hook(
            readBack, (nint)(delegate* unmanaged<byte*, int, int>)&ReadBack, "the menus' cursor read back from their widgets");
    }

    /// <summary>The test's jump (2 or 6 bytes at <paramref name="test"/>) to nops, and the read (7 bytes) to a call of the stub.</summary>
    private static void PatchRead(nint test, int testSize, nint read, nint stub)
    {
        var nops = new byte[testSize];
        Array.Fill(nops, (byte)0x90);
        GameImage.WriteCode(test, nops);
        var call = new byte[] { 0xE8, 0, 0, 0, 0, 0x90, 0x90 };
        BitConverter.TryWriteBytes(call.AsSpan(1), checked((int)(stub - (read + 5))));
        GameImage.WriteCode(read, call);
        ReadSites.Add(read);
    }

    /// <summary>The stub: edi (or ebx) = the mirror's text id at row rax, 0 for a row outside 0–5. Flags and rdi (rbx) only.</summary>
    internal static void WriteReadStub(byte* stub, nint mirror, bool ebx)
    {
        var code = new List<byte> { 0x48, 0x83, 0xF8, Rows, 0x73, 0x0E };  // cmp rax, 6; jae none
        code.AddRange([0x48, (byte)(ebx ? 0xBB : 0xBF)]);                  // mov rdi/rbx, mirror
        code.AddRange(BitConverter.GetBytes((long)mirror));
        code.AddRange([0x8B, (byte)(ebx ? 0x1C : 0x3C), (byte)(ebx ? 0xC3 : 0xC7), 0xC3]); // mov e?x, [r?x + rax*8]; ret
        code.AddRange([0x31, (byte)(ebx ? 0xDB : 0xFF), 0xC3]);           // none: xor e?x, e?x; ret
        code.ToArray().CopyTo(new Span<byte>(stub, code.Count));
    }

    /// <summary>The Abilities panel's widget, or null.</summary>
    private static byte* Panel()
    {
        var ui = *_ui;
        if (ui == null) return null;
        var a = *(byte**)(ui + 0x10);
        if (a == null) return null;
        var b = *(byte**)(a + 0x40);
        return b == null ? null : *(byte**)(b + 0x48);
    }

    /// <summary>How many rows the mirror holds (up to the first empty one).</summary>
    internal static int Count()
    {
        var n = 0;
        while (n < Rows && _mirror[n * 2] != 0)
            n++;
        return n;
    }

    /// <summary>The window's top for a cursor row: moved the least that shows the row, within the list.</summary>
    internal static int WindowTop(int top, int row, int count)
    {
        if (count <= Window)
            return 0;
        if (row >= 0)
        {
            if (row < top) top = row;
            if (row >= top + Window) top = row - Window + 1;
        }
        return Math.Clamp(top, 0, count - Window);
    }

    /// <summary>Puts the window for <see cref="_row"/> in the widget's slots. True if a slot changed.</summary>
    internal static bool Fill(byte* widget)
    {
        var count = Count();
        var top = WindowTop(_top, _row, count);
        var changed = false;
        for (var k = 0; k < Window; k++)
        {
            var slot = (int*)(widget + SlotsAt + k * SlotSize);
            int id = 0, flag = 0;
            if (top + k < count)
            {
                id = _mirror[(top + k) * 2];
                flag = _mirror[(top + k) * 2 + 1];
            }
            if (slot[0] != id || slot[1] != flag)
            {
                slot[0] = id;
                slot[1] = flag;
                changed = true;
            }
        }
        if (top != _top)
            Tracer.Line(_game.Log, $"command panel: rows {top}-{top + Window - 1} of {count} in view");
        _top = top;
        return changed;
    }

    /// <summary>0xE4BDC: the row into the mirror (row 0's clear empties it), then the game's slot as before.</summary>
    [UnmanagedCallersOnly]
    private static void Slot(nint ui, int row, int id, int flag)
    {
        try
        {
            if (row == 0 && id == 0)
                new Span<int>(_mirror, Rows * 2).Clear();
            if ((uint)row < Rows)
            {
                _mirror[row * 2] = id;
                _mirror[row * 2 + 1] = flag;
            }
        }
        catch (Exception e)
        {
            Failed("the row slots", e);
        }
        _slot(ui, row, id, flag);
    }

    /// <summary>0x156730 (widget, row, flag): the window moved to the row, then the button at its place in the window.</summary>
    [UnmanagedCallersOnly]
    private static void Cursor(byte* widget, int row, byte flag)
    {
        var place = row;
        var scrolled = false;
        try
        {
            if (row >= 0 && widget != null && widget == Panel())
            {
                _row = row;
                if (Fill(widget))
                    _titles(widget);
                place = row - _top;
                scrolled = true;
            }
        }
        catch (Exception e)
        {
            Failed("the cursor", e);
        }
        _cursor(widget, place, flag);
        if (scrolled && place != row && *(int*)(widget + ButtonAt) == place)
            *(int*)(widget + ButtonAt) = row;
    }

    /// <summary>0x1560D0 (widget): the slots put to the window first (a list made again since the cursor's last move).</summary>
    [UnmanagedCallersOnly]
    private static void Titles(byte* widget)
    {
        try
        {
            if (widget != null && widget == Panel())
                Fill(widget);
        }
        catch (Exception e)
        {
            Failed("the titles", e);
        }
        _titles(widget);
    }

    /// <summary>0x156B40 (widget, flag): the button at the cursor's place in the window, not its row.</summary>
    [UnmanagedCallersOnly]
    private static void ListTitle(byte* widget, int flag)
    {
        var button = (int*)(widget + ButtonAt);
        var saved = 0;
        var moved = false;
        try
        {
            if (widget != null && _top > 0 && widget == Panel() && *button >= _top)
            {
                saved = *button;
                *button = saved - _top;
                moved = true;
            }
        }
        catch (Exception e)
        {
            Failed("the list's title", e);
        }
        _listTitle(widget, flag);
        if (moved)
            *button = saved;
    }

    /// <summary>
    /// 0xE62B0 (menus, window): the Abilities panel's highlighted button is its place in the window, and the menu takes
    /// what this returns as its row (each frame: a scrolled panel's button 3 for row 4 moved the cursor up to 3, and on
    /// down to Attack, as the window followed). The window's top goes back on.
    /// </summary>
    [UnmanagedCallersOnly]
    private static int ReadBack(byte* menus, int window)
    {
        var place = _readBack(menus, window);
        try
        {
            return ToRow(place, window, window == PanelWindow ? *(int*)(menus + InputModes + window * 4) : 0);
        }
        catch (Exception e)
        {
            Failed("the cursor read back", e);
        }
        return place;
    }

    /// <summary>A reported place as the panel's row: the window's top added, for the panel's window in the widget mode.</summary>
    internal static int ToRow(int place, int window, int mode) =>
        window == PanelWindow && mode == WidgetMode && place is >= 0 and < Window ? place + _top : place;

    /// <summary>For the offline check: a row into the mirror as 0xE4BDC's hook takes it, without the game's slot.</summary>
    internal static void SetRow(int row, int id, int flag)
    {
        if (row == 0 && id == 0)
            new Span<int>(_mirror, Rows * 2).Clear();
        _mirror[row * 2] = id;
        _mirror[row * 2 + 1] = flag;
    }

    /// <summary>For the offline check: the cursor's row and the window's top.</summary>
    internal static void SetCursor(int row, int top)
    {
        _row = row;
        _top = top;
    }

    private static void Failed(string what, Exception e)
    {
        if (Interlocked.Increment(ref _failed) <= 3)
            _game.Log.Error($"command panel: {what} failed: {e}");
    }
}
