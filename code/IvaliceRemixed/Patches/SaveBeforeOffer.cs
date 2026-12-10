using System.Runtime.InteropServices;
using IvaliceCore;

namespace IvaliceRemixed.Patches;

/// <summary>
/// The remaster's save screen between a scenario's end and the scenario it hands on to: the end of chapter 1 (0x05A) on
/// to side chapter 1-A's offer (the mod's 0x193), which a tester asked for (bug 31; the user chose it, 2026-11-29).
/// ReMixed has no save there. An offer whose mode has <see cref="SaveFirst"/> (the build's CHAPTER_1_END) gets it.
///
/// The screen is the one the world map's Save opens: 0x1DDD2C(_, 0 save / 1 load, kind, fade first), the call the
/// world map's menu makes with kind 1 (0x14E2A7) and the ending's save with kind 5 (0x208691); it opens the UI
/// manager's save/load agent (UIAgentFFTOSaveLoad, [[0x3CD9DA8] + 0x10] + 0x130), pumps frames until it closes and
/// returns [0x3CD9DD0] + 0x66 (docs/REMASTER.md, "The remaster's save screen"). It's run from the scenario end's
/// dispatch (0x20DAEC) once the end has gone on straight (result 10: game mode 0x3B), before the next scenario loads.
/// A save made there is the remaster's "Between Sequential Battles" kind with var 0x27 the offer: Continue loads it
/// into the Units screen, whose Escape ("Return to World Map") goes straight on to the offer (seen on the laptop,
/// tests/quick/chapter-1-save.txt). The offer's scenario is queued for the world map too (var <see cref="WorldQueue"/>,
/// which the world map runs as it comes back, 0x246078), in case a load comes back through the world map; as the offer
/// sets up, the queue is cleared (<see cref="ClearQueue"/>).
///
/// The save call is made from a native stub, not from C#: the frame pump (0x2F377C) can longjmp back to the game
/// thread's start, which mustn't unwind through C# frames.
/// </summary>
internal static unsafe class SaveBeforeOffer
{
    /// <summary>A bit of an offer's mode in the build's file: the save screen first. The scenario word gets the mode
    /// without it.</summary>
    internal const int SaveFirst = 0x40;
    /// <summary>The world map's queued scenario (var 0x55): run as the world map comes back.</summary>
    internal const int WorldQueue = 0x55;
    /// <summary>The Depths of Murond's Save (the build's DEPTHS_SAVE: NATIVE_CALL 0xD2 in place of ReMixed's 0x43 06,
    /// the PS1 world map's save, which the remaster doesn't have; the screen went black for good). The routine asks for
    /// the save screen, and the Depths' end, which hands on to the Depths again straight, opens it (<see cref="EndDispatch"/>).
    /// A save made there is the "Between Sequential Battles" kind with var 0x27 the Depths, as the one before 1-A's offer.</summary>
    internal const uint DepthsSaveRoutine = 0x000000D2;
    private static bool _savePending;

    /// <summary>The Depths' Save routine: the next scenario end that goes on straight opens the save screen.</summary>
    internal static void RequestSave()
    {
        _savePending = true;
        if (EndDispatchAt == 0)
            _log?.Error("remixed scenarios: the Depths' Save asks for the save screen, but the scenario end's hook isn't installed");
        else
            _log.Info("remixed scenarios: the Depths' Save: the save screen opens as the Depths end");
    }
    /// <summary>The scenario end's result for a word's 0x81 (straight on: game mode 0x3B, [0xD3A848] 0).</summary>
    private const int StraightOn = 10;
    /// <summary>The save kind the world map's menu passes (0x14E2A3).</summary>
    private const int WorldMapKind = 1;

    /// <summary>The scenario end's dispatch (0x20DAEC: the end's result, 0x23987C's, and a flag). sub rsp, 0x28;
    /// xor r9d, r9d; test ecx, ecx; je; sub ecx, 9; je.</summary>
    internal const string EndDispatchPattern = "48 83 EC 28 45 33 C9 85 C9 0F 84 ?? ?? ?? ?? 83 E9 09 0F 84";
    /// <summary>The save/load screen's call (0x1DDD2C): mov [rsp+8], rbx; push rdi; sub rsp, 0x20; mov edi, r8d;
    /// mov bl, dl; test r9b, r9b; je; mov rax, [the fader] (+0x14).</summary>
    internal const string SaveScreenPattern = "48 89 5C 24 08 57 48 83 EC 20 41 8B F8 8A DA 45 84 C9 74 ?? 48 8B 05";
    /// <summary>The fader's reset (0x1DDA5C: the fader, its state), as the Game Over's Load (0x20E49D) makes it after
    /// its screen closes with nothing loaded.</summary>
    internal const string FadeResetPattern = "48 89 5C 24 08 57 48 83 EC 70 0F 29 74 24 60 8B DA 0F 29 7C 24 50 48 8B F9 85 D2";

    internal static nint EndDispatchAt, SaveScreenAt, FadeResetAt;
    /// <summary>The UI fader ([0x3CD9E00]): +0x10 its time, +0x18 its state (9 faded out for the save screen).</summary>
    internal static byte** Fader;
    private static delegate* unmanaged<int, byte, void> GameEndDispatch;
    private static delegate* unmanaged<byte*, int, void> FadeReset;
    private static Log _log = null!;

    internal static void Install(Game game)
    {
        _log = game.Log;
        var image = game.Image;
        EndDispatchAt = image.FindUnique(EndDispatchPattern);
        SaveScreenAt = image.FindUnique(SaveScreenPattern);
        FadeResetAt = image.FindUnique(FadeResetPattern);
        Fader = (byte**)GameImage.Rip(SaveScreenAt + 0x14, 3, 7);
        FadeReset = (delegate* unmanaged<byte*, int, void>)FadeResetAt;
        // Its two callers (0x20DC78, 0x20E174) are whole-program optimized: the stub keeps the scratch registers.
        GameEndDispatch = (delegate* unmanaged<int, byte, void>)game.Hooks.Hook(EndDispatchAt,
            SaveStub((nint)(delegate* unmanaged<int, byte, int>)&EndDispatch, SaveScreenAt,
                     (nint)(delegate* unmanaged<int, void>)&AfterSave, EndDispatchAt),
            "the scenario end's dispatch (the save before an offer)");
    }

    /// <summary>
    /// The hook's stub: keeps r10, r11 and xmm0-5 as <see cref="Stub.KeepingRegisters"/> does, calls
    /// <paramref name="decide"/> with the dispatch's arguments (it runs the game's dispatch), and when that returns
    /// non-zero calls the save screen (<paramref name="saveScreen"/>(0, 0, kind 1, fade 1)) and then
    /// <paramref name="after"/> with its result.
    /// </summary>
    private static nint SaveStub(nint decide, nint saveScreen, nint after, nint near)
    {
        const int size = 192;
        var code = new List<byte>
        {
            0x41, 0x52, 0x41, 0x53,                   // push r10; push r11
            0x48, 0x81, 0xEC, 0x88, 0x00, 0x00, 0x00, // sub rsp, 0x88: shadow space, xmm0-5, padding
        };
        Stub.SaveXmm(code, 0x20);
        code.AddRange([0x48, 0xB8]);                  // mov rax, decide
        code.AddRange(BitConverter.GetBytes((ulong)decide));
        code.AddRange([0xFF, 0xD0]);                  // call rax
        code.AddRange([0x85, 0xC0]);                  // test eax, eax
        var skip = code.Count;
        code.AddRange([0x74, 0x00]);                  // jz past the save
        code.AddRange([0x33, 0xC9, 0x33, 0xD2]);      // xor ecx, ecx; xor edx, edx (save)
        code.AddRange([0x41, 0xB8]);                  // mov r8d, kind
        code.AddRange(BitConverter.GetBytes(WorldMapKind));
        code.AddRange([0x41, 0xB1, 0x01]);            // mov r9b, 1 (fade out first)
        code.AddRange([0x48, 0xB8]);                  // mov rax, saveScreen
        code.AddRange(BitConverter.GetBytes((ulong)saveScreen));
        code.AddRange([0xFF, 0xD0]);                  // call rax
        code.AddRange([0x0F, 0xB6, 0xC8]);            // movzx ecx, al
        code.AddRange([0x48, 0xB8]);                  // mov rax, after
        code.AddRange(BitConverter.GetBytes((ulong)after));
        code.AddRange([0xFF, 0xD0]);                  // call rax
        code[skip + 1] = (byte)(code.Count - (skip + 2));
        Stub.RestoreXmm(code, 0x20);
        code.AddRange([0x48, 0x81, 0xC4, 0x88, 0x00, 0x00, 0x00, 0x41, 0x5B, 0x41, 0x5A, 0xC3]); // add rsp; pop r11; pop r10; ret
        if (code.Count > size)
            throw new InvalidOperationException("the save stub is too big");
        var stub = GameImage.AllocateCodeNear(near, size);
        code.ToArray().CopyTo(new Span<byte>(stub, size));
        return (nint)stub;
    }

    /// <summary>The dispatch, then 1 when the end went on straight to an offer with <see cref="SaveFirst"/>: its
    /// scenario is queued for the world map, and the stub opens the save screen.</summary>
    [UnmanagedCallersOnly]
    private static int EndDispatch(int result, byte flag)
    {
        GameEndDispatch(result, flag);
        try
        {
            // The dispatch acts on 0, 9, 10, 0xB, 0xC and 0x13 only; any other result (1 while the event still runs) is
            // no end yet, and the Depths' request waits for the one that is.
            if (result is not (0 or 9 or StraightOn or 0xB or 0xC or 0x13))
                return 0;
            var asked = _savePending;
            _savePending = false;
            if (result != StraightOn)
            {
                if (asked)
                    _log.Error($"remixed scenarios: the Depths' Save: the end didn't go on straight (result {result}); no save screen");
                return 0;
            }
            var next = Nemesis.GetVariable(0x27);
            if (asked)
            {
                _log.Info($"remixed scenarios: the Depths' Save opens the save screen before 0x{next:X}");
                return 1;
            }
            foreach (var (from, to, mode) in RemixedScenarios.Offers)
            {
                if ((mode & SaveFirst) == 0 || to != next)
                    continue;
                Nemesis.SetVariable(WorldQueue, to, 0);
                _log.Info($"remixed scenarios: scenario 0x{from:X}'s end opens the save screen before 0x{to:X} "
                          + $"(var 0x{WorldQueue:X} = 0x{to:X})");
                return 1;
            }
        }
        catch (Exception e)
        {
            _log.Error($"remixed scenarios: the save before an offer: {e.Message}");
        }
        return 0;
    }

    /// <summary>After the save screen: the fader back, as the Game Over's Load does when its screen closes.</summary>
    [UnmanagedCallersOnly]
    private static void AfterSave(int result)
    {
        try
        {
            var fader = *Fader;
            var state = fader == null ? 0 : *(int*)(fader + 0x18);
            _log.Info($"remixed scenarios: the save screen closed ([0x3CD9DD0]+0x66 = {result}, the fader's state {state})");
            if (state != 0)
                FadeReset(fader, state);
        }
        catch (Exception e)
        {
            _log.Error($"remixed scenarios: after the save screen: {e.Message}");
        }
    }

    /// <summary>As a scenario sets up: the world map's queue cleared if it still names it (the save's queue, which a
    /// load of the save has run or the straight way on has made needless).</summary>
    internal static void ClearQueue(int scenario)
    {
        if (EndDispatchAt == 0 || Nemesis.GetVariable(WorldQueue) != scenario)
            return;
        foreach (var (_, to, mode) in RemixedScenarios.Offers)
        {
            if ((mode & SaveFirst) == 0 || to != scenario)
                continue;
            Nemesis.SetVariable(WorldQueue, 0, 0);
            _log.Info($"remixed scenarios: scenario 0x{to:X} sets up after the save screen (var 0x{WorldQueue:X} cleared)");
            return;
        }
    }
}
