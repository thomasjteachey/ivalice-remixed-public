using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace IvaliceRemixed.Patches;

/// <summary>
/// ReMixed's own quests marked on the world map in a colour of their own (a tester's idea, 2026-11-28: "a map marker
/// similar to the main story and sidequests ... in a different color"). The remaster marks a place with its side
/// quest's pin (the place's "Quest" part: the texture part PinQuest, blue) or its story's diamond ("Next", PinNext:
/// gold); the PS1's map, ReMixed's too, marks none. So a place where one of ReMixed's own quests can start now (one of
/// its world-map starts outside its own stories, the build's list, whose checks all hold) gets the remaster's pin,
/// coloured green; and while one of ReMixed's own stories runs (1-A, the Algus campaign), the objective's diamond
/// WorldRoads puts on that story's place is green too. Where the remaster has a marker of its own on the place, its
/// marker stays as it is.
/// </summary>
/// <remarks>
/// Read in the exe (2026-11-28). Each place's marker is set by 0x15AE14 (rcx the map screen, rdx a 16-byte record: +0
/// the marker's kind, 1 the side quest's, 2 the next stop's, 3 the story's, 0 none; +4 an errand's state; +8 the place
/// shown; +9 its Loop played; r8d the place), from each place's set-up 0x340FD0 (as the map starts, and as it comes back
/// from its menu or a town: 0x33EC0C, 0x2B340C, 0x2D50E4, ...) and two more. It keeps the record at the screen's +0x9C8
/// + 16 x the place, and plays Show or Hide on the place's parts by their names (0x15CC3C: 1 "Quest", 2 "MidwayPoint", 3
/// "Next") in the place's part tree (the screen's +0x208 + 0x18 x the place; worldmap_map_all.uib). A part is found by
/// 0x4091AC (rcx the place's tree, rdx {the name, its hash}: with the hash 0 the names are compared). Every UI node has
/// its colour at +0x64 (RGBA, each byte a fraction of 255) and a rate at +0x68 (RGBA, each a percentage), which the
/// animations multiply theirs into (0x400840); the drawing multiplies a node's into its parts'. Green is a colour both
/// the blue pin and the gold diamond take by those multipliers (red takes the pin's blue out, which leaves it dark).
/// <para>Seen on the laptop (2026-11-28, tests/quick/quest-markers.txt): the part's own root in green turns the whole pin
/// green, its glow too; the part's node in the place's tree works as well; every node of the part loses the glow's own
/// colour (FFFFED41), so the root it is. The Loop animation leaves the colour alone.</para>
/// </remarks>
internal static unsafe class QuestMarkers
{
    // 0x15AE14: mov [rsp+8], rbx; mov [rsp+0x18], r8d; push rbp, rsi, rdi, r12-r15; mov rbp, rsp; sub rsp, 0x70;
    // movsxd rbx, r8d; mov r13, rdx; mov r14, rcx; cmp ebx, 0x2F.
    internal const string MarkerPattern =
        "48 89 5C 24 08 44 89 44 24 18 55 56 57 41 54 41 55 41 56 41 57 48 8B EC 48 83 EC 70 49 63 D8 4C 8B EA 4C 8B F1 83 FB 2F";
    // 0x4091AC: sub rsp, 0x28; mov r10, rcx; add rcx, 0x110; call (the tree's node by name); test rax, rax; je; cmp
    // dword [rax+0x34], 0xC.
    internal const string PartPattern =
        "48 83 EC 28 4C 8B D1 48 81 C1 10 01 00 00 E8 ?? ?? ?? ?? 48 85 C0 74 48 83 78 34 0C";

    /// <summary>The marker record's fields and kinds; the places' trees on the map screen; a node's colour.</summary>
    internal const int Kind = 0, Shown = 8, Looped = 9, SideQuest = 1, Story = 3, Places = 0x30;
    internal const int PlaceTrees = 0x208, PlaceTreeSize = 0x18, Colour = 0x64;

    /// <summary>The checks the build writes: equal, at least, at most, the character in the roster.</summary>
    internal const int Equal = 1, AtLeast = 2, AtMost = 3, InRoster = 4;

    /// <summary>The colour of ReMixed's own markers (R, G, B, A at the node's +0x64).</summary>
    internal static uint Green = 0xFF66FF59;

    internal record Quest(int Place, int Event, (int Kind, int Variable, int Value)[] Checks);

    internal static Quest[] Quests = [];
    internal static nint MarkerAt, PartAt;

    /// <summary>A test's switch (the harness's "markers off"): no place gets ReMixed's marker and none is coloured.</summary>
    internal static volatile bool Off;

    private static Log _log = null!;
    private static byte* _roster;
    private static delegate* unmanaged<nint, byte*, int, void> _marker;
    private static delegate* unmanaged<nint, nint*, nint> _part;
    private static readonly nint QuestName = Name("Quest"), StoryName = Name("Next");
    /// <summary>What each place is marked with now (a quest's event, or -1 for 1-A's green diamond), for the log: a
    /// line each time a place takes a mark it hadn't.</summary>
    private static readonly Dictionary<int, int> Marked = [];
    private static int _failed;
    private static nint _map;

    public static string Install(Game game, JsonElement quests)
    {
        _log = game.Log;
        Quests = [.. quests.EnumerateArray().Select(q => new Quest(q.GetProperty("place").GetInt32(),
            q.GetProperty("event").GetInt32(),
            [.. q.GetProperty("checks").EnumerateArray().Select(c => (c[0].GetInt32(), c[1].GetInt32(), c[2].GetInt32()))]))];
        if (Nemesis.GetVariable == null)
            Nemesis.FindVariables(game.Image);
        _roster = game.Units.Roster;
        MarkerAt = game.Image.FindUnique(MarkerPattern);
        PartAt = game.Image.FindUnique(PartPattern);
        _part = (delegate* unmanaged<nint, nint*, nint>)PartAt;
        _marker = (delegate* unmanaged<nint, byte*, int, void>)game.Hooks.Hook(
            MarkerAt, (nint)(delegate* unmanaged<nint, byte*, int, void>)&Marker, "a world-map place's marker");
        return $"ReMixed's own quests marked on the world map in green ({Quests.Length} starts: "
               + string.Join(", ", Quests.Select(q => $"0x{q.Event:X} at {q.Place}")) + ")";
    }

    private static nint Name(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text + "\0");
        var at = (nint)System.Runtime.InteropServices.NativeMemory.Alloc((nuint)bytes.Length);
        bytes.CopyTo(new Span<byte>((void*)at, bytes.Length));
        return at;
    }

    /// <summary>Whether the check holds, as the remaster's world-map program works it out (0x344068 and on).</summary>
    internal static bool Holds((int Kind, int Variable, int Value) check, Func<int, int> variable, Func<int, bool> inRoster) =>
        check.Kind switch
        {
            Equal => variable(check.Variable) == check.Value,
            AtLeast => variable(check.Variable) >= check.Value,
            AtMost => variable(check.Variable) <= check.Value,
            InRoster => inRoster(check.Value),
            _ => false,
        };

    /// <summary>The quest of ReMixed's own that can start at the place now, or null.</summary>
    internal static Quest? Open(int place, Func<int, int> variable, Func<int, bool> inRoster)
    {
        foreach (var quest in Quests)
            if (quest.Place == place && quest.Checks.All(check => Holds(check, variable, inRoster)))
                return quest;
        return null;
    }

    /// <summary>A character in the roster, as the remaster's check 4 (0x344134) has it: a used slot (+1 not 0xFF) of the
    /// 54 whose +0 is the character.</summary>
    internal static bool InTheRoster(int character)
    {
        if (_roster == null)
            return false;
        for (var slot = 0; slot < UnitTables.RosterSlots; slot++)
        {
            var record = _roster + slot * UnitTables.RosterSize;
            if (record[1] != 0xFF && record[0] == character)
                return true;
        }
        return false;
    }

    /// <summary>Which nodes take the colour: the part's own tree's root, the part's node in the place's tree, or every
    /// node of the part's tree (the harness's "markers target", for trying them in the game).</summary>
    internal enum Target { Root, Node, All }
    internal static volatile Target Painted = Target.Root;

    /// <summary>A tree's root node (in its component, +0x110), a node's name (+8), its next sibling (+0x20), its kind
    /// (+0x34: 1 a group, whose first child is at +0xD0; 9 and 0xC a part, another tree).</summary>
    internal const int Root = 0x110, NodeName = 8, Next = 0x20, NodeKind = 0x34, Children = 0xD0, Group = 1;

    /// <summary>The parts painted green: each node and the colour it had.</summary>
    private static readonly Dictionary<(int Place, nint Name), List<(nint Node, uint Was)>> Greened = [];

    /// <summary>The place's tree on the map screen, or 0.</summary>
    private static nint Tree(nint map, int place) => *(nint*)(map + PlaceTrees + place * PlaceTreeSize);

    /// <summary>The tree of the place's part with that name (its "Quest" or "Next"), or 0.</summary>
    private static nint Part(nint tree, nint name)
    {
        var key = stackalloc nint[2];
        key[0] = name;
        key[1] = 0;
        return _part(tree, key);
    }

    /// <summary>The nodes under a node (a group's), depth first.</summary>
    private static void Under(nint node, List<nint> into, int depth = 0)
    {
        if (depth > 8)
            return;
        for (var child = *(nint*)(node + Children); child != 0 && into.Count < 256; child = *(nint*)(child + Next))
        {
            into.Add(child);
            if (*(int*)(child + NodeKind) == Group)
                Under(child, into, depth + 1);
        }
    }

    private static List<nint> Nodes(nint tree, nint name)
    {
        var nodes = new List<nint>();
        if (Painted == Target.Node)
        {
            var all = new List<nint>();
            Under(tree + Root, all);
            var wanted = System.Runtime.InteropServices.Marshal.PtrToStringUTF8(name);
            nodes.AddRange(all.Where(n => *(nint*)(n + NodeName) != 0
                && System.Runtime.InteropServices.Marshal.PtrToStringUTF8(*(nint*)(n + NodeName)) == wanted));
            return nodes;
        }
        var part = Part(tree, name);
        if (part == 0)
            return nodes;
        nodes.Add(part + Root);
        if (Painted == Target.All)
            Under(part + Root, nodes);
        return nodes;
    }

    /// <summary>The place's part in green, or back in the colours it had.</summary>
    private static void Paint(nint map, int place, nint name, bool green)
    {
        if (Greened.Remove((place, name), out var painted))
            foreach (var (node, was) in painted)
                *(uint*)(node + Colour) = was;
        var tree = Tree(map, place);
        if (!green || tree == 0)
            return;
        painted = [];
        foreach (var node in Nodes(tree, name))
        {
            painted.Add((node, *(uint*)(node + Colour)));
            *(uint*)(node + Colour) = Green;
        }
        Greened[(place, name)] = painted;
    }

    /// <summary>The map screen gone (a new one is made as the map starts): what was painted was on its nodes.</summary>
    private static void Forget(nint map)
    {
        if (map != _map)
            Greened.Clear();
        _map = map;
    }

    /// <summary>For the harness: the places now green, painted again (after a switch of target or colour).</summary>
    internal static string Repaint()
    {
        var map = WorldRoads.Screen();
        if (map == 0)
            return "no map screen";
        Forget(map);
        var lines = new List<string>();
        foreach (var (place, name) in Greened.Keys.ToArray())
        {
            Paint(map, place, name, true);
            lines.Add($"place {place} {System.Runtime.InteropServices.Marshal.PtrToStringUTF8(name)} ({Painted}): "
                      + string.Join(", ", Greened[(place, name)].Select(p => $"0x{p.Node:X} kind {*(int*)(p.Node + NodeKind)} "
                          + $"was {p.Was:X8} now {*(uint*)(p.Node + Colour):X8} rate {*(uint*)(p.Node + Colour + 4):X8}")));
        }
        return lines.Count == 0 ? "no place green" : string.Join("\n", lines);
    }

    [UnmanagedCallersOnly]
    private static void Marker(nint map, byte* record, int place)
    {
        Quest? quest = null;
        var own = false;
        var copy = stackalloc byte[16];
        try
        {
            if (!Off && place >= 0 && place < Places && map != 0)
            {
                Func<int, int> variable = id => Nemesis.GetVariable(id);
                own = WorldRoads.OwnStory(variable);
                if (record[Kind] == 0 && record[Shown] != 0)
                    quest = Open(place, variable, InTheRoster);
                if (quest != null)
                {
                    new Span<byte>(record, 16).CopyTo(new Span<byte>(copy, 16));
                    copy[Kind] = SideQuest;
                    copy[Looped] = 1;
                    record = copy;
                }
            }
        }
        catch (Exception e)
        {
            if (_failed++ < 3)
                _log.Error($"quest markers: {e.Message}");
        }
        _marker(map, record, place);
        try
        {
            if (place >= 0 && place < Places && map != 0)
            {
                Forget(map);
                var story = !Off && own && record[Kind] == Story;
                Paint(map, place, QuestName, quest != null);
                Paint(map, place, StoryName, story);
                var mark = quest?.Event ?? (story ? -1 : 0);
                if (mark == 0)
                    Marked.Remove(place);
                else if (!Marked.TryGetValue(place, out var was) || was != mark)
                {
                    Marked[place] = mark;
                    _log.Info(mark > 0
                        ? $"quest markers: place {place} marked for ReMixed's 0x{mark:X}"
                        : $"quest markers: place {place}, the objective of a story of ReMixed's own, marked green");
                }
            }
        }
        catch (Exception e)
        {
            if (_failed++ < 3)
                _log.Error($"quest markers: {e.Message}");
        }
    }
}
