using System.Runtime.InteropServices;

namespace IvaliceRemixed.Patches;

/// <summary>
/// ReMixed's preset formation groups (BATTLE 0x801606DC, called from EVENT/ATTACK.OUT 0x801C401C as the formation screen
/// opens): while var 0x1FF is set ("the leader is required", vanilla's), a formation's +9 names a group of five unit
/// ids in the table at 0x8016068C (16 groups; 0xFF none, 0 Ramza, roster slot 0). Each group's units on hand (a roster
/// unit whose sprite set or name id is the id, not away on an errand) are placed by the screen itself as it opens and
/// can't be taken off ("Justin is required for this battle.", 0x80160A70). Group 0 is Ramza alone, vanilla's rule; ReMixed's
/// new formations name others: 1 Ramza, Beowulf and Reis (Lionel's gate after Beowulf's camp, formations 0x1FE and
/// 0x1FF), 2 Bryn and Lorne, 3 Elias and Valmafra, 4 Agrias (side chapter 1-A), 5 and 6. Seen on the PS1
/// (2026-11-29): after the camp's answer 1 the gate opens with Ramza and Beowulf placed, after answer 3 (Ramza away)
/// with Beowulf and Reis. The remaster places and requires roster slot 0 alone, so in the port the player could leave
/// Beowulf or Reis out and the story's lines lost their speaker (dashboard bugs 62 and 63a). Installed with
/// <see cref="FormationStart"/> ("formation-split").
/// </summary>
/// <remarks>
/// The build writes the group table from ReMixed's BATTLE.BIN (<see cref="FileName"/>); only ReMixed's own formations
/// (those <see cref="RemixedScenarios"/> adds) carry a group at +9, the remaster's have vanilla's battle number there and
/// keep the remaster's rule. With var 0x1FF set and one of the battle's formations (var 0x35, and var 0x36 with two groups)
/// naming a group past 0, the formation's setup (<see cref="Prepare"/>) works out the roster slots required, and the
/// remaster's four tests of "var 0x1FF and roster slot 0" ask this instead (each a call to its variable read, 0x2332D8,
/// moved to a function here; without a group they answer as the remaster did):
/// <list type="bullet">
/// <item>The screen's opening (0x1EF0D8, state 3, 0x1EF168): it placed roster slot 0's list entry (+0x49C, 12 bytes an
/// entry, +0x724 of them) at the cursor (0x1F36A0 the list's selection, 0x1F3128 the placing, 0x1F3394 on to the next
/// free tile). <see cref="Open"/> places each required unit the same way, the second formation's in its own tiles.</item>
/// <item>Start (0x1EE890, 0x1EE979): 2, refused, while slot 0 wasn't among the units placed (+0x44, +0x40 of them).
/// <see cref="Missing"/> answers for every required unit; its test of slot 0's being placed is taken out.</item>
/// <item>Remove Unit (0x1F22D0, 0x1F2538) and placing another unit over one (0x1F3128, 0x1F3219): refused, with message
/// 0x74 + the slot (UI text 3117 for slot 0), when the unit there was slot 0. <see cref="Required"/> answers for the slot
/// there; the slot test is taken out and the message is 0x74 for every unit (the build words it "This unit is required
/// for this battle.").</item>
/// </list>
/// The list's marks on slot 0 (0x1F0FD0, 0x1F3858) and its group swap (0x1F5078) still read var 0x1FF as the remaster
/// does.
/// </remarks>
internal static unsafe class PresetGroups
{
    internal const string FileName = "remixed-preset-groups.bin";
    internal const int Groups = 16, GroupUnits = 5, FormationGroup = 9, LeaderRequired = 0x1FF;
    internal const int RosterSlots = 0x36, RosterSize = 600, RosterSprites = 0, RosterId = 1, RosterName = 0x230,
                       RosterErrand = 0x11E;
    /// <summary>The formation's places, its units placed (roster slots, −1 none; six with <see cref="SixPlaces"/>), its
    /// list (entries of 12 bytes, the roster slot first) and count, and the list's selection and the one before.</summary>
    internal const int Places = 0x40, Placed = 0x44, MostPlaced = 6, List = 0x49C, ListEntry = 12, ListCount = 0x724,
                       Selected = 0x730, SelectedBefore = 0x734;
    internal const int Tiles = 25, TileSize = 8;

    // 0x1EF161: the opening's test of var 0x1FF before it places roster slot 0 (r15 the formation).
    internal const string OpenTest =
        "40 8A F1 B9 FF 01 00 00 8B FB E8 ?? ?? ?? ?? 85 C0 74 6F 41 8B D5 4D 8D 87 9C 04 00 00";
    // 0x1EF1B5: its placing: the list's selection (0x1F36A0), the placing (0x1F3128), the next free tile (0x1F3394).
    internal const string OpenCalls =
        "41 89 87 34 07 00 00 E8 ?? ?? ?? ?? 33 D2 49 8B CF E8 ?? ?? ?? ?? 83 F8 01 40 0F 94 C6 75 13 49 8B CF BF 01 00 00 00 E8";
    // 0x1EE979: Start's test (dil: slot 0 placed).
    internal const string StartTest = "B9 FF 01 00 00 E8 ?? ?? ?? ?? 85 C0 74 0C 40 84 FF 75 07 B8 02 00 00 00";
    // 0x1F2533: Remove Unit's (r12d the slot there), then a sound and message 0x74 + the slot.
    internal const string RemoveTest =
        "45 0F B6 66 02 B9 FF 01 00 00 E8 ?? ?? ?? ?? 85 C0 74 30 45 85 E4 75 2B BA 2D 01 00 00 E8 ?? ?? ?? ?? 41 8D 54 24 74";
    // 0x1F3210: the placing's over a placed unit (ebp the slot there), then message 0x74 + the slot.
    internal const string SwapTest =
        "4D 85 F6 0F 84 ?? ?? ?? ?? B9 FF 01 00 00 E8 ?? ?? ?? ?? 85 C0 74 ?? 85 ED 75 ?? 8D 55 74";
    // 0x1F316A: the cursor's tile (level, y, x) and the unit on a tile (0x2607E4).
    internal const string CursorRead =
        "44 8B 05 ?? ?? ?? ?? 8B 15 ?? ?? ?? ?? 8B 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 41 83 CC FF 4C 8B F0";
    // 0x1EE83F: a group's count reads its formation's tiles (0x303408: 25 of 8 bytes, +0 1 for a place, +1 x, +2 y,
    // +3 bit 7 the level).
    internal const string TilesRead = "33 FF 8B CA E8 ?? ?? ?? ?? 8D 77 19 48 8D 58 02 80 7B FE 01";

    // 0x284FF4: the party list (0x284F6C) passes over a roster unit of sprite set 0x0F (Reis) while flag 0x2F7 is set:
    // cmp byte [rax], 0xF; jne; mov ecx, 0x2F7; call; test eax, eax; jne past the unit.
    internal const string ReisHidden = "80 38 0F 75 12 B9 F7 02 00 00 E8 ?? ?? ?? ?? 85 C0 0F 85";
    internal static nint ReisAt { get; private set; }

    private static byte[]? _groups;
    private static byte* _roster;
    private static Log? _log;
    private static delegate* unmanaged<nint, byte, byte> _select;
    private static delegate* unmanaged<nint, byte, long> _place;
    private static delegate* unmanaged<nint, long> _next;
    private static delegate* unmanaged<int, nint> _tiles;
    private static delegate* unmanaged<int, int, int, nint> _unitAt;
    private static int* _x, _y, _level;
    private static nint _formation;

    /// <summary>The battle's required units (roster slot, formation group), while its formation names a group.</summary>
    internal static readonly List<(int Slot, int Group)> Wanted = [];
    internal static bool Active { get; private set; }
    internal static nint OpenAt { get; private set; }
    internal static nint StartAt { get; private set; }
    internal static nint RemoveAt { get; private set; }
    internal static nint SwapAt { get; private set; }
    /// <summary>For the offline check: the game's functions this calls (0x1F36A0, 0x1F3128, 0x1F3394, 0x303408,
    /// 0x2607E4).</summary>
    internal static nint[] Calls => [(nint)_select, (nint)_place, (nint)_next, (nint)_tiles, (nint)_unitAt];

    public static void Install(Game game, byte* roster)
    {
        var file = Path.Combine(Path.GetDirectoryName(typeof(PresetGroups).Assembly.Location) ?? "", FileName);
        _groups = File.Exists(file) ? File.ReadAllBytes(file) : null;
        if (_groups != null && _groups.Length != Groups * GroupUnits)
            throw new InvalidDataException($"{FileName} isn't {Groups * GroupUnits} bytes");
        _log = game.Log;
        _roster = roster;
        var image = game.Image;
        var calls = image.FindUnique(OpenCalls);
        _select = (delegate* unmanaged<nint, byte, byte>)GameImage.Rip(calls + 7, 1, 5);
        _place = (delegate* unmanaged<nint, byte, long>)GameImage.Rip(calls + 17, 1, 5);
        _next = (delegate* unmanaged<nint, long>)GameImage.Rip(calls + 39, 1, 5);
        var cursor = image.FindUnique(CursorRead);
        _level = (int*)GameImage.Rip(cursor, 3, 7);
        _y = (int*)GameImage.Rip(cursor + 7, 2, 6);
        _x = (int*)GameImage.Rip(cursor + 13, 2, 6);
        _unitAt = (delegate* unmanaged<int, int, int, nint>)GameImage.Rip(cursor + 19, 1, 5);
        _tiles = (delegate* unmanaged<int, nint>)GameImage.Rip(image.FindUnique(TilesRead) + 4, 1, 5);

        var open = image.FindUnique(OpenTest) + 3;
        var start = image.FindUnique(StartTest);
        var remove = image.FindUnique(RemoveTest) + 5;
        var swap = image.FindUnique(SwapTest) + 9;
        // mov rcx, r15 (the formation); the read becomes Open.
        Redirect(open, [0x49, 0x8B, 0xCF, 0x90, 0x90], (nint)(delegate* unmanaged<nint, int>)&Open, 7);
        // The read becomes Missing; test dil, dil; jne (slot 0 placed) taken out.
        Redirect(start, null, (nint)(delegate* unmanaged<int, int>)&Missing);
        GameImage.WriteCode(start + 14, [0x90, 0x90, 0x90, 0x90, 0x90]);
        // mov ecx, r12d; the read becomes Required; test r12d, r12d; jne taken out; lea edx, [r12+0x74] → mov edx, 0x74.
        Redirect(remove, [0x44, 0x89, 0xE1, 0x90, 0x90], (nint)(delegate* unmanaged<int, int>)&Required);
        GameImage.WriteCode(remove + 14, [0x90, 0x90, 0x90, 0x90, 0x90]);
        GameImage.WriteCode(remove + 29, [0xBA, 0x74, 0, 0, 0]);
        // mov ecx, ebp; the read becomes Required; test ebp, ebp; jne; lea edx, [rbp+0x74] → mov edx, 0x74; nop; nop.
        Redirect(swap, [0x89, 0xE9, 0x90, 0x90, 0x90], (nint)(delegate* unmanaged<int, int>)&Required);
        GameImage.WriteCode(swap + 14, [0xBA, 0x74, 0, 0, 0, 0x90, 0x90]);
        (OpenAt, StartAt, RemoveAt, SwapAt) = (open, start, remove, swap);
        // ReMixed's camp by Lionel (its 0x09C) sets flag 0x2F7 after every answer, and the remaster's party list then
        // hid Reis from every list, the formation's too (Lionel's gate after answer 3: "Reis is missing", a tester on
        // 0.9.54; seen on the laptop 2026-11-29, five listed of six). The PS1 lists her (its gate formation places her),
        // so the list's test of the flag is taken out (jne → six nops).
        ReisAt = image.FindUnique(ReisHidden) + 17;
        GameImage.WriteCode(ReisAt, [0x90, 0x90, 0x90, 0x90, 0x90, 0x90]);
        _log.Info($"preset groups: {(_groups == null ? "no table (" + FileName + " missing)" : $"{Groups} groups")}, "
                  + "placed and required on a formation of ReMixed's that names one");
    }

    /// <summary>At <paramref name="at"/> (mov ecx, 0x1FF; the call to the variable read <paramref name="call"/> bytes
    /// on): <paramref name="load"/> in place of the mov (5 bytes; null keeps it), and the call to
    /// <paramref name="target"/> through a jump beside it.</summary>
    private static void Redirect(nint at, byte[]? load, nint target, int call = 5)
    {
        if (*(byte*)at != 0xB9 || *(byte*)(at + call) != 0xE8)
            throw new InvalidDataException("a formation test of var 0x1FF isn't laid out as this DLL expects");
        var jump = GameImage.AllocateCodeNear(at, 16);
        jump[0] = 0x48;
        jump[1] = 0xB8;                                            // mov rax, target
        *(long*)(jump + 2) = target;
        jump[10] = 0xFF;
        jump[11] = 0xE0;                                           // jmp rax
        if (load != null)
            GameImage.WriteCode(at, load);
        var code = new byte[5];
        code[0] = 0xE8;
        BitConverter.GetBytes(checked((int)((nint)jump - (at + call + 5)))).CopyTo(code, 1);
        GameImage.WriteCode(at + call, code);
    }

    /// <summary>A formation's group: ReMixed's own formations carry it at +9; any other is the remaster's (vanilla's
    /// battle number there), group 0.</summary>
    internal static int GroupOf(int formation)
    {
        if (formation <= 0 || formation >= RemixedScenarios.FormationCount || RemixedScenarios.Formations == null
            || !RemixedScenarios.AddedFormations.Contains(formation))
            return 0;
        return RemixedScenarios.Formations[formation * RemixedScenarios.FormationSize + FormationGroup];
    }

    /// <summary>Group <paramref name="group"/>'s units on hand in <paramref name="roster"/>, as ReMixed's 0x801606DC finds
    /// them: id 0 is roster slot 0, any other the first roster unit whose sprite set or name id is the id (0x80059F94);
    /// a unit away on an errand isn't asked for. 0xFF entries and groups past the table name none.</summary>
    internal static void Resolve(ReadOnlySpan<byte> groups, int group, int formationGroup, byte* roster,
                                 List<(int Slot, int Group)> into)
    {
        if (group < 0 || group >= Groups || groups.Length < Groups * GroupUnits)
            return;
        foreach (var id in groups.Slice(group * GroupUnits, GroupUnits))
        {
            if (id == 0xFF)
                continue;
            var slot = -1;
            if (id == 0)
                slot = roster[RosterId] == 0xFF ? -1 : 0;
            else
                for (var s = 0; s < RosterSlots && slot < 0; s++)
                {
                    var unit = roster + s * RosterSize;
                    if (unit[RosterId] != 0xFF && (unit[RosterSprites] == id || *(ushort*)(unit + RosterName) == id))
                        slot = s;
                }
            if (slot >= 0 && roster[slot * RosterSize + RosterErrand] == 0 && !into.Exists(w => w.Slot == slot))
                into.Add((slot, formationGroup));
        }
    }

    /// <summary>The formation's setup (<see cref="FormationStart"/>'s hook, before the game's): whether its battle names
    /// a group, and the units it asks for. Returns whether it does (then the remaster's slot-0 rule is left alone).</summary>
    internal static bool Prepare(nint formation)
    {
        _formation = formation;
        Wanted.Clear();
        Active = false;
        if (_groups == null || _roster == null || Nemesis.GetVariable == null)
            return false;
        var scenario = Nemesis.GetVariable(0x27);
        var twoGroups = Nemesis.GetVariable(0x34) == 2;
        int first, second;
        if (scenario == 0x375 && RemixedScenarios.MenuBattles.TryGetValue(scenario, out var battle))
        {
            // Dangerous Criminals opens formation after its scene. The native handoff can clear the scene's
            // leader flag before formation setup, so use the required group from its prepared battle record.
            first = GroupOf(battle.First);
            second = 0;
            twoGroups = false;
        }
        else
        {
            if (Nemesis.GetVariable(LeaderRequired) == 0)
                return false;
            first = GroupOf(Nemesis.GetVariable(0x35));
            second = twoGroups ? GroupOf(Nemesis.GetVariable(0x36)) : 0;
        }
        if (first == 0 && second == 0)
            return false;
        Active = true;
        Resolve(_groups, first, 0, _roster, Wanted);
        if (twoGroups)
            Resolve(_groups, second, 1, _roster, Wanted);
        _log?.Info($"formation: preset groups {first}" + (twoGroups ? $" and {second}" : "")
                   + $", required: {(Wanted.Count == 0 ? "none" : string.Join(", ", Wanted.Select(w => $"roster slot {w.Slot}")))}");
        return true;
    }

    /// <summary>Whether roster slot <paramref name="slot"/> is among the formation's units placed.</summary>
    internal static bool IsPlaced(nint formation, int slot)
    {
        var places = Math.Min(*(int*)(formation + Places), MostPlaced);
        for (var k = 0; k < places; k++)
            if (*(int*)(formation + Placed + 4 * k) == slot)
                return true;
        return false;
    }

    /// <summary>The first place of formation group <paramref name="group"/> with no unit on it, made the cursor's.</summary>
    private static bool FreeTile(int group)
    {
        var tiles = _tiles(group);
        if (tiles == 0)
            return false;
        for (var k = 0; k < Tiles; k++)
        {
            var tile = (byte*)tiles + k * TileSize;
            if (tile[0] != 1)
                continue;
            var (x, y, level) = (tile[1], tile[2], tile[3] >> 7);
            if (_unitAt(x, y, level) != 0)
                continue;
            (*_x, *_y, *_level) = (x, y, level);
            return true;
        }
        return false;
    }

    /// <summary>The opening's test (0x1EF168, rcx the formation): with a group, places its units and answers 0, so the
    /// remaster's own placing of slot 0 is passed over; otherwise var 0x1FF, as before.</summary>
    [UnmanagedCallersOnly]
    private static int Open(nint formation)
    {
        try
        {
            if (!Active)
                return Nemesis.GetVariable(LeaderRequired);
            var listed = *(int*)(formation + ListCount);
            _log?.Info($"formation: opening, {Wanted.Count} required unit(s), {listed} listed");
            foreach (var (slot, group) in Wanted)
            {
                if (IsPlaced(formation, slot))
                    continue;
                var entry = -1;
                for (var k = 0; k < listed && entry < 0; k++)
                    if (*(int*)(formation + List + k * ListEntry) == slot)
                        entry = k;
                if (entry < 0)
                {
                    _log?.Info($"formation: roster slot {slot} isn't in the list, not placed");
                    continue;
                }
                _log?.Info($"formation: roster slot {slot} is list entry {entry}, looking for a place");
                if (!FreeTile(group))
                {
                    _log?.Info($"formation: no free place in group {group + 1} for roster slot {slot}");
                    continue;
                }
                var before = *(int*)(formation + Selected);
                *(int*)(formation + Selected) = entry;
                *(int*)(formation + SelectedBefore) = before;
                _log?.Info($"formation: a place at {*_x},{*_y} level {*_level}, selecting entry {entry}");
                _select(formation, 0);
                _log?.Info("formation: selected, placing");
                var placed = (int)_place(formation, 0);
                _log?.Info($"formation: required roster slot {slot} placed in group {group + 1} at {*_x},{*_y} level {*_level}"
                           + (placed == 1 ? "" : $": NOT (the placing answered {placed})"));
                if (placed == 1)
                    _next(formation);
            }
        }
        catch (Exception e)
        {
            _log?.Error($"formation: placing the preset group: {e.Message}");
        }
        return 0;
    }

    /// <summary>Start's test (0x1EE979): non-zero refuses (2). With a group, while a required unit isn't placed;
    /// otherwise while var 0x1FF is set and slot 0 isn't, as the remaster's.</summary>
    [UnmanagedCallersOnly]
    private static int Missing(int variable)
    {
        try
        {
            if (Active)
            {
                foreach (var (slot, _) in Wanted)
                    if (!IsPlaced(_formation, slot))
                    {
                        _log?.Info($"formation: Start refused, roster slot {slot} is required");
                        return 1;
                    }
                return 0;
            }
            return _formation != 0 && Nemesis.GetVariable(variable) != 0 && !IsPlaced(_formation, 0) ? 1 : 0;
        }
        catch (Exception e)
        {
            _log?.Error($"formation: the required units' test: {e.Message}");
            return 0;
        }
    }

    /// <summary>Remove Unit's and the placing's test (ecx the slot of the unit there, −1 none): non-zero refuses with
    /// message 0x74.</summary>
    [UnmanagedCallersOnly]
    private static int Required(int slot)
    {
        if (Active)
        {
            var required = Wanted.Exists(w => w.Slot == slot);
            if (required)
                _log?.Info($"formation: roster slot {slot} is required, not taken off");
            return required ? 1 : 0;
        }
        return slot == 0 && Nemesis.GetVariable != null && Nemesis.GetVariable(LeaderRequired) != 0 ? 1 : 0;
    }
}
