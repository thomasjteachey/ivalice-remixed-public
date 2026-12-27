using System.Text.Json;

namespace IvaliceRemixed.Patches;

/// <summary>
/// The world map starts one of ReMixed's scenarios only where ReMixed does. Its scenarios took numbers the remaster
/// leaves empty, and another mod can take the same ones: Domador de Feras 1.0.2 adds a battle at Finnath Creek as 744
/// to 746, which are 1-A's 0x2E8 to 0x2EA here, by writing over the world map's rows for that place. A player with
/// both (Nexus, 2026-12-24 to 26) won Finnath Creek in chapter 4 and could go no further: the other mod's battle waited
/// there, so the map refused every road on ("You cannot travel to the selected location at this time"), and going into
/// it ran 1-A's battle at Yuguewood out of its story, with no unit in it.
/// <para>A start of one of ReMixed's numbers at a place the build has none of its own for is left out, as an entry whose
/// checks don't hold: the map goes on to the place's next entry, nothing waits there and the roads on are open. The other
/// mod's battle doesn't come (its scenario record and conditions are ReMixed's), but the story goes on.</para>
/// </summary>
/// <remarks>
/// Read in the exe (2026-12-26). The world map asks a place's entries (the table EnhancedWorldEvent) through 0x343AF8
/// (ecx the place, edx what is wanted: 8 an event's start), which makes each entry into the PS1's program (halfwords at
/// [0xD493B0], the cursor at 0xD493B8) and runs it by its opcodes' table (0x684E90) until 0xD493A0 has 1 (the entry
/// holds) or 2 (a check failed: the next entry). Opcode 25 (0x3443FC) is a start: the event into 0xD493CC, its mode into
/// 0xD493D0, and 9 into 0xD493A0. As the party sets out (0x247E8C: ecx where it is, edx where to) the map asks for a
/// start where it stands; with one there, any road but the one it came by gets the window on the screen's +0xDA8 (UI
/// dialog 220, text 3889) instead.
/// </remarks>
internal static unsafe class WorldStarts
{
    // 0x3443FC: movzx ecx, word [the cursor]; mov rdx, [the program]; or dword [the state], 9; movzx eax, word [rdx+rcx*2].
    internal const string StartPattern =
        "0F B7 0D ?? ?? ?? ?? 48 8B 15 ?? ?? ?? ?? 83 0D ?? ?? ?? ?? 09 0F B7 04 4A";
    // 0x343AF8: mov [rsp+0x10], rbx; mov [rsp+0x18], rbp; mov [rsp+0x20], rsi; push rdi, r12-r15; sub rsp, 0x30; mov rax,
    // [the table]; mov r12d, ecx; mov [rsp+0x20], edx; test rax, rax.
    internal const string AskPattern =
        "48 89 5C 24 10 48 89 6C 24 18 48 89 74 24 20 57 41 54 41 55 41 56 41 57 48 83 EC 30 48 8B 05 ?? ?? ?? ?? 44 8B E1 89 54 24 20 48 85 C0";

    /// <summary>The state's bit for a check that failed.</summary>
    internal const uint CheckFailed = 2;

    internal static nint StartAt, AskAt;
    internal static ushort* Cursor;
    internal static ushort** Program;
    internal static uint* State;

    /// <summary>ReMixed's scenario numbers, and the places the build's own rows start each from.</summary>
    internal static readonly HashSet<int> Numbers = [];
    internal static readonly HashSet<(int Place, int Event)> Own = [];

    /// <summary>A test's switch (the harness's "worldstarts off"): any row starts what it names, as before this patch.</summary>
    internal static volatile bool Off;

    private static Log _log = null!;
    private static delegate* unmanaged<void> _start;
    private static delegate* unmanaged<int, uint, nint> _ask;
    private static int _place = -1;
    private static readonly HashSet<(int, int)> Told = [];

    public static string Install(Game game, JsonElement data)
    {
        _log = game.Log;
        Numbers.Clear();
        Own.Clear();
        foreach (var number in data.GetProperty("numbers").EnumerateArray())
            Numbers.Add(number.GetInt32());
        foreach (var row in data.GetProperty("starts").EnumerateArray())
            Own.Add((row[0].GetInt32(), row[1].GetInt32()));
        StartAt = game.Image.FindUnique(StartPattern);
        AskAt = game.Image.FindUnique(AskPattern);
        Cursor = (ushort*)GameImage.Rip(StartAt, 3, 7);
        Program = (ushort**)GameImage.Rip(StartAt + 7, 3, 7);
        State = (uint*)GameImage.Rip(StartAt + 14, 2, 7);
        _ask = (delegate* unmanaged<int, uint, nint>)game.Hooks.Hook(
            AskAt, (nint)(delegate* unmanaged<int, uint, nint>)&Ask, "the world map asking a place's entries");
        _start = (delegate* unmanaged<void>)game.Hooks.Hook(
            StartAt, (nint)(delegate* unmanaged<void>)&Start, "a world-map entry's start of an event");
        return $"the world map starts ReMixed's scenarios ({Numbers.Count} numbers) only where ReMixed does ({Own.Count} starts)";
    }

    /// <summary>Whether a start isn't ReMixed's though its number is.</summary>
    internal static bool Foreign(int place, int number) => Numbers.Contains(number) && !Own.Contains((place, number));

    [System.Runtime.InteropServices.UnmanagedCallersOnly]
    private static nint Ask(int place, uint wanted)
    {
        _place = place;
        return _ask(place, wanted);
    }

    [System.Runtime.InteropServices.UnmanagedCallersOnly]
    private static void Start()
    {
        var number = (*Program)[*Cursor];
        if (!Off && Foreign(_place, number))
        {
            *State |= CheckFailed;
            if (Told.Add((_place, number)))
                _log.Warn($"world starts: another mod starts scenario {number} (0x{number:X}) at the world map's place {_place}, a "
                          + "number ReMixed uses for a scenario of its own: left out, so nothing waits there and the roads on "
                          + "stay open. That mod's battle can't be played with ReMixed; its name is in the log's "
                          + "\"Conflict\" lines");
            return;
        }
        _start();
    }

    /// <summary>For a test: a row of the game's own table made another mod's, a value in its Unknown8 (0x3D3BAC: the
    /// table, the place, the entry, the step; 0x3D2FD8: its row, whose values are halfwords at +8's offset, +0xC of them).</summary>
    internal static string PokeRow(nint start, int place, int entry, int step, int[] values)
    {
        var table = *(nint*)(start + 0x3CDA920);
        if (table == 0)
            return "error: the world map hasn't read its table yet";
        var found = ((delegate* unmanaged<nint, int, int, int, long*>)(start + 0x3D3BAC))(table, place, entry, step);
        if (found == null || *found < 0)
            return $"error: no row {place}, {entry}, {step}";
        var row = ((delegate* unmanaged<long*, nint>)(start + 0x3D2FD8))(found);
        if (row == 0)
            return $"error: no row {place}, {entry}, {step}";
        var count = *(int*)(row + 0xC);
        var at = (short*)(row + *(int*)(row + 8));
        var before = string.Join(", ", Enumerable.Range(0, count).Select(k => at[k]));
        for (var k = 0; k < Math.Min(count, values.Length); k++)
            at[k] = (short)values[k];
        return $"row {place}, {entry}, {step}: type {*(short*)(row + 4)}, var 0x{*(int*)(row + 0x10):X}, values {before} -> "
               + string.Join(", ", Enumerable.Range(0, count).Select(k => at[k]));
    }
}
