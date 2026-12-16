using System.Runtime.InteropServices;
using IvaliceCore;

namespace IvaliceRemixed.Patches;

/// <summary>
/// The Argath campaign starts without the remaster's prologue movie (the narration over Ramza's figure, "You are
/// familiar with the War of the Lions, no?"), which is none of ReMixed's: ReMixed's campaign starts from its opening at
/// Orbonne (0x001, the remaster's scenarios 1 and 2), and the chapel hands on to the campaign's tunnel
/// (<see cref="RemixedScenarios.NamedHandOffs"/>). The user, 2026-12-16: "skip the intro for argath, start it at the
/// chapel".
///
/// The movie isn't a scenario's: the scenario setup (0x2FB7C8) asks for a movie only for the nine scenarios of its own
/// table (0x14033D840: scenario 3's, 0x3B's, ...), and a new game's prologue plays before the first setup. Every movie
/// is asked for by 0x257384(key in the movie table, NXD 0x42; a float), which leaves the key for the player
/// (0x257440 moves it to the movie pending, [0x2E7FB04]), and the sequence waits while one is pending; with none asked
/// for, none is pending and the sequence goes straight on. So with the Argath campaign setting on, the prologue asked
/// for while a new game is starting (the remaster's new-game byte, [0x7829FA], which the first setup clears) is left
/// unasked.
/// </summary>
internal static unsafe class ArgathOpening
{
    /// <summary>0x257384: push rbx; sub rsp, 0x20; mov rax, [the movie table]; mov ebx, ecx; test rax, rax; jne;
    /// mov rcx, [the NXD set]; test rcx, rcx; je; lea edx, [rax + 0x42]; call.</summary>
    internal const string RequestPattern =
        "40 53 48 83 EC 20 48 8B 05 ?? ?? ?? ?? 8B D9 48 85 C0 75 24 48 8B 0D ?? ?? ?? ?? 48 85 C9 0F 84 ?? ?? ?? ?? 8D 50 42 E8";
    /// <summary>In the scenario setup, the store that clears the new-game byte: mov [the byte], r12b (+0x66).</summary>
    internal const int NewGameStore = 0x66;

    /// <summary>The prologue's key in the movie table (NXD MovieData 1: movie/enhanced/09_en.usm, voiced, its subtitles
    /// UISubtitles:9). A new game asks for 0 (no row), 21 (a classic-only movie) and 1 in turn (seen on the PC,
    /// 2026-12-16); with all three left out it went straight to the chapel.</summary>
    internal const int PrologueKey = 1;

    private static Log _log = null!;
    private static byte* _newGame;
    private static delegate* unmanaged<int, float, void> _request;

    internal static void Install(Game game)
    {
        _log = game.Log;
        var store = RemixedScenarios.SetupAt + NewGameStore;
        if (*(byte*)store != 0x44 || *(byte*)(store + 1) != 0x88 || *(byte*)(store + 2) != 0x25)
            throw new InvalidDataException("the scenario setup doesn't clear the new-game byte where this DLL expects");
        _newGame = (byte*)GameImage.Rip(store, 3, 7);
        var at = game.Image.FindUnique(RequestPattern);
        _request = (delegate* unmanaged<int, float, void>)game.Hooks.Hook(
            at, (nint)(delegate* unmanaged<int, float, void>)&Request, "the movie request");
        game.Log.Info("argath opening: a new game's prologue movie is left out with the Argath campaign on");
    }

    [UnmanagedCallersOnly]
    private static void Request(int key, float start)
    {
        try
        {
            if (*_newGame != 0 && key == PrologueKey)
            {
                if (Options.RefreshSettings() is { } changed)
                    _log.Info(changed);
                var argath = Options.Settings.ArgathCampaign;
                _log.Info($"argath opening: a new game asks for its prologue (movie {key})" +
                          (argath ? "; the Argath campaign leaves it out" : ""));
                if (argath)
                    return;
            }
        }
        catch (Exception e)
        {
            _log.Error($"argath opening: {e.Message}");
        }
        _request(key, start);
    }
}
