using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace IvaliceRemixed.Patches;

/// <summary>
/// The turn order previews a Jump while it's being chosen, as it does a spell: with the battle menu's cursor on Jump, and
/// while Jump's target is picked, the list shows where the Jumping unit lands. Installed by <see cref="Rules"/> with
/// "jump-preview". Its rows also name a Jump (<see cref="NameJumps"/>), and with its hook on the list
/// <see cref="TurnOrderPairs"/> shows both actions of Two Spells and Two Shots.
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
    private static int* _rebuild;     // 0xD4058C: -1, the turn order rebuilds its list at its next frame
    private static bool _emptyNoted;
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
    internal static int* Rebuild => _rebuild;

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
        _rebuild = (int*)GameImage.Rip(turnOrder + 0x76 + 23, 2, 7); // cmp dword [the list's rebuild], -1
        _highlight = (delegate* unmanaged<byte, void>)image.FindUnique(
            "40 53 48 83 EC 20 83 3D ?? ?? ?? ?? 00 0F 85 ?? ?? ?? ?? 8B 05 ?? ?? ?? ?? 83 F8 5A 0F 84 ?? ?? ?? ?? 83 F8 61");
        _original = (delegate* unmanaged<int*, byte*, byte>)game.Hooks.Hook(
            build, (nint)(delegate* unmanaged<int*, byte*, byte>)&Build, "the turn order's preview");
        _turnOrder = (delegate* unmanaged<void>)game.Hooks.Hook(
            turnOrder, (nint)(delegate* unmanaged<void>)&TurnOrder, "the turn order");
        BuildAt = build;
        NameJumps(image);
        try
        {
            TurnOrderPairs.Install(game, (nint)_simulate);
        }
        catch (Exception e)
        {
            game.Log.Error($"rules: the turn order's rows for Two Spells and Two Shots not applied: {e.Message}");
        }
    }

    /// <summary>
    /// A Jump's row in the turn order says "Jump" (the skillset's name, 0xF84F4(0x12), as the unit info names it): the
    /// row (0x215540) names a charge's ability but leaves a Jump (its entry's 0x20) blank. Its test at 0x2157AE jumps
    /// here, and a Jump takes the name to the ability's copy (0x2157D8).
    /// </summary>
    private static void NameJumps(GameImage image)
    {
        // test r12b, dil (0x40, a charge); je; test dil, 0x20; jne skip; …; lea eax, [rcx-0x18A]; cmp eax, (gun skills)
        var at = image.FindUnique(
            "41 84 FC 74 43 40 F6 C7 20 75 3D 8B 84 24 ?? ?? ?? ?? 40 F6 C7 80 8D 88 00 01 00 00 0F 44 C8 8D 81 76 FE FF FF 83 F8") + 5;
        var name = image.FindUnique(
            "40 53 48 83 EC 20 48 8B 05 ?? ?? ?? ?? 8B D9 48 85 C0 75 20 48 8B 0D ?? ?? ?? ?? 48 85 C9 74 ?? 8D 50 29 E8");
        var back = at + 6;
        var skip = at + 6 + 0x3D;
        var copy = at + 0x2A;
        if (!new ReadOnlySpan<byte>((void*)copy, 4).SequenceEqual(new byte[] { 0x48, 0x83, 0xC0, 0x08 }))
            throw new InvalidDataException("the turn order's row: the name's copy isn't the code this DLL expects");
        var stub = GameImage.AllocateCodeNear(at, 48);
        byte[] code =
        [
            0x40, 0xF6, 0xC7, 0x20,             // test dil, 0x20
            0x75, 0x05,                         // jne jump
            0xE9, 0, 0, 0, 0,                   // jmp back
            0xB9, Skillset, 0, 0, 0,            // jump: mov ecx, 0x12
            0xE8, 0, 0, 0, 0,                   // call the skillset's name
            0x48, 0x85, 0xC0,                   // test rax, rax
            0x0F, 0x84, 0, 0, 0, 0,             // jz skip
            0xE9, 0, 0, 0, 0,                   // jmp copy
        ];
        void Put(int offset, nint target) =>
            BitConverter.TryWriteBytes(code.AsSpan(offset), checked((int)(target - ((nint)stub + offset + 4))));
        Put(7, back);
        Put(17, name);
        Put(26, skip);
        Put(31, copy);
        code.CopyTo(new Span<byte>(stub, code.Length));
        var jump = new byte[6];
        jump[0] = 0xE9;
        BitConverter.TryWriteBytes(jump.AsSpan(1), checked((int)((nint)stub - (at + 5))));
        jump[5] = 0x90;
        GameImage.WriteCode(at, jump);
        NameAt = at;
    }

    internal static nint NameAt { get; private set; }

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

    /// <summary>Whether any battle unit is in the battle's turns (+1, its number there, isn't 0xFF). The formation leaves
    /// every unit out until it's confirmed, and so does the save made at it.</summary>
    internal static bool AnyInTurns(byte* units)
    {
        for (var k = 0; k < Battle.UnitCount; k++)
            if (units[k * Battle.UnitSize + 1] != 0xFF)
                return true;
        return false;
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
    /// The game draws the list's first row without asking whether there is one: with no unit in the battle's turns it
    /// reads unit 0x1F's and closes (a fault at exe+0x21690A, a player on Nexus, 2026-12-24: a battle begun without its
    /// formation). Such a rebuild waits for a unit.
    /// </summary>
    [UnmanagedCallersOnly]
    private static void TurnOrder()
    {
        if (*_rebuild == -1 && !AnyInTurns(_units))
        {
            if (!_emptyNoted)
                _game.Log.Warn("turn order: no unit is in the battle's turns (every +1 is 0xFF): its list isn't drawn");
            _emptyNoted = true;
            return;
        }
        _emptyNoted = false;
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
            TurnOrderPairs.BeginBuild(*_acting, _units);
        }
        catch (Exception e)
        {
            Failed("the pairs' rows", e);
        }
        try
        {
            return BuildList(count, list);
        }
        finally
        {
            TurnOrderPairs.EndBuild(list, _units);
        }
    }

    private static byte BuildList(int* count, byte* list)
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
