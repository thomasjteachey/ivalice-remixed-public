using System.Runtime.InteropServices;
using static IvaliceRemixed.Patches.SaveOptions;

namespace IvaliceRemixed.Patches;

/// <summary>
/// What a New Game+ carries over from the game it follows (the user's wish, 2026-12-04; a tester: ReMixed's options
/// "need to be set up again on NewGame+ start. Also lost all paid unlocked move-find arrows"): the save's Extra Options
/// (<see cref="SaveOptions"/>: vars 0x14 and 0x16, var 0x40's Nemesis-off bit, flags 0xD6-0xF9) and the maps paid for
/// with Reveal Treasures (flag 0x100 + the map, <see cref="RevealTreasures"/>). Nothing else: the Nemesis itself (var
/// 0x40's other bits), the Depths' record (var 0x6C) and the story start afresh as before.
/// <para>The title's New Game+ (0x21DE98, from a cleared save) starts the event variables afresh, and the mod first
/// sees them as a world map or first walk gives the save its options. It reads the cleared slot from the save buffer
/// the load left ([0xD407A0]: its gil, var 0x2C, at +0x86E4, so its variables at +0x8634, a slot's layout), so the
/// hook takes the slot's values from there as it starts, and that first check puts them in place of the mod's
/// settings (<see cref="SaveOptions.Step"/>), only while the game is a New Game+.</para>
/// <para>The Depths of Murond's New Game+ (ReMixed's event, <see cref="DepthsNewGamePlus"/>) clears the variables
/// itself: a routine of the mod's (<see cref="TakeRoutine"/>, tools/build_mod.py DEPTHS_CARRY) takes them before its
/// first clear, and the routine before its hand-off puts them back.</para>
/// </summary>
internal static unsafe class NewGamePlusCarry
{
    /// <summary>The Depths' routine that takes the values before the event's clears (NATIVE_CALL, as
    /// <see cref="DepthsNewGamePlus.Routine"/>).</summary>
    internal const uint TakeRoutine = 0x000000D1;
    /// <summary>The paid maps' flags: 0x100 + the map, maps 0-0x7F (the found bits' 0x40 bytes, a nibble a map).</summary>
    internal const int Maps = 0x80;

    /// <summary>The title's New Game+ start (0x21DE98): its prologue, then mov r11, [the save buffer]; lea rbx, [the
    /// roster's]; mov r9d, 0x32; mov r8, r11; sub r8, rbx; two stores; mov eax, [r11 + the slot's gil].</summary>
    internal const string TitleStartPattern =
        "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 41 54 41 55 41 56 41 57 48 81 EC B0 02 00 00 48 8B 05 ?? ?? ?? ?? "
        + "48 33 C4 48 89 84 24 A0 02 00 00 4C 8B 1D ?? ?? ?? ?? 48 8D 1D ?? ?? ?? ?? 41 B9 32 00 00 00 4D 8B C3 4C 2B C3 "
        + "4C 89 4C 24 28 4C 89 44 24 30 41 8B 83";
    internal const int BufferLoad = 0x31, GilRead = 0x55, GilVar = 0x2C;

    /// <summary>The ids carried, in order: the three option words, the option flags, the paid maps' flags.</summary>
    internal static readonly int[] Ids =
        [Rates, Powers, NemesisWord, .. Flags, .. Enumerable.Range(RevealTreasures.PaidFlags, Maps)];
    private static int FirstMap => 3 + Flags.Length;

    private static Log _log = null!;
    private static nint* _buffer;
    private static int _slotVariables;
    private static delegate* unmanaged<void> _titleStart;
    private static int[]? _pending, _depths;

    /// <summary>The values of <see cref="Ids"/> as <paramref name="read"/> gives them.</summary>
    internal static int[] Take(Func<int, int> read) => Ids.Select(read).ToArray();

    /// <summary>Puts carried <paramref name="values"/> in: the options when they hold some (var 0x14's marker; the
    /// Nemesis word keeps its other bits), and every map paid for. Returns whether the options went in, and the maps.</summary>
    internal static (bool Options, int Maps) Put(int[] values, Func<int, int> read, Action<int, int> write)
    {
        var options = (values[0] & Marker) != 0;
        if (options)
        {
            write(Rates, values[0]);
            write(Powers, values[1]);
            write(NemesisWord, (read(NemesisWord) & ~NemesisOff) | (values[2] & NemesisOff));
            for (var k = 0; k < Flags.Length; k++)
                write(Flags[k], values[3 + k] != 0 ? 1 : 0);
        }
        var maps = 0;
        for (var k = FirstMap; k < Ids.Length; k++)
            if (values[k] != 0)
            {
                write(Ids[k], 1);
                maps++;
            }
        return (options, maps);
    }

    /// <summary>What a value set says, for the log.</summary>
    internal static string Describe(int[] values) =>
        ((values[0] & Marker) != 0 ? $"options (var 0x14 0x{values[0]:X8}, var 0x16 0x{values[1]:X8})" : "no options")
        + $", {values.Skip(FirstMap).Count(v => v != 0)} map(s) paid for";

    public static void Install(Game game, Action<uint, Action> addRoutine)
    {
        _log = game.Log;
        addRoutine(TakeRoutine, () =>
        {
            _depths = Take(Read);
            _log.Info($"new game+ carry: the Depths' New Game+ takes {Describe(_depths)}");
        });
        var at = game.Image.FindUnique(TitleStartPattern);
        _slotVariables = *(int*)(at + GilRead + 3) - GilVar * 4;
        if (_slotVariables != 0x8634)
            throw new InvalidDataException($"the title's New Game+ reads the slot's gil at +0x{_slotVariables + GilVar * 4:X}, "
                                           + "not where this DLL expects");
        _buffer = (nint*)GameImage.Rip(at + BufferLoad, 3, 7);
        _titleStart = (delegate* unmanaged<void>)game.Hooks.Hook(
            at, (nint)(delegate* unmanaged<void>)&TitleStart, "the title's New Game+ start");
        game.Log.Info("new game+ carry: a New Game+ keeps the options and the maps paid for");
    }

    [UnmanagedCallersOnly]
    private static void TitleStart()
    {
        try
        {
            var block = *_buffer;
            if (block != 0)
            {
                _pending = Take(id => ReadIn(block + _slotVariables, id));
                _log.Info($"new game+ carry: the title's New Game+ takes the cleared save's {Describe(_pending)}");
            }
        }
        catch (Exception e)
        {
            _log.Error($"new game+ carry: the cleared save's values can't be read ({e.Message}); they start afresh");
        }
        _titleStart();
    }

    /// <summary>The title's values for the first check that may write, while the game is a New Game+ (null else);
    /// taken once either way, so a new game begun after never gets them.</summary>
    internal static int[]? TakePending()
    {
        var pending = _pending;
        _pending = null;
        return pending != null && RemixedScenarios.FlowManagerAt != 0
               && RemixedScenarios.NewGamePlus(*(nint*)RemixedScenarios.FlowManagerAt) ? pending : null;
    }

    /// <summary>Whether the title's values wait for that check.</summary>
    internal static bool Waiting => _pending != null;

    /// <summary>The Depths' routine before the hand-off: the values taken before the clears back in. For the log.</summary>
    internal static string PutDepths()
    {
        if (_depths == null)
            return "nothing was taken before the clears, so the options and paid maps start afresh";
        var (options, maps) = Put(_depths, Read, Write);
        _depths = null;
        return (options ? "the options kept" : "no options to keep") + $", {maps} map(s) paid for kept";
    }
}
