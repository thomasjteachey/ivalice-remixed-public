using System.Runtime.InteropServices;

namespace IvaliceRemixed.Patches;

/// <summary>
/// ReMixed's missions taken from the Tavern's Missions list with the confirm button (A, Enter or F) and a Yes/No
/// question, not Start (asked 2026-11-19: "can't we just press A"; on the Deck Start is the button held to skip
/// scenes). ReMixed's own list (WORLD 0x8013E4EC) takes a mission with Start while its text is up and asks nothing
/// more; the port's list shows each posting's text beside it and took Start the same way. Now the confirm button on a
/// posting asks in the list's prompt line, "Accept this mission? (confirm) Yes (back) No"
/// (the build's DISPATCH_UI_TEXT, with the remaster's own button icons): the confirm button leaves the Tavern for the
/// mission's battle at once, the Tavern fading out as the battle loads (<see cref="RemixedScenarios.Leaving"/>; asked
/// 2026-12-09: accept, battle transition, formation, without the screens backing out behind a black screen); the back
/// button leaves the list as it was.
/// Installed at startup.
/// </summary>
/// <remarks>
/// The list is the Tavern screen's rumor list (its +0x70, the remaster's GossipMain), whose frame (0x1A0100: rcx the
/// list, edx the Tavern's state, 2 while the list is up, r8 the next state it asks for) reads its input: its cursor and
/// the back button, which closes it. While the question is up that frame doesn't run, so no press moves the cursor or
/// closes the list; the answer is read through the action test (0x0FC598: the UI's pressed check on the keyboard's and
/// the pad's bindings) for Confirm (0x1A) and Back (0x1B), on a later frame than the press that asked. A first try put
/// the question in the dispatch addon's box (its "Abandon Errand?"), but that box is the errand confirmation window: it
/// showed empty fee and duration rows and three placeholder units, and left the hand cursor where its Yes had been
/// (seen in the hidden PC game, 2026-11-19).
/// </remarks>
internal static unsafe class MissionPrompt
{
    // 0x1A0100: the rumor list's frame (rcx the list, edx the Tavern's state, r8 the next state): mov [rsp+8], rbx;
    // mov [rsp+0x10], rsi; mov [rsp+0x18], rdi; push r14; sub rsp, 0x40; mov rax, [rcx]; mov r14, r8; mov edi, edx;
    // mov rbx, rcx; call [rax+0x18]; test al, al; je.
    internal const string ListFramePattern =
        "48 89 5C 24 08 48 89 74 24 10 48 89 7C 24 18 41 56 48 83 EC 40 48 8B 01 4D 8B F0 8B FA 48 8B D9 FF 50 18 84 C0 0F 84";
    internal const string UiBackPattern = "8B C2 48 8D 14 40 48 C1 E2 04 48 03 D1 33 C9 48 8D 82 52 05 00 00";
    internal const int Confirm = 0x1A, Back = 0x1B, ListState = 2;

    private static Log _log = null!;
    private static delegate* unmanaged<nint, int, int*, void> _listFrame;
    private static delegate* unmanaged<uint, int, uint, byte, byte> _actionPressed;
    private static delegate* unmanaged<nint, int, byte> _uiBack;
    private static delegate* unmanaged<byte*, int, int, int, float, void> _holdFade, _releaseFade;
    private static byte** _fadeManager;
    private static byte* _heldFade;
    private static int _fadeFrame;
    private const int FadeOwner = 3, BlackLayer = 1, BlackStyle = 0, FadeOwners = 0xA8, MaxFadeFrames = 300;
    /// <summary>The posting asked about (its index in <see cref="RemixedScenarios.Postings"/>), or -1, and the world
    /// frame it was asked on.</summary>
    private static int _asking = -1, _askedFrame;

    /// <summary>For the offline check.</summary>
    internal static nint ListFrameAt, ActionPressedAt, UiBackAt;
    internal static bool Asking => _asking >= 0;

    public static void Install(Game game)
    {
        _log = game.Log;
        Find(game.Image);
        _actionPressed = (delegate* unmanaged<uint, int, uint, byte, byte>)ActionPressedAt;
        _listFrame = (delegate* unmanaged<nint, int, int*, void>)game.Hooks.Hook(
            ListFrameAt, (nint)(delegate* unmanaged<nint, int, int*, void>)&OnListFrame, "the Tavern's rumor list's frame");
        if (UiBackAt != 0)
            _uiBack = (delegate* unmanaged<nint, int, byte>)game.Hooks.Hook(
                UiBackAt, UiBackStub(), "the Tavern's UI Back action");
        // Reuse the blackout behind the save screen. Hold it with its own owner bit so the Tavern's ordinary fade-in
        // can't clear it while the town is still closing. Both calls change the fade manager without pumping frames.
        var startCall = SaveBeforeOffer.SaveScreenAt + 0x35;
        if (SaveBeforeOffer.Fader != null && SaveBeforeOffer.FadeResetAt != 0 && *(byte*)startCall == 0xE8)
        {
            var start = GameImage.Rip(startCall, 1, 5);
            var manager = start + 0x60;
            var hold = start + 0x7E;
            var release = SaveBeforeOffer.FadeResetAt + 0xA8;
            if ((*(uint*)manager & 0xFFFFFF) == 0x0D8B48 && *(byte*)hold == 0xE8 && *(byte*)release == 0xE8)
            {
                _fadeManager = (byte**)GameImage.Rip(manager, 3, 7);
                _holdFade = (delegate* unmanaged<byte*, int, int, int, float, void>)GameImage.Rip(hold, 1, 5);
                _releaseFade = (delegate* unmanaged<byte*, int, int, int, float, void>)GameImage.Rip(release, 1, 5);
            }
        }
        _log.Info("missions: the confirm button on a posting in the Tavern's Missions asks in its prompt line; Yes accepts");
    }

    internal static void FadeToMission()
    {
        if (_fadeManager == null || *_fadeManager == null)
            return;
        var manager = *_fadeManager;
        if ((*(uint*)(manager + FadeOwners + BlackLayer * sizeof(uint)) & (1u << FadeOwner)) != 0)
            return;
        _holdFade(manager, FadeOwner, BlackLayer, BlackStyle, 0);
        _heldFade = manager;
        _fadeFrame = RemixedScenarios.WorldFrames;
        _log.Info("missions: fading directly to the accepted mission");
    }

    internal static void TickMissionFade()
    {
        if (_heldFade != null && RemixedScenarios.WorldFrames - _fadeFrame >= MaxFadeFrames)
            FinishMissionFade();
    }

    internal static void FinishMissionFade()
    {
        var manager = _heldFade;
        _heldFade = null;
        if (manager != null && manager == *_fadeManager &&
            (*(uint*)(manager + FadeOwners + BlackLayer * sizeof(uint)) & (1u << FadeOwner)) != 0)
            _releaseFade(manager, FadeOwner, BlackLayer, BlackStyle, 0);
    }

    /// <summary>The original UI check only changes rax, rcx and rdx. Its callers keep r8, r9, r10, r11 and
    /// xmm0–5 across it, including the action index in r10 at 0xEFC8B. Keep those across the C# transition.</summary>
    private static nint UiBackStub()
    {
        var code = new List<byte>
        {
            0x41, 0x50, 0x41, 0x51, 0x41, 0x52, 0x41, 0x53, // push r8, r9, r10, r11
            0x48, 0x81, 0xEC, 0x88, 0x00, 0x00, 0x00,       // sub rsp, 0x88: shadow space, xmm0–5, alignment
        };
        Stub.SaveXmm(code, 0x20);
        code.AddRange([0x48, 0xB8]); // mov rax, OnUiBack
        code.AddRange(BitConverter.GetBytes((ulong)(nint)(delegate* unmanaged<nint, int, byte>)&OnUiBack));
        code.AddRange([0xFF, 0xD0]); // call rax
        Stub.RestoreXmm(code, 0x20);
        code.AddRange(
        [
            0x48, 0x81, 0xC4, 0x88, 0x00, 0x00, 0x00,       // add rsp, 0x88
            0x41, 0x5B, 0x41, 0x5A, 0x41, 0x59, 0x41, 0x58, // pop r11, r10, r9, r8
            0xC3,                                           // ret, with OnUiBack's result in al
        ]);
        var stub = GameImage.AllocateCodeNear(UiBackAt, code.Count);
        code.ToArray().CopyTo(new Span<byte>(stub, code.Count));
        return (nint)stub;
    }

    internal static void Find(GameImage image)
    {
        ListFrameAt = image.FindUnique(ListFramePattern);
        // The hidden-game harness already owns this UI check; its injection supplies the same Back action there.
        UiBackAt = Autopilot.UiBackHooked ? 0 : image.FindUnique(UiBackPattern);
        // The test harness's autopilot hooks the action test where its pattern starts; it notes the place first.
        ActionPressedAt = Autopilot.ActionTestAt != 0 ? Autopilot.ActionTestAt : image.FindUnique(Autopilot.ActionTestPattern);
    }

    private static bool Pressed(int action) => _actionPressed(0, 0, (uint)action, 0) != 0;

    [UnmanagedCallersOnly]
    private static byte OnUiBack(nint controls, int action)
    {
        var pressed = _uiBack(controls, action);
        if (pressed != 0 || action != Back || RemixedScenarios.Accepted < 0)
            return pressed;
        return RemixedScenarios.AcceptedUiBack() ? (byte)1 : pressed;
    }

    [UnmanagedCallersOnly]
    private static void OnListFrame(nint list, int state, int* next)
    {
        try
        {
            // The rumor under the cursor has its text up beside the list: Balthier's rumors set their variables then.
            if (state == ListState && list == RemixedScenarios.RumorList && RemixedScenarios.RumorCodes.Count > 0)
                RemixedScenarios.RumorRead(RemixedScenarios.RumorAt());
            else
                RemixedScenarios.RumorLeft();
            if (_asking >= 0)
            {
                if (state == ListState && list == RemixedScenarios.RumorList)
                {
                    if (RemixedScenarios.WorldFrames == _askedFrame)
                        return;
                    if (Pressed(Confirm))
                        Answer(true, "confirm");
                    else if (Pressed(Back))
                        Answer(false, "back");
                    return;
                }
                Answer(false, "the list closed");
            }
            else if (RemixedScenarios.Accepted < 0 && RemixedScenarios.Leaving < 0 && state == ListState && RemixedScenarios.RumorFilter == RemixedScenarios.MissionsOnly
                     && list == RemixedScenarios.RumorList && Pressed(Confirm))
            {
                var at = RemixedScenarios.PostingAt();
                if (at >= 0 && RemixedScenarios.Postings[at].Scenario != TavernStorage.DispatchScenario
                    && TavernStorage.ShowMissionsPrompt(RemixedScenarios.Visits.Contains(RemixedScenarios.Postings[at].Rumor)
                        ? TavernStorage.MissionsPrompt.VisitQuestion : TavernStorage.MissionsPrompt.Question))
                {
                    _asking = at;
                    _askedFrame = RemixedScenarios.WorldFrames;
                    _log.Info("missions: asked whether to accept the posting of mission scenario " +
                              $"0x{RemixedScenarios.Postings[at].Scenario:X} (rumor {RemixedScenarios.Postings[at].Rumor})");
                    return;
                }
            }
        }
        catch (Exception e)
        {
            _log.Error($"missions: the question couldn't be asked ({e.Message})");
            _asking = -1;
        }
        _listFrame(list, state, next);
    }

    private static void Answer(bool accept, string how)
    {
        var at = _asking;
        _asking = -1;
        if (at < 0 || at >= RemixedScenarios.Postings.Count)
            return;
        var posting = RemixedScenarios.Postings[at];
        if (accept)
        {
            var visit = RemixedScenarios.Visits.Contains(posting.Rumor);
            var leave = !visit && RemixedScenarios.CanLeaveTavern;
            if (leave)
                RemixedScenarios.Leaving = at;
            else
            {
                RemixedScenarios.CloseForAcceptedMission(at);
                if (!visit)
                    FadeToMission();
            }
            TavernStorage.ShowMissionsPrompt(visit ? TavernStorage.MissionsPrompt.VisitAccepted : TavernStorage.MissionsPrompt.Accepted);
            _log.Info($"missions: Yes to the posting of mission scenario 0x{posting.Scenario:X} (rumor {posting.Rumor}): "
                      + (leave ? "accepted, leaving the Tavern for its battle" : "accepted, closing the Tavern to start"));
        }
        else
        {
            TavernStorage.ShowMissionsPrompt(TavernStorage.MissionsPrompt.Help);
            _log.Info($"missions: the posting of mission scenario 0x{posting.Scenario:X} not accepted ({how})");
        }
    }
}
