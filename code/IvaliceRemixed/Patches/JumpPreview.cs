using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace IvaliceRemixed.Patches;

/// <summary>
/// The turn order previews a Jump while it's being chosen, as it does a spell: with the battle menu's cursor on Jump, and
/// while Jump's target is picked, the list shows where the Jumping unit lands. Installed by <see cref="Rules"/> with
/// "jump-preview".
/// </summary>
/// <remarks>
/// <para>The turn order (0x215E54) asks 0x2333E8 for its list each time it's rebuilt. The remaster previews an action
/// only from an ability or item list: when the current list's first entry (<c>[0x184A9B0]</c>) is 0x7000 | ability or
/// 0x3800 | item, the mode at <c>[0x3CD9DC0] + 0x346C</c> is 1 or 2, and 0x2333E8 puts the entry under the list's
/// cursor (<c>[0xD40950] + 0x158</c>) in its record (0x2FD35A4: +0 the unit, +1 the skillset, +2 the ability, +0xA 5)
/// and hands it to 0x30FE60, which queues it while simulating (the queue 0x281434 with <c>[0x186AF80]</c> = 2), builds
/// the list and puts the unit's state back. Jump (skillset 0x12, type 9) has no list: its command goes straight to the
/// target, so the mode stays 0 (the list is cleared, 0x2366C0, when a list is left).</para>
/// <para>Here 0x2333E8 is hooked: with the mode 0, for the acting unit (<c>0x7DCF9A</c>), when the Abilities panel is
/// open (its widget, <c>[[[0x3CD9DA8] + 0x10] + 0x40] + 0x48</c>, has +0x15FD set, as 0x203194 reads it; the top menu
/// keeps the panel's last row) with its cursor (<c>[0xD40950] + 0x1B0</c>) on a Jump command (the panel's skillsets
/// at 0xD40838), or the battle UI (0x2607C0) aims its action record (+0x178) of skillset 0x12 (state 0x16 at
/// 0xC6B1CC, seen in the game; 0x17 and 0x19, where the unit info names it "Jump", too), a record of Jump goes through
/// 0x30FE60 instead and the mode becomes 1, so the list is drawn as a preview. The queue's type 9 case (0x281902) gives
/// the CT, 50 / Speed, whatever the ability.</para>
/// <para>The preview's row gets the list's highlight (a frame), which the game takes off when an ability list is left.
/// Jump never opens one, so the frame stayed on that row after the preview, on the panel and in the top menu (seen in
/// the game). The turn order (0x215E54) is hooked too: after a frame whose rebuild ended the preview, the highlight is
/// put back with 0x216ACC(1), as the game's menus do (on the unit under the map cursor, or none).</para>
/// </remarks>
internal static unsafe class JumpPreview
{
    public const int Skillset = 0x12, Ability = 0x18A;
    private const int RecordSize = 20, ModeAt = 0x346C, PanelRowAt = 0x1B0, PanelRows = 6, UiRecordAt = 0x178;
    private const int PanelOpenAt = 0x15FD;

    private static Game _game = null!;
    private static delegate* unmanaged<int*, byte*, byte> _original;            // 0x2333E8's original
    private static delegate* unmanaged<byte*, byte*, byte*, int, int> _simulate; // 0x30FE60 (unit, record, list, 1)
    private static delegate* unmanaged<byte*> _ui;                              // 0x2607C0: the acting unit's battle UI
    private static delegate* unmanaged<void> _turnOrder;                        // 0x215E54's original
    private static delegate* unmanaged<byte, void> _highlight;                   // 0x216ACC: the list's highlight
    private static byte** _root;      // [0x3CD9DC0]: the turn order's mode at +0x346C
    private static byte** _panel;     // [0xD40950]: the menu, the Abilities panel's row at +0x1B0
    private static byte* _commands;   // 0xD40838: the panel's skillsets
    private static short* _acting;    // 0x7DCF9A
    private static byte* _units;      // 0x1853CE0
    private static int* _state;       // 0xC6B1CC: the battle UI's state
    private static byte*** _uiRoot;   // [0x3CD9DA8]: the remaster's UI, the panel's widget behind it
    private static byte* _record;
    private static bool _shown;
    private static bool _ended;       // the preview went at the last rebuild: the list's highlight is put back after it
    private static int _failed;

    // For the offline check.
    internal static nint BuildAt { get; private set; }
    internal static byte* Record => _record;
    internal static byte** Root => _root;
    internal static byte** Panel => _panel;
    internal static byte* Commands => _commands;
    internal static short* Acting => _acting;
    internal static byte* Units => _units;
    internal static int* State => _state;
    internal static byte*** UiRoot => _uiRoot;

    public static void Install(Game game)
    {
        _game = game;
        var image = game.Image;
        var build = image.FindUnique(
            "48 89 5C 24 08 57 48 83 EC 20 4C 8B 05 ?? ?? ?? ?? 32 DB 4C 8B D2 48 8B F9 45 8B 88 6C 34 00 00");
        void Expect(nint at, byte[] bytes, string what)
        {
            if (!new ReadOnlySpan<byte>((void*)at, bytes.Length).SequenceEqual(bytes))
                throw new InvalidDataException($"the turn order's preview: {what} isn't the code this DLL expects");
        }
        Expect(build + 0x3F, [0x48, 0x8B, 0x05], "the menu");
        Expect(build + 0x54, [0x48, 0x8B, 0x05], "the list");
        Expect(build + 0xB9, [0x48, 0x0F, 0xBF, 0x05], "the acting unit");
        Expect(build + 0xDA, [0x48, 0x8D, 0x05], "the units");
        Expect(build + 0xF8, [0xE8], "the simulated queue");
        _root = (byte**)GameImage.Rip(build + 0xA, 3, 7);
        _panel = (byte**)GameImage.Rip(build + 0x3F, 3, 7);
        _acting = (short*)GameImage.Rip(build + 0xB9, 4, 8);
        _units = (byte*)GameImage.Rip(build + 0xDA, 3, 7);
        _simulate = (delegate* unmanaged<byte*, byte*, byte*, int, int>)GameImage.Rip(build + 0xF8, 1, 5);
        // The unit info: call 0x2607C0; mov r12d, 0x12; …; cmp dword [state], 0x19.
        var info = image.FindUnique("41 BC 12 00 00 00 48 3B E8 75 ?? F6 85 54 01 00 00 08 75 ?? 83 3D ?? ?? ?? ?? 19");
        Expect(info - 5, [0xE8], "the battle UI's call");
        _ui = (delegate* unmanaged<byte*>)GameImage.Rip(info - 5, 1, 5);
        _state = (int*)GameImage.Rip(info + 0x14, 2, 7);
        // The list builder (0x23678C; its copy 0x2EA58C has a menu of its own): mov rax, [menu]; …;
        // movsx rcx, word [rax + 0x1B0]; …; mov r13b, [rcx + base + skillsets].
        var commands = image.FindExactly("48 0F BF 88 B0 01 00 00 B8 FF FF 00 00 8D 7D 01 46 8A AC 09 ?? ?? ?? ??", 2)
            .Where(at => *(byte*)(at - 0x2E) == 0x48 && *(byte*)(at - 0x2D) == 0x8B && GameImage.Rip(at - 0x2E, 3, 7) == (nint)_panel)
            .Select(at => *(int*)(at + 0x14)).ToArray();
        if (commands.Length != 1)
            throw new InvalidDataException("the turn order's preview: the panel's skillsets aren't where this DLL expects");
        _commands = (byte*)(image.ImageStart + commands[0]);
        // 0xE4BDC, the panel's row slots: mov rax, [ui] (as CommandPanel finds it).
        var slot = image.FindUnique(
            "48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 20 48 8B 05 ?? ?? ?? ?? 41 8B F9 41 8B F0 48 63 DA 48 8B 48 10 48 8B 49 40");
        _uiRoot = (byte***)GameImage.Rip(slot + 15, 3, 7);
        _record = (byte*)NativeMemory.AllocZeroed(RecordSize);
        // The turn order (0x215E54, each frame; it rebuilds its list when [0xD4058C] is -1) and the list's highlight
        // (0x216ACC: with 1 and the mode 0, on the unit under the map cursor, or none).
        var turnOrder = image.FindUnique(
            "05 00 FD FF FF A9 FF FD FF FF 75 0B 89 1D ?? ?? ?? ?? E9 ?? ?? ?? ?? 83 3D ?? ?? ?? ?? FF") - 0x76;
        Expect(turnOrder, [0x48, 0x8B, 0xC4, 0x48, 0x89, 0x58, 0x08], "the turn order");
        _highlight = (delegate* unmanaged<byte, void>)image.FindUnique(
            "40 53 48 83 EC 20 83 3D ?? ?? ?? ?? 00 0F 85 ?? ?? ?? ?? 8B 05 ?? ?? ?? ?? 83 F8 5A 0F 84 ?? ?? ?? ?? 83 F8 61");
        _original = (delegate* unmanaged<int*, byte*, byte>)game.Hooks.Hook(
            build, (nint)(delegate* unmanaged<int*, byte*, byte>)&Build, "the turn order's preview");
        _turnOrder = (delegate* unmanaged<void>)game.Hooks.Hook(
            turnOrder, (nint)(delegate* unmanaged<void>)&TurnOrder, "the turn order");
        BuildAt = build;
    }

    /// <summary>The acting unit's battle index when the turn order should preview its Jump, or -1.</summary>
    internal static int Previewed()
    {
        if (*(int*)(*_root + ModeAt) != 0)
            return -1;
        int index = *_acting;
        if ((uint)index >= Battle.UnitCount || _units[index * Battle.UnitSize + 1] == 0xFF)
            return -1;
        var state = *_state;
        if (state is 0x16 or 0x17 or 0x19)
        {
            var ui = _ui();
            return ui != null && ui[UiRecordAt + 1] == Skillset ? index : -1;
        }
        if (!PanelOpen())
            return -1;
        var row = *(short*)(*_panel + PanelRowAt);
        return (uint)row < PanelRows && _commands[row] == Skillset ? index : -1;
    }

    /// <summary>Whether the battle menu's Abilities panel is open (not the top menu, which keeps its last row).</summary>
    private static bool PanelOpen()
    {
        if (*_panel == null || *_uiRoot == null)
            return false;
        var a = *(byte**)((byte*)*_uiRoot + 0x10);
        var b = a == null ? null : *(byte**)(a + 0x40);
        var widget = b == null ? null : *(byte**)(b + 0x48);
        return widget != null && widget[PanelOpenAt] != 0;
    }

    /// <summary>
    /// The turn order's frame. The preview's highlight (a frame on its row) goes when the game leaves an ability list,
    /// a way Jump doesn't take; after a frame whose rebuild ended the preview, it's put back as the game's menus do.
    /// </summary>
    [UnmanagedCallersOnly]
    private static void TurnOrder()
    {
        _turnOrder();
        if (!_ended)
            return;
        _ended = false;
        try
        {
            if (*(int*)(*_root + ModeAt) == 0)
                _highlight(1);
        }
        catch (Exception e)
        {
            Failed("the list's highlight", e);
        }
    }

    [UnmanagedCallersOnly]
    private static byte Build(int* count, byte* list)
    {
        try
        {
            var index = Previewed();
            if (index >= 0)
            {
                new Span<byte>(_record, RecordSize).Clear();
                _record[0] = (byte)index;
                _record[1] = Skillset;
                *(ushort*)(_record + 2) = Ability;
                _record[0xA] = 5;
                *(int*)(*_root + ModeAt) = 1;
                *count = Math.Max(_simulate(_units + index * Battle.UnitSize, _record, list, 1), 0);
                var first = !_shown;
                _shown = true;
                if (first)
                    Tracer.Line(_game.Log, $"jump preview: unit {index}'s Jump in the turn order");
                return (byte)(first ? 1 : 0);
            }
        }
        catch (Exception e)
        {
            Failed("the preview", e);
        }
        _ended |= _shown;
        _shown = false;
        return _original(count, list);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Failed(string what, Exception e)
    {
        if (Interlocked.Increment(ref _failed) <= 3)
            _game.Log.Error($"jump preview: {what} failed: {e}");
    }
}
