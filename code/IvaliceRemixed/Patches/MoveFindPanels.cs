using System.Runtime.InteropServices;

namespace IvaliceRemixed.Patches;

/// <summary>
/// ReMixed's Move-Find panels (BATTLE.BIN 0x8015C300; docs/analysis/battle-80158000.md §7), the display half of its
/// Move-Find rework (<see cref="MoveFind"/> is the finding): while the unit whose turn it is has Move-Find Item, the
/// map's hidden-item panels inside the move range it shows are drawn yellow where an item is left, and magenta (here
/// red) where only a trap is. In every battle, whether Reveal Treasures was paid for or not: ReMixed's code never reads the paid
/// flags. Asked 2026-12-03 (a tester in Midlight's Deep: "In ReMixed PSX, once you pay, you ALWAYS see the yellow
/// squares where treasure is"; the only squares ReMixed's battles draw are these). Installed with "move-find".
/// </summary>
/// <remarks>
/// <para>ReMixed (read in BATTLE.BIN and seen in the PS1 emulator, 2026-12-03): the range panels' colour build
/// (0x800EAE6C, 0x800EB094, 0x800EC8C4, 0x800ECA64, run once as a range is built: the mode word 0x800F6870 goes 1, then
/// 0xA) calls 0x8015C300 for each tile. On one of the battle's four panels (0x80193910, 4 bytes each), with the acting
/// unit (the first with +0x186 set, 0x80181114) holding Move-Find Item (+0x95 &amp; 1), it gives the tile (R, G, B)
/// 0x60, 0x60, 0x20, yellow, or 0x60, 0x20, 0x60, magenta, in place of the range's blue 0x20, 0x28, 0x60, by the
/// battle's bits (0x8015C0FF: a panel's rare item taken in the low nibble, its common one in the high) and the panel's
/// flags (0x20 no item; 0x10 no trap, else the low nibble its traps): with something left, magenta for a panel with no
/// item, else yellow; with both taken, magenta while it has a trap, else the range's blue. The tiles drawn are those
/// with byte 5 &amp; 0x20: the move range.</para>
/// <para>Here: the remaster keeps the tiles as the PS1 does (.data 0xD8DCB0, 8 bytes each; byte 5 &amp; 0x20 the move
/// range worked out, which 0x27B7F0 sets while the range's kind, the GameUIManager's +0x1988, is 0xF), and its tile
/// colours are panel kinds in the BattleMapPanelController (<see cref="RevealTreasures"/>' remarks). After each frame of
/// the controller (0xD94F8, rcx the controller: the cursor's panel and the range previews, run by the battle's UI loop
/// 0x210AF0) a hidden-item panel inside the drawn range gets <see cref="ItemKind"/> or <see cref="TrapKind"/> while the
/// acting unit (0x2607C0: the sprite of the unit whose turn it is, its battle unit at +0x148) has Move-Find Item (+0x9E
/// &amp; 1), and loses it when that no longer holds. A mark is set again whenever the game has cleared it (its range
/// previews clear their kinds map-wide as the cursor moves), and one the game had set already is left to the game.</para>
/// <para>The range drawn: byte 5's bit outlasts the range (it's cleared only as the next move range is worked out), so
/// a tile counts while the game's kind for the unit's own range is on it too: 0x203B80 sets it from byte 5 as Move
/// opens (state 13), 0xD94F8 as the cursor in the free view (state 0) rests on the unit, and both clear it as the range
/// goes. That kind is 2 (blue), or 3 (red) with +0x1EE &amp; 0x10, or 4 (yellow) with +0x1F8 &amp; 1; other units'
/// previews are kinds 6-8 and get no marks, as on the PS1, where only the acting unit's range has them. ReMixed's
/// magenta has no panel in the remaster (0x255AB0 turns kinds 0-4 and 6-14 into its panel styles: 2 blue, 3 red, 4
/// yellow, 6-8 outlines, 9 a green outline, 10 orange, 11 green, 12 blue, 13 the target's, 14 white; 5 and 15 on draw
/// nothing), so a panel with only a trap is red. In ReMixed's data that's map 116's four panels, and the 51 with an
/// item and a trap once both their items are taken in the battle.</para>
/// </remarks>
internal static unsafe class MoveFindPanels
{
    // 0xD94F8: the panel controller's frame (rcx the controller); +0x37 reads the battle UI's state.
    internal const string ControllerFrame =
        "48 89 5C 24 08 55 56 57 41 54 41 55 41 56 41 57 48 83 EC 20 45 33 FF 48 8B F9 44 39 3D ?? ?? ?? ?? 0F 84 ?? ?? ?? ?? " +
        "44 39 3D ?? ?? ?? ?? 41 8B F7 8B 81 24 18 00 00 44 8B 05";
    // The unit info's call of 0x2607C0 (the acting unit's sprite): call; mov r12d, 0x12; ...; cmp dword [state], 0x19.
    internal const string ActingCall =
        "41 BC 12 00 00 00 48 3B E8 75 ?? F6 85 54 01 00 00 08 75 ?? 83 3D ?? ?? ?? ?? 19";
    // 0x2607C0 itself: the sprites' list, each one's id (+8) against the acting unit's.
    internal const string ActingGetter = "48 8B 0D ?? ?? ?? ?? EB 0F 0F B6 41 08 3B 05";

    internal const int RangeByte = 5, RangeBit = 0x20, MoveFindByte = Battle.UnitMovement + 2, MoveFindBit = 0x01;
    internal const int SpriteUnit = 0x148, KindRecords = 0x18, KindRecordBytes = 0xC, NoTrap = 0x10, Traps = 0x0F;
    internal const int Tiles = 0x200, MaxLogs = 24;
    // The acting unit's move range is drawn in kind 2 (blue), 3 (red) with +0x1EE & 0x10, or 4 (yellow) with +0x1F8 & 1.
    internal const int RangeKind = 2, RedRangeByte = 0x1EE, RedRangeBit = 0x10, YellowRangeByte = 0x1F8, YellowRangeBit = 1;
    /// <summary>The panel kinds the marks are drawn in: yellow (<see cref="RevealTreasures.MarkKind"/>) for an item and
    /// red for only a trap (the remaster's panels have no magenta: 0x255AB0 draws kinds 0-4 and 6-14, red the
    /// nearest).</summary>
    internal static int ItemKind = RevealTreasures.MarkKind, TrapKind = 3;

    /// <summary>What a panel's tile shows in the move range: nothing more than the range, an item, or only a trap.</summary>
    internal enum Mark { None, Item, Trap }

    private static Game _game = null!;
    private static delegate* unmanaged<nint, void> _frame;
    private static delegate* unmanaged<nint, int, byte, int, void> _setKind;
    private static delegate* unmanaged<nint> _acting;
    private static int* _state;
    private static int _failed, _logs;
    private static nint _controller;
    // Each panel's mark as set (its tile, or -1; its kind; whether this set it, not the game).
    private static readonly int[] MarkedTile = [-1, -1, -1, -1], MarkedKind = new int[MoveFind.Panels];
    private static readonly bool[] Owned = new bool[MoveFind.Panels];
    private static readonly int[] WantedTile = new int[MoveFind.Panels], WantedKind = new int[MoveFind.Panels];
    private static (int Item, int Trap)? _kinds; // the harness's kinds, for the next frame

    public static void Install(Game game)
    {
        _game = game;
        var image = game.Image;
        _setKind = (delegate* unmanaged<nint, int, byte, int, void>)image.FindUnique(RevealTreasures.SetKind);
        var frame = image.FindUnique(ControllerFrame);
        _state = (int*)GameImage.Rip(frame + 0x37, 3, 7);
        var getter = GameImage.Rip(image.FindUnique(ActingCall) - 5, 1, 5);
        GameImage.Calls(getter, ActingGetter, "the acting unit's sprite");
        _acting = (delegate* unmanaged<nint>)getter;
        _frame = (delegate* unmanaged<nint, void>)game.Hooks.Hook(
            frame, (nint)(delegate* unmanaged<nint, void>)&OnFrame, "the battle panels' frame (Move-Find panels)");
        BattleEvents.OnStart(game, "the Move-Find panels' marks", Forget);
        game.Log.Info($"move-find panels: hidden items in a Move-Find unit's move range in kinds {ItemKind} (an item) " +
                      $"and {TrapKind} (a trap)");
    }

    /// <summary>ReMixed's colour for a hidden-item panel's tile in the range (0x8015C300): with something left
    /// (<paramref name="left"/>), magenta for a panel with no item, else yellow; with both its items taken, magenta while
    /// it has a trap (no 0x10, a trap bit in the low nibble), else nothing but the range.</summary>
    internal static Mark MarkFor(byte flags, bool left) =>
        left ? (flags & MoveFind.NoItem) != 0 ? Mark.Trap : Mark.Item
             : (flags & NoTrap) == 0 && (flags & Traps) != 0 ? Mark.Trap : Mark.None;

    /// <summary>The panel kind a mark is drawn in, 0 for none.</summary>
    internal static int KindOf(Mark mark) => mark switch { Mark.Item => ItemKind, Mark.Trap => TrapKind, _ => 0 };

    /// <summary>A panel's tile index (level × 256 + y × width + x) from its record, or -1 off the map.</summary>
    internal static int TileOf(byte* record, int width, int height)
    {
        int x = record[0] >> 4, y = record[0] & 0xF, level = record[1] >> 7;
        if (x >= width || y >= height)
            return -1;
        var tile = level * 256 + y * width + x;
        return tile < Tiles ? tile : -1;
    }

    /// <summary>Whether a kind is set on a tile in the controller (its record's first dword, a bit a kind).</summary>
    internal static bool IsOn(nint controller, int kind, int tile) =>
        (*(uint*)(controller + KindRecords + tile * KindRecordBytes + (kind >> 5) * 4) >> (kind & 31) & 1) != 0;

    /// <summary>The battle unit of the unit whose turn it is, or null.</summary>
    private static byte* ActingUnit()
    {
        var sprite = _acting();
        return sprite == 0 ? null : *(byte**)(sprite + SpriteUnit);
    }

    /// <summary>The kind the game draws a unit's own move range in (0x203B80 as the range opens, 0xD94F8's preview of
    /// the acting unit): red with +0x1EE &amp; 0x10, else yellow with +0x1F8 &amp; 1, else blue.</summary>
    internal static int RangeKindOf(byte* unit) =>
        (unit[RedRangeByte] & RedRangeBit) != 0 ? 3 : (unit[YellowRangeByte] & YellowRangeBit) != 0 ? 4 : RangeKind;

    [UnmanagedCallersOnly]
    private static void OnFrame(nint controller)
    {
        _frame(controller);
        try
        {
            Update(controller);
        }
        catch (Exception e)
        {
            if (Interlocked.Increment(ref _failed) <= 3)
                _game.Log.Error($"move-find panels: {e.Message}");
        }
    }

    /// <summary>The marks as they should be this frame (<see cref="WantedTile"/>, <see cref="WantedKind"/>: each panel's
    /// tile and kind, -1 and 0 for none). A tile is in the range shown while it has byte 5's range bit (the range last
    /// worked out, which stays after it closes) and the game's kind for the unit's range is on it (what's drawn).</summary>
    private static void Want(nint controller)
    {
        for (var k = 0; k < MoveFind.Panels; k++)
            (WantedTile[k], WantedKind[k]) = (-1, 0);
        var unit = MoveFind.Records == null ? null : ActingUnit();
        if (unit == null || (unit[MoveFindByte] & MoveFindBit) == 0)
            return;
        MoveFind.Map(); // the battle's bits for this map, read at their first use
        var range = RangeKindOf(unit);
        for (var k = 0; k < MoveFind.Panels; k++)
        {
            var record = MoveFind.Records + k * MoveFind.PanelSize;
            var tile = _game.Map.TileAt(record[0] >> 4, record[0] & 0xF, record[1] >> 7);
            var index = TileOf(record, _game.Map.Width, _game.Map.Height);
            if (tile == null || index < 0 || (tile[RangeByte] & RangeBit) == 0 || !InRange(controller, range, k, index))
                continue;
            var kind = KindOf(MarkFor(record[1], MoveFind.Left(k)));
            if (kind != 0)
                (WantedTile[k], WantedKind[k]) = (index, kind);
        }
    }

    /// <summary>Whether the game draws the unit's range (<paramref name="range"/>'s kind) on a panel's tile, not
    /// counting this panel's own mark when it's in that kind.</summary>
    private static bool InRange(nint controller, int range, int panel, int tile) =>
        IsOn(controller, range, tile) &&
        !(Owned[panel] && MarkedTile[panel] == tile && MarkedKind[panel] == range);

    /// <summary>Sets the marks wanted this frame and takes off those no longer wanted (only the ones this set).</summary>
    private static void Update(nint controller)
    {
        _controller = controller;
        if (_kinds is var (item, trap))
        {
            _kinds = null;
            TakeOff(controller);
            (ItemKind, TrapKind) = (item, trap);
        }
        Want(controller);
        var changed = false;
        for (var k = 0; k < MoveFind.Panels; k++)
        {
            int tile = WantedTile[k], kind = WantedKind[k];
            if (MarkedTile[k] >= 0 && (MarkedTile[k] != tile || MarkedKind[k] != kind))
            {
                if (Owned[k] && IsOn(controller, MarkedKind[k], MarkedTile[k]))
                    _setKind(controller, MarkedKind[k], 0, MarkedTile[k]);
                (MarkedTile[k], Owned[k], changed) = (-1, false, true);
            }
            if (tile < 0)
                continue;
            if (MarkedTile[k] < 0)
            {
                (MarkedTile[k], MarkedKind[k], changed) = (tile, kind, true);
                Owned[k] = !IsOn(controller, kind, tile); // the game's own mark there stays the game's
            }
            if (Owned[k] && !IsOn(controller, kind, tile))
                _setKind(controller, kind, 1, tile);
        }
        if (changed && _logs++ < MaxLogs)
            _game.Log.Info($"move-find panels: {Describe()} (battle UI state {*_state})");
    }

    /// <summary>Takes off the marks this set.</summary>
    private static void TakeOff(nint controller)
    {
        for (var k = 0; k < MoveFind.Panels; k++)
            if (MarkedTile[k] >= 0)
            {
                if (Owned[k] && IsOn(controller, MarkedKind[k], MarkedTile[k]))
                    _setKind(controller, MarkedKind[k], 0, MarkedTile[k]);
                (MarkedTile[k], Owned[k]) = (-1, false);
            }
    }

    /// <summary>The marks as the log and the harness give them: each panel's tile and colour, or "none".</summary>
    private static string Describe()
    {
        var marks = new List<string>();
        for (var k = 0; k < MoveFind.Panels; k++)
            if (MarkedTile[k] >= 0)
                marks.Add($"panel {k} at tile {MarkedTile[k]} {(MarkedKind[k] == ItemKind ? "yellow" : "red")}" +
                          $" (kind {MarkedKind[k]})");
        return marks.Count == 0 ? "none" : string.Join(", ", marks);
    }

    /// <summary>For the harness: one letter a panel, Y yellow (an item), R red (only a trap), - none (`movefind`).</summary>
    internal static string Letters() => string.Concat(Enumerable.Range(0, MoveFind.Panels).Select(k =>
        MarkedTile[k] < 0 ? '-' : MarkedKind[k] == ItemKind ? 'Y' : 'R'));

    /// <summary>
    /// For the harness (<c>movefind near</c>, with the unit's move range open): the battle's four panels moved onto the
    /// nearest tiles of the range drawn around the acting unit, so a test sees all four in it: panels 0-2 keep their
    /// items, panel 3 has none and a trap (red). The finding goes by the same records, so it finds them there too.
    /// </summary>
    internal static string Near()
    {
        var unit = ActingUnit();
        var controller = _controller;
        if (unit == null || MoveFind.Records == null || controller == 0)
            return "error: no acting unit, panels or panel controller";
        MoveFind.Map();
        int x = unit[Battle.UnitX], y = unit[Battle.UnitY], range = RangeKindOf(unit);
        int width = _game.Map.Width, height = _game.Map.Height;
        var placed = new List<string>();
        var k = 0;
        for (var distance = 1; distance <= 8 && k < MoveFind.Panels; distance++)
            for (var dx = -distance; dx <= distance && k < MoveFind.Panels; dx++)
                foreach (var dy in new[] { distance - Math.Abs(dx), Math.Abs(dx) - distance }.Distinct())
                    for (var level = 0; level < 2 && k < MoveFind.Panels; level++)
                    {
                        int px = x + dx, py = y + dy, index = level * 256 + py * width + px;
                        if (px < 0 || py < 0 || px >= width || py >= height || index >= Tiles)
                            continue;
                        var tile = _game.Map.TileAt(px, py, level);
                        if (tile == null || (tile[RangeByte] & RangeBit) == 0 || !IsOn(controller, range, index))
                            continue;
                        var record = MoveFind.Records + k * MoveFind.PanelSize;
                        record[0] = (byte)(px << 4 | py);
                        record[1] = (byte)(level << 7 | (k == MoveFind.Panels - 1 ? MoveFind.NoItem | 0x01 : NoTrap));
                        placed.Add($"panel {k} at {px},{py} level {level}");
                        k++;
                    }
        return k == 0 ? "error: no tile of the move range drawn (open Move first)"
            : $"move-find panels moved into the range around the unit at {x},{y}: {string.Join(", ", placed)}";
    }

    /// <summary>For the harness (<c>movefind tiles</c>): the battle UI's state, how many tiles have byte 5's range bit, how
    /// many each panel kind is on, and each panel's tile with its byte 5 and kinds.</summary>
    internal static string TileKinds()
    {
        var controller = _controller;
        if (controller == 0 || MoveFind.Records == null)
            return "error: no panel controller seen yet";
        int width = _game.Map.Width, height = _game.Map.Height, ranged = 0;
        var counts = new int[32];
        for (var level = 0; level < 2; level++)
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var tile = _game.Map.TileAt(x, y, level);
                    var index = level * 256 + y * width + x;
                    if (tile == null || index >= Tiles)
                        continue;
                    if ((tile[RangeByte] & RangeBit) != 0)
                        ranged++;
                    var mask = *(uint*)(controller + KindRecords + index * KindRecordBytes);
                    for (var kind = 0; kind < 32; kind++)
                        if ((mask >> kind & 1) != 0)
                            counts[kind]++;
                }
        var kinds = string.Join(" ", Enumerable.Range(0, 32).Where(k => counts[k] > 0).Select(k => $"{k}:{counts[k]}"));
        var panels = new List<string>();
        for (var k = 0; k < MoveFind.Panels; k++)
        {
            var record = MoveFind.Records + k * MoveFind.PanelSize;
            var index = TileOf(record, width, height);
            var tile = _game.Map.TileAt(record[0] >> 4, record[0] & 0xF, record[1] >> 7);
            panels.Add(index < 0 || tile == null ? $"p{k} off" :
                $"p{k} t{index} b5 {tile[RangeByte]:X2} kinds {*(uint*)(controller + KindRecords + index * KindRecordBytes):X}");
        }
        return $"state {*_state} range bit on {ranged} tiles; kinds {kinds}; {string.Join(", ", panels)}";
    }

    /// <summary>For the harness (<c>movefind kinds ITEM TRAP</c>): the kinds the marks are drawn in, to compare them
    /// (taken up by the next frame, on the game's thread).</summary>
    internal static string SetKinds(int item, int trap)
    {
        _kinds = (item, trap);
        return $"move-find panels: items in kind {item}, traps in kind {trap} from the next frame";
    }

    /// <summary>A new battle: the game has cleared every kind, so the marks are only forgotten.</summary>
    private static void Forget()
    {
        for (var k = 0; k < MoveFind.Panels; k++)
            (MarkedTile[k], Owned[k]) = (-1, false);
        (_logs, _controller) = (0, 0);
    }
}
