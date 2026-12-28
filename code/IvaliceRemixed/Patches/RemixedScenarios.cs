using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace IvaliceRemixed.Patches;

/// <summary>
/// ReMixed's own scenarios in the remaster (docs/analysis/story-flow-plan.md): its missions first. The build
/// renumbers each into a scenario id the remaster leaves free and writes <see cref="FileName"/> beside the DLL: their
/// scenario records and formation records. This adds them to the remaster's tables, and makes room for their battle
/// entries. Installed by <see cref="Rules"/> with "remixed-scenarios".
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Scenario records (24 bytes: +0 the id, +2 the map, +7 the battle entry, +9 and +0xB the formations, +0x16 the
/// conditions' key): the remaster's table is compiled in (.data 0x8ECAB0, room for 0x377), ending at the first id 0;
/// its setup (0x2FB7C8) and the others search it in order, so new records go on the end.</item>
/// <item>Formation records (12 bytes, record n for formation n, its id at +10): the table behind [0x8ECA58] (.data
/// 0x7AE2D0); ReMixed's new ones are empty in the remaster.</item>
/// <item>Battle conditions: the setup loads them from an NXD table (0xA3, enhancedbattleevent) by the record's +0x16,
/// and stops before the battle entries without a row, so the record gets a key that has one (<see cref="SafeConditions"/>,
/// whose "var 0x1FD = 1 → event 2" is replaced before it's checked). The record's own +0x16 is ReMixed's preset
/// (its 0xCE number), which the setup's hook loads in its place: "var 0x1FD = 1 → the scenario's event" and the rest,
/// renumbered by the build.</item>
/// <item>ReMixed's missions: its WORLD 0x8013E4BC is a list of 24 (entry i: its battle, the mod's scenario in
/// <see cref="Missions"/>; its text world message 0x5A8 + i, "Lost Heirloom", "The Ball" and so on), each shown once
/// ReMixed's story sets flag 0x1A4 + i, and accepted with Start while its text is up (WORLD 0x8013E4EC, the list's
/// description window). They aren't world-map locations: an earlier build started entry i on Start at location i,
/// which gave Lost Heirloom at Gariland just after the second battle, where ReMixed has none (seen in the PS1's, run on
/// the Deck, 2026-11-06). ReMixed lists the unlocked ones under Bonus Content in its Brave Story, and Start while a
/// mission's posting shows starts its battle. The mod posts them under the Tavern's Missions (<see cref="Postings"/>:
/// rows the build adds to the Gossip table, listed by <see cref="RumorShown"/> once the story has reached the point
/// where ReMixed unlocks each), and the confirm button on one asks whether to accept it (<see cref="MissionPrompt"/>,
/// asked 2026-11-19 in place of Start, which the Deck holds to skip scenes); confirmation closes the Tavern and town
/// screens, then starts its battle from the clear world map (<see cref="Accepted"/>, <see cref="Begin"/>).</item>
/// <item>Text: the remaster's MESSAGE names a line by its Id (a u32), looked up in the scenario text its ScenarioId row
/// gives the event (nxd/text/scenario/scenarioNNNN.en.pzd, listed in ScionFiles). The build writes ReMixed's lines
/// there from 315160 on, past the remaster's own, converts its MESSAGEs to the remaster's layout naming them (with a
/// never-run MESSAGE for each line only reached at run time, so the box sizes have their groups), and the file gives
/// each event's first line (less 0x40001) and count, for the numbers ReMixed's code writes in as it runs
/// (<see cref="MoveMessage"/>).</item>
/// <item>Phases: a battle event's later phases run when one of its condition sets fires (the walker 0x2391C4, over
/// 16 sets, each a chain of records for the checker 0x239294). ReMixed's run-event action (BATTLE 0x80159BE8) puts
/// the firing set's index in var 1 before setting var 0x27, and its events pick their phase block by it (0xD1 n,
/// the Event Instruction Upgrade's <see cref="EventInstructionUpgrade.Interfaces.IEventInstructions.PhaseBlock"/>); the remaster's doesn't. So for ReMixed's scenarios the walker is the
/// mod's (<see cref="Walk"/>, which replaces the game's whole): the same walk through the game's checker, and var 1
/// set to the set that fired.</item>
/// <item>Battle entries: the build puts ReMixed's in ENTD4's slots no scenario names (from 0x1D6). Not from 0x200 on
/// (the remaster's <c>event_btlevt_bin_entrydata_add_ent.bin</c>): the game also reads a row per entry in the EntryNo NXD
/// table (0xFB65C, from the formation setup 0x1EE9B4, unchecked), and a row added past 0x1FF wasn't found.</item>
/// </list>
/// </remarks>
internal static unsafe class RemixedScenarios
{
    internal const string FileName = "remixed-scenarios.bin";
    internal const int ScenarioSize = 24, FormationSize = 12, FormationId = 10, ScenarioRoom = 0x377, FormationCount = 0x300;
    internal const int ConditionsKey = 0x16, SafeConditions = 0, MessageAt = 3, ChangeAt = 2, LineIdBase = 0x40000;
    private const int AllEnemiesDefeated = 0x16; // a condition type
    private const byte ResultsModal = 5;
    private static delegate* unmanaged<byte*, int, byte> _modalBlocksBattle;
    private static int* _battleFrameMode;
    /// <summary>The replay screen's mark, set by the start from the world map (<see cref="StartScenario"/>).</summary>
    internal const int ReplayVariable = 0x1FC;

    internal const string PresetsFileName = "remixed-event-presets.bin";

    /// <summary>ReMixed's preset per scenario added, and the scenario per entry of ReMixed's mission list.</summary>
    internal static readonly Dictionary<int, int> Presets = [];
    internal static readonly Dictionary<int, int> Missions = [];
    /// <summary>ReMixed's missions posted among the tavern rumors (the build's MISSIONS): the posting's rumor (a Gossip
    /// row), the mod's scenario, the story progress (var 0x6E) from which it's posted (0xFFFF: only by the flag) and a
    /// flag that posts it too (0: none).</summary>
    internal static readonly List<(int Rumor, int Scenario, int Progress, int Unlock)> Postings = [];
    /// <summary>Ordinary ReMixed rumors added by the build: rumor, minimum story progress, a flag that must be set, two
    /// flags that must be clear (0: none), and the towns whose bars list it (ReMixed's: bit 0x4000 >> town, as the
    /// game's own rumors). They are shown by <see cref="RumorShown"/> but cannot be accepted as missions.</summary>
    internal static readonly List<(int Rumor, int Progress, int Required, int Clear1, int Clear2, int Towns)> ConditionalRumors = [];
    /// <summary>The event variables a conditional rumor's text sets as it's shown (the build's RUMOR_CODES: ReMixed's
    /// text code F5 66 F6 a F5 b F6 v, variable 10a + b = v): (rumor, variable, value). Balthier's two rumors (the first
    /// posts the second, the second opens his battle at Dorter, flag 0xB7) and Fort Zeakden's squatters (flag 0xAE, which
    /// the chapter-3 branch waits on). Set by <see cref="RumorRead"/>.</summary>
    internal static readonly List<(int Rumor, int Variable, int Value)> RumorCodes = [];
    private static int _rumorRead = -1;
    /// <summary>The mission accepted in a tavern (its index in <see cref="Postings"/>), or -1. The native screens
    /// close before its battle starts, since starting under them left them drawn over formation.</summary>
    internal static volatile int Accepted = -1;
    private static int _acceptedBackFrame, _acceptedUiBackFrame, _acceptedBackState, _acceptedUiBackState;
    private const int AcceptedBackInterval = 45;
    private const uint BackButton = 0x20;

    /// <summary>Start closing the Tavern as soon as the player confirms a posting.</summary>
    internal static void CloseForAcceptedMission(int posting)
    {
        Accepted = posting;
        _acceptedBackFrame = WorldFrames - AcceptedBackInterval;
        _acceptedUiBackFrame = WorldFrames - AcceptedBackInterval;
        _acceptedBackState = _acceptedUiBackState = -1;
    }

    internal static bool AcceptedUiBack() => AcceptedBackDue(ref _acceptedUiBackFrame, ref _acceptedUiBackState);

    /// <summary>A mission accepted in the Tavern's Missions that leaves the Tavern without its screens backing out
    /// (<see cref="LeaveTavern"/>), or -1.</summary>
    internal static volatile int Leaving = -1;
    // 0x2D541C: the Tavern's text panel (the task block of screen 0xE at [0x78D5D8] + 0x7000); -1 closes it, as the
    // Tavern's Back does. mov r9, [blocks]; lea eax, [rcx+1]; neg eax; sbb rax, rax; mov r8d, [r9+0x7008]; and eax, 0x19.
    internal const string TavernPanelPattern = "4C 8B 0D ?? ?? ?? ?? 8D 41 01 F7 D8 48 1B C0 45 8B 81 08 70 00 00 83 E0 19";
    // 0x2D50E4: the world map's Tavern state's exit, which the state (0x2D5210) runs once its screen has closed: the
    // Tavern's scene put away, its state off the stack and the town's entry back. mov [rsp+8], rbx; push rdi;
    // sub rsp, 0x30; call; mov rcx, [the Tavern's scene]; mov edi, 1; mov dl, dil; call.
    internal const string TavernExitPattern = "48 89 5C 24 08 57 48 83 EC 30 E8 ?? ?? ?? ?? 48 8B 0D ?? ?? ?? ?? BF 01 00 00 00 40 8A D7 E8";
    // The Tavern screen isn't hidden first. 0x1D1EAC hides an addon (its root node at +0x18); the Tavern screen
    // ([[0x3CD9DA8] + 0x10] + 0x148) is an agent, UIAgentFFTOBar, whose +0x10/+0x18/+0x20 is its vector of addons
    // (0x1D16C4 pushes them), so +0x18 is that vector's end and the call read the heap past it as a node. Mostly that
    // memory's +0x4A was 0 and nothing happened; otherwise it walked garbage and the game closed, an access
    // violation at exe+0x3F9DA9 under 0x3F93F8 (a tester's report on 0.9.113, 2026-12-13: "sometimes when I try to
    // accept Rendezvous missions"). The exit below closes the Tavern without it, as the tests filmed.
    private static delegate* unmanaged<int, long, void> _tavernPanel;
    private static delegate* unmanaged<void> _tavernExit;
    /// <summary>The town's entry (0x344B68, the location; the Tavern's exit calls it at +0xE9): the town menu set up
    /// and its state pushed. Passed over while a mission leaves the Tavern (<see cref="_skipTownEntry"/>).</summary>
    private static delegate* unmanaged<uint, void> _townEntry;
    private static bool _skipTownEntry;
    internal const int TownEntryCall = 0xE9;
    internal static bool CanLeaveTavern => _tavernPanel != null && _tavernExit != null && _townEntry != null;

    private static void FindTavernExit(Game game)
    {
        var image = game.Image;
        try
        {
            _tavernPanel = (delegate* unmanaged<int, long, void>)image.FindUnique(TavernPanelPattern);
            var exit = image.FindUnique(TavernExitPattern);
            _tavernExit = (delegate* unmanaged<void>)exit;
            var call = exit + TownEntryCall;
            var entry = *(byte*)call == 0xE8 ? GameImage.Rip(call, 1, 5) : 0;
            if (entry == 0 || (*(uint*)entry & 0xFFFFFF) != 0xC48B48) // mov rax, rsp
                throw new InvalidDataException("the Tavern's exit doesn't call the town's entry where expected");
            _townEntry = (delegate* unmanaged<uint, void>)game.Hooks.Hook(
                entry, (nint)(delegate* unmanaged<uint, void>)&TownEntry, "the town's entry");
        }
        catch (Exception e)
        {
            _tavernPanel = null;
            _log.Info($"remixed scenarios: missions close the Tavern with Back before they start ({e.Message})");
        }
    }

    [UnmanagedCallersOnly]
    private static void TownEntry(uint location)
    {
        if (_skipTownEntry)
        {
            _log.Info($"missions: the town's menu not reopened at location {location}: the Tavern is left for the battle");
            return;
        }
        _townEntry(location);
    }

    private static string WorldStack()
    {
        var depth = *WorldDepth;
        return $"depth {depth}, states {string.Join(",", Enumerable.Range(0, Math.Clamp(depth, 0, 8)).Select(i => WorldStates[i]))}, "
               + $"world flags 0x{*_flags:X}";
    }

    /// <summary>A mission accepted in the Tavern starts its battle from there in one world frame, not backing out
    /// through the Tavern's screens: its text panel closes, the rumor list's state
    /// comes off the world map's stack and the Tavern state's own exit runs (0x2D50E4) with the town's menu not set up
    /// again and the Missions list's texts and filter put back (as the Tavern's farewell does), then the battle starts as a story event does, with the cut (<see cref="WorldStartMode"/>; the map's spin
    /// needs the map drawn, which it isn't behind a town). Without the exit the Tavern's screen came back over the
    /// battle and formation. If the stack isn't the map's alone after it, the Tavern is closed with Back instead.</summary>
    private static void LeaveTavern(int accepted)
    {
        Leaving = -1;
        var screen = TavernStorage.BarScreenObject();
        _log.Info($"missions: leaving the Tavern for the battle ({WorldStack()}, the Tavern screen 0x{screen:X} in state "
                  + $"{(screen == 0 ? -1 : *(int*)(screen + 0x98))})");
        _tavernPanel(-1, -1);
        TavernStorage.ListLeft(); // as the Tavern's farewell, which this leave doesn't pass through, does
        if (*WorldDepth > 0 && WorldStates[*WorldDepth - 1] == RumorListState)
        {
            *WorldDepth -= 1;
            *_flags &= ~4u;
        }
        if (*WorldDepth > 0 && WorldStates[*WorldDepth - 1] == TavernMenuState)
        {
            _skipTownEntry = true;
            try
            {
                _tavernExit();
            }
            finally
            {
                _skipTownEntry = false;
            }
        }
        if (*WorldDepth != 1 || WorldStates[0] != MapState)
        {
            _log.Error($"missions: the Tavern's exit didn't leave the map alone ({WorldStack()}); closing it with Back instead");
            CloseForAcceptedMission(accepted);
            return;
        }
        StartPosting(accepted, WorldStartMode);
    }

    private static void StartPosting(int accepted, int mode)
    {
        _watch = WatchLines;
        // As ReMixed's Bonus Content does for whichever entry it starts: the Depths read it (FromTheMenu), and
        // the missions clear it as they open. Off for the Depths with the ending left open (EndingLeftOpen).
        var fromTheMenu = PostingFromTheMenu(Postings[accepted].Rumor);
        Nemesis.SetVariable(FromTheMenu, fromTheMenu, 0);
        if (fromTheMenu == 0)
            _log.Info($"remixed scenarios: the ending was left open, so scenario 0x{Postings[accepted].Scenario:X} "
                      + "starts as the ending's own visit to the Depths (New Game+, Continue+, Regular Ending)");
        Begin(Postings[accepted].Scenario, mode);
    }

    private static bool AcceptedBackDue(ref int lastFrame, ref int lastState)
    {
        var depth = *WorldDepth;
        if (depth is < 2 or > 3)
            return false;
        var state = WorldStates[depth - 1];
        if (state is not (RumorListState or TavernMenuState or 4) ||
            (state == lastState && WorldFrames - lastFrame < AcceptedBackInterval))
            return false;
        lastFrame = WorldFrames;
        lastState = state;
        return true;
    }
    /// <summary>The tavern's rumor list (the bar screen's +0x70), as its last event named it (<see cref="BarListEvent"/>):
    /// the cursor's entry at <see cref="ListCursorAt"/>, the entries (16 bytes each, the rumor first) from the vector at
    /// <see cref="ListEntriesAt"/> (begin, end), as the list's cursor move (0x19FD0C) reads them.</summary>
    internal static nint RumorList;
    /// <summary>The Tavern screen that owns <see cref="RumorList"/>. Dispatch Missions uses it to leave the rumor
    /// posting for the remaster's native dispatch UI without starting the old battle-event menu.</summary>
    internal static nint BarScreen;
    /// <summary>A Tavern screen whose Dispatch Missions posting was chosen. Rumors must finish its native close
    /// transition before the same screen can enter the separate dispatch view.</summary>
    private static nint PendingDispatchScreen;
    internal const int ListCursorAt = 0xC0, ListEntriesAt = 0x3E8, ListEntryBytes = 16;
    /// <summary>The world map's states (the top of its stack, <see cref="WorldStates"/>): 0 the map itself (at depth 1),
    /// 6 a tavern's rumor list (at depth 3, over the tavern's menu, 5, which replaces the town's, 4).</summary>
    internal const int MapState = 0, TavernMenuState = 5, RumorListState = 6;
    internal const int StoryProgress = 0x6E, NoProgress = 0xFFFF;
    private const int SideChapter = 0x2EC;

    /// <summary>
    /// ReMixed's mark of a game played to its end (a tester's idea on 0.9.45: New Game+ posts every mission, and the
    /// Treasure Wheel offers its late-game prizes, from the start). ReMixed's Depths of Murond (0x0A3) set it with its
    /// missions' unlocks (flags 0x1A4, 0x1B0-0x1B3) as the hub opens, and its New Game+ clears the story's flags but
    /// not 0x1A4-0x1FB, so a ReMixed New Game+ starts with every mission it had unlocked; nothing of ReMixed's reads
    /// 0x1BB, and no event of the remaster's names it. The remaster's own New Game+ (the title's, from a cleared save)
    /// starts the event flags afresh, so the mod sets 0x1BB while the remaster says the game is a New Game+
    /// (<see cref="SyncNewGamePlus"/>), and every posting is unlocked by it (<see cref="Unlocked"/>). The build has the
    /// events' reads of a mission's unlock (the Wheel's stage, Be A Beta's loot) read it too (build_mod.py
    /// mission_unlock_reads).
    /// </summary>
    internal const int ClearedFlag = 0x1BB;

    /// <summary>The new game's start of the party's goods (0x2842CC): New Game+ keeps the last game's, a new game gets
    /// the starting items. It reads the GameFlowManager's ([0x3CD9DE0]) New Game+ byte, in the bank its +0x10 bit 0
    /// picks (+0x5B, or +0xAB), as the saves do (0x218F78 writes it into a slot's summary, +0x11E, which the save
    /// list's clear mark reads as == 1; a slot keeps the manager's +0x18-0x67 at +0x9460, so +0x94A3 holds it).
    /// mov rax, [the manager]; test byte [rax+0x10], 1; je; mov cl, [rax+0xAB]; jmp; mov cl, [rax+0x5B]; test cl, cl;
    /// jne; mov dword [the goods], ...</summary>
    internal const string NewGamePlusPattern =
        "48 8B 05 ?? ?? ?? ?? F6 40 10 01 74 08 8A 88 AB 00 00 00 EB 03 8A 48 5B 84 C9 75 ?? C7 05";
    internal const int FlowBanks = 0x10, NewGamePlusAt = 0x5B, OtherNewGamePlusAt = 0xAB;
    /// <summary>The GameFlowManager's pointer (from <see cref="NewGamePlusPattern"/>; 0 if not found).</summary>
    internal static nint FlowManagerAt;
    private static bool _newGamePlusNoted;

    /// <summary>Whether the GameFlowManager says the game is a New Game+ (its byte == 1, as the save list reads it).</summary>
    internal static bool NewGamePlus(nint manager) =>
        manager != 0 && *(byte*)(manager + ((*(byte*)(manager + FlowBanks) & 1) != 0 ? OtherNewGamePlusAt : NewGamePlusAt)) == 1;

    /// <summary>The cleared byte beside the New Game+ one (the manager's +0x57, or +0xA7 in its other bank; a save's
    /// summary +0x119): set as the clear save is made (0x20xxxx, flag 0xF), and what the title's New Game+ list asks of
    /// a slot (0x185D1C; it doesn't ask that the slot isn't a New Game+ itself, so the remaster's own loops too).</summary>
    internal const int ClearedAt = 0x57, OtherClearedAt = 0xA7;

    /// <summary>The GameFlowManager as the title's New Game+ leaves it when it starts (0x21DE98: flag 0xF off, flag 0x13
    /// on): not a cleared game any more, and a New Game+. For ReMixed's own New Game+, begun in the Depths of Murond
    /// with no title screen between (<see cref="DepthsNewGamePlus"/>).</summary>
    internal static void MarkNewGamePlus(nint manager)
    {
        var other = (*(byte*)(manager + FlowBanks) & 1) != 0;
        *(byte*)(manager + (other ? OtherClearedAt : ClearedAt)) = 0;
        *(byte*)(manager + (other ? OtherNewGamePlusAt : NewGamePlusAt)) = 1;
    }

    /// <summary>On the world map: a New Game+ has ReMixed's mark of a finished game (<see cref="ClearedFlag"/>), so its
    /// missions are posted and the Wheel's reads find them unlocked. Never cleared here: ReMixed's Depths set it too.</summary>
    private static void SyncNewGamePlus()
    {
        if (FlowManagerAt == 0 || Nemesis.GetVariable == null || Nemesis.SetVariable == null
            || !NewGamePlus(*(nint*)FlowManagerAt) || Nemesis.GetVariable(ClearedFlag) != 0)
            return;
        Nemesis.SetVariable(ClearedFlag, 1, 0);
        if (!_newGamePlusNoted)
        {
            _newGamePlusNoted = true;
            _log.Info($"remixed scenarios: a New Game+: flag 0x{ClearedFlag:X} set, every mission posted");
        }
    }

    // WorldMapProgressInfo.Caption lookup (0x15E0FC). The world-map banner's caller selects a vanilla
    // GameProgress row, whose caption can describe a different chapter while 1-A is active.
    private const string WorldCaptionPattern =
        "48 89 5C 24 08 55 56 57 48 83 EC 40 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 44 24 30 41 8B D8 8B EA 85 D2";
    private static delegate* unmanaged<nint, int, int, byte*> GameWorldCaption;
    private static readonly Dictionary<int, byte[]> SideChapterCaptions = [];
    /// <summary>The last objective line told in the log: the story's progress in 1-A, its complement outside.</summary>
    private static int _captioned = int.MinValue;
    /// <summary>Per ReMixed event: the remaster's message number for its message 0 (its first line's Id less 0x40001
    /// plus 1), and how many it has.</summary>
    internal static readonly Dictionary<int, (int Base, int Count)> Messages = [];
    /// <summary>The remaster's scenarios handed on elsewhere: (a scenario of the remaster's, the one it goes on to, the
    /// mode), from the file. The remaster's end of chapter 1 (0x05A) goes on to ReMixed's offer of side chapter 1-A (its
    /// 0x0EC as the mod numbers it), which asks in a menu, as ReMixed does: declining goes on to chapter 2. The funeral
    /// (<see cref="Funeral"/>) goes on to the Depths of Murond, and <see cref="RegularEnding"/> gets the world map's
    /// word (<see cref="InstallEnding"/>).</summary>
    internal static readonly List<(int From, int To, int Mode)> Offers = [];
    /// <summary>The postings that visit the Depths of Murond rather than start a mission (the build's VISITS): their
    /// rumors, which get their own question (<see cref="MissionPrompt"/>).</summary>
    internal static readonly HashSet<int> Visits = [];

    /// <summary>
    /// The end of the game. The remaster's scenario end (0x23987C) ends the game after the funeral, scenario 0x147
    /// (event 327): var 0x27 = 0x147 returns game mode 0x13, the staff roll and the clear save (0x2D3FA0 with
    /// [0xD3A848] = 3), before it reads the scenario's word. Vanilla's BATTLE.BIN does the same (0x80142EB4), and ReMixed
    /// turned its 0x147 to 0xFFFF, so its funeral hands on by its record to the Depths of Murond (0x0A2) and the
    /// Depths' Regular Ending sets var 0x27 to 0xFFFF for the staff roll. The port's test is turned to
    /// <see cref="RegularEnding"/>, the number the build gives the Regular Ending (0xFFFF would index past the words'
    /// table, which the end reads first), and the funeral's word to the Depths (an offer from the file).
    /// </summary>
    internal const int Funeral = 0x147, RegularEnding = 0x1B8;
    /// <summary>ReMixed's "came from the menu" (flag 0x2D0): its Bonus Content sets it for whichever entry it starts
    /// (WORLD 0x8013E5E8) and its funeral clears it; the Depths read it.</summary>
    internal const int FromTheMenu = 0x2D0;
    /// <summary>The funeral's setup. The remaster's funeral is one setup of two scenarios: 0x146, whose own event (326)
    /// is empty, sets the graveyard up, and the game loads <see cref="Funeral"/>'s event (327) in it, with var 0x27
    /// 0x147 by its end (the scenario end's test). So the scenario setup never sees 0x147, where "came from the menu"
    /// was to be cleared: with the flag left set (the tavern's scene and a posting set it) the Depths' welcome showed
    /// its credits unasked and went back to the world map, with no New Game+, Continue+ or Regular Ending, Orbonne
    /// gone and nothing to do (a tester's New Game+ clear, 2026-12-02: "there's no new game ++?"). It's cleared as the
    /// funeral sets up and as its event loads (<see cref="FuneralEvent"/>), as ReMixed's own funeral's last lines do.</summary>
    internal const int FuneralSetup = 0x146;
    /// <summary>The story as the funeral leaves it (the remaster's event 327, as ReMixed's 0x07C): progress 0x63 and the
    /// final sequence's flag off (Orbonne and its road hidden with it). The Depths' Continue+ sets the flag again and
    /// their New Game+ starts the progress over, so the two together on the world map mean the ending was played and
    /// the Depths' menu never chosen from (<see cref="EndingLeftOpen"/>).</summary>
    internal const int EndedProgress = 0x63, FinalSequence = 0x9F;

    /// <summary>Whether a scenario or event is the funeral's: its setup (and that scenario's empty event) or the scene.</summary>
    internal static bool FuneralEvent(int number) => number == FuneralSetup || number == Funeral;

    /// <summary>The ending played, and the party on the world map without a choice made at the Depths' menu: a save
    /// the fault above left there. For it the tavern lists the Depths' two postings whatever is unlocked
    /// (<see cref="Unlocked"/>), and they start as the ending's own visit does, "came from the menu" off
    /// (<see cref="PostingFromTheMenu"/>): the welcome goes on to the Depths, whose menu has New Game+, Continue+ and
    /// Regular Ending.</summary>
    internal static bool EndingLeftOpen() =>
        ReadVariable(StoryProgress) == EndedProgress && ReadVariable(FinalSequence) == 0;

    /// <summary>"Came from the menu" for a posting as it starts: on, as ReMixed's Bonus Content sets it for whichever
    /// entry it starts, and off for one of the Depths' taken with the ending left open.</summary>
    internal static int PostingFromTheMenu(int rumor) => Visits.Contains(rumor) && EndingLeftOpen() ? 0 : 1;

    private static void ClearFromTheMenu(string when)
    {
        if (!_endingMoved || Nemesis.GetVariable(FromTheMenu) == 0)
            return;
        Nemesis.SetVariable(FromTheMenu, 0, 0);
        _log.Info($"remixed scenarios: flag 0x{FromTheMenu:X} cleared as {when}");
    }
    // The scenario end's test: call the variable getter (var 0x27); cmp eax, 0x147; jne; mov eax, 0x13.
    internal const string EndingTestPattern = "E8 ?? ?? ?? ?? 3D 47 01 00 00 75 0A B8 13 00 00 00";
    internal static nint EndingTestAt;
    private static bool _endingMoved;

    /// <summary>
    /// Scenarios whose 16 units come from the mod's file (the build's, past ENTD4's free slots): the mod's scenario ->
    /// its records (unmanaged, <see cref="EntryBytes"/>). Their records name one kept slot; the battle setup gets a
    /// scenario's units from <see cref="EntryRecords"/> (0x28416C: the entry in [0x1856930], the data of the ENTD file
    /// the setup loaded for it in [0x1856938]), which the setup (0x30428C) hands to the unit making (0x27128C), and
    /// the join after a battle (0x2841D0) reads too.
    /// </summary>
    internal static readonly Dictionary<int, nint> OwnEntries = [];

    // Be A Beta's alternate cast (OronJoker's last build in every build slot) is optional in the data. Roll once per
    // setup so every read sees the same cast.
    private static int _betaScenario = -1, _betaCameoOneIn;
    private static readonly List<(int Actor, nint Records)> BetaCameos = [];
    private static byte* _betaCameoEntry;

    /// <summary>
    /// The units a map reload (event instruction 0x4C: the map again, and battle units 0-15 from the entry var 0x32
    /// names) brings in where ReMixed's code set var 0x32 to one of its own entry numbers, which the port keeps
    /// elsewhere: (the mod's scenario, the entry asked) -> its records (the build's MAP_RELOAD). 0x0F4's town scene
    /// (the mod's 0x1FF) reloads with its battle's entry, ReMixed's 0x1DB, for the armory's line by 0x90, Agrias; the
    /// port's slot 0x1DB is one of Brave Story's rounds, so the reload brought no 0x90 and her box no face (a tester on
    /// 0.9.22). <see cref="EntryRecords"/> looks here first, by the entry the setup is reading ([0x1856930]).
    /// </summary>
    internal static readonly Dictionary<(int Scenario, int Entry), nint> ReloadEntries = [];
    /// <summary>The entry the battle setup is reading ([0x1856930], var 0x32 as the setup took it).</summary>
    internal static int* EntryAsked;
    private static readonly HashSet<(int, int)> ReloadEntriesNoted = [];

    // The bar's check of a rumor (0x36F53C: its Gossip row's situation and "always" byte, then the town's bit and flag
    // 0x2D1 + the rumor): mov [rsp+8], rbx; mov [rsp+0x10], rsi; push rdi; sub rsp, 0x20; movsxd rdi, ecx; mov esi, edx;
    // mov edx, edi; mov ecx, 0xB5 (the Gossip table); call (its row).
    internal const string RumorShownPattern =
        "48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 20 48 63 F9 8B F2 8B D7 B9 B5 00 00 00 E8";
    internal static nint RumorShownAt;
    private static delegate* unmanaged<int, int, byte> GameRumorShown;
    // The bar's handler of its lists' events (0x19D548, the tavern screen's: rcx the screen, rdx the list's node, r8d the
    // event, r9d the entry; the rumor list is the screen's +0x70, the same node when their +0x20 ids match), at +0x30:
    // mov rsi, rcx; mov [rsp+0x30], rcx; mov rcx, [rcx+0x70]; xor ebx, ebx; movsxd r14, r9d; mov r13, rdx;
    // lea rdx, [the rumors' marks]; mov edi, r8d; test rcx, rcx.
    internal const string BarListEventPattern =
        "48 8B F1 48 89 4C 24 30 48 8B 49 70 33 DB 4D 63 F1 4C 8B EA 48 8D 15 ?? ?? ?? ?? 41 8B F8 48 85 C9";
    internal static nint BarListEventAt;
    private static delegate* unmanaged<nint, nint, int, int, int, void> GameBarListEvent;
    /// <summary>The rumors' unread marks (0x11A7299 + 2 × rumor, saved; the handler's lea at +0x44 names 0x11A7280): the
    /// bar sends event 0 for a rumor shown while its mark is set, and clears it.</summary>
    internal static byte* RumorUnread;

    /// <summary>
    /// Hand-offs by Ramza's name (roster slot 0's, +0xDC, UTF-8): (the remaster's scenario, the mod's it hands on to
    /// instead, the mode, the names). As the scenario starts (<see cref="Setup"/>) its word (<see cref="SetHandOff"/>)
    /// goes to the mod's for one of the names, else back to its own: ReMixed's Algus campaign starts from the remaster's
    /// opening (scenario 2) for a Ramza named "Algus" or "Argath".
    /// </summary>
    internal static readonly List<(int From, int To, int Mode, string[] Names)> NamedHandOffs = [];
    private static readonly Dictionary<int, (int To, int Mode)> OwnHandOffs = [];
    private static byte* _roster;
    internal const int RosterNameAt = 0xDC, NameBytes = 0x40;
    internal const int EntryBytes = 16 * 40;
    internal const string EntryRecordsPattern =
        "8B 05 ?? ?? ?? ?? 85 C0 74 56 83 3D ?? ?? ?? ?? 00 75 4D 3D 00 02 00 00 7C 18 05 00 FE FF FF";
    internal static nint EntryRecordsAt;
    private static delegate* unmanaged<byte*> GameEntryRecords;
    private static readonly HashSet<int> OwnEntriesNoted = [];
    /// <summary>The event the runner has loaded ([0x782A94], set after the event loader).</summary>
    internal static int* RunningEvent;
    private static readonly HashSet<int> MovedNoted = [];
    private static byte[]? _presets;
    private static nint _sets, _records;
    private static uint* _flags, _heldNow, _heldBefore;
    /// <summary>The two pads' records the world map's button function reads (+2 and +3 of each, active low), and buttons
    /// a test holds there for a few frames (Harness's worldpad).</summary>
    private static byte** _pad1, _pad2;
    internal static volatile uint InjectHeld;
    internal static volatile int InjectFrames;
    private static Log _log = null!;
    internal static delegate* unmanaged<long> GameSetup;
    internal static delegate* unmanaged<void> GameButtons;
    internal static delegate* unmanaged<int, void> GameLoadEvent;
    /// <summary>An event instruction's unit lookup (0x226A18: ecx the id; the battle events' copy, which their runner
    /// 0x23A868 and their box layout 0x221C00 call): by battle id (0x27260C), else for a sprite set (1-0x49) the
    /// formation's unit of it (0x272538, battle id 0x78-0x7C). The world events have a copy of their own (0x2DE204),
    /// the second match of the pattern.</summary>
    internal const string UnitLookupPattern = "48 8B C4 48 89 58 18 88 50 10 41 56 48 83 EC 20 83 60 08 00 48 8D 50 08 8B D9 E8";
    internal static delegate* unmanaged<uint, byte, ulong> GameUnitLookup;
    internal static nint UnitLookupAt;
    private static int _lookupsAliased;
    /// <summary>Breadcrumbs while one of ReMixed's scenarios starts (the first tests crashed after its units were
    /// built): each file the game reads and each event it loads, up to <see cref="WatchLines"/> lines.</summary>
    private static int _watch;
    private const int WatchLines = 60;
    private static readonly HashSet<uint> SeenButtons = [];
    /// <summary>A scenario the autopilot (a test run) asks for: the world map's next frame starts it.</summary>
    internal static int Requested;
    /// <summary>For the harness: the scene a requested scenario's start notes as seen (var 0x3E), so a scene-first battle
    /// (MenuBattles) starts at its battle's run. Set as the request starts, after the world map's stale-note clear.</summary>
    internal static int RequestedNote;
    /// <summary>For the harness: the event the next event load takes instead of the game's choice (-1 none), once. A
    /// requested stock scenario sets up its own map and units, but the game loads another event for it (0x95, the
    /// remaster's Lionel-in-sight scene, loaded event 2, the prologue, and crashed; seen on the PC, 2026-11-18).</summary>
    internal static int RequestedEvent = -1;
    /// <summary>For the harness (<c>randombattle MAP ENTRY</c>): the next random battle's map and battle entry (-1 none),
    /// once. A random battle's setup reads them from var 0x33 and var 0x32, which the world map's encounter sets, so a
    /// random battle from the test saves' Mandalia Plains can be fought on any battleground's map (Mount Bervenia's 75,
    /// entries 0x25-0x2C, which a chapter 1 save can't roll).</summary>
    internal static int RandomBattleMap = -1, RandomBattleEntry = -1;
    /// <summary>A note the harness set, held from the stale-note clear until the scenario's setup has read it.</summary>
    private static int NoteHeld;
    /// <summary>An event phase the private harness asks the battle condition walker to run. The walker consumes both
    /// on the game thread, so the ordinary loader and interpreter run it; only its in-battle condition is bypassed.</summary>
    private static int _requestedEventPhase;
    /// <summary>The battle entries the added scenarios name (+7), for the breadcrumbs.</summary>
    internal static readonly HashSet<int> EntriesUsed = [];
    private static delegate* unmanaged<int, int, int, int, int, long> _check;
    private static int* _walkBusy, _walkBusy2;
    private static nint* _walkState;
    private static sbyte* _recordLengths;
    private static byte* _battleUnits;
    // A plain-victory set can be walked during a split battle's black setup transition, before its ENTD units have
    // reached the battle array. An empty array is not a victory: arm the condition only after this setup has exposed
    // at least one enemy record. This also protects event-spawned battles such as Brave Story's first round.
    private static bool _victorySawEnemy;
    internal static nint WalkAt, CheckAt;
    /// <summary>World-map frames seen (the autopilot waits for them).</summary>
    internal static volatile int WorldFrames;

    /// <summary>Which of the bar's rumors the list shows (<see cref="RumorShown"/>): all (outside the Tavern's lists),
    /// only the rumors (its Rumors button) or only ReMixed's mission postings (its Missions button, asked 2026-11-18).
    /// TavernStorage sets it as a button is chosen and clears it as the Tavern's menu comes back.</summary>
    internal static volatile int RumorFilter;
    internal const int AllRumors = 0, RumorsOnly = 1, MissionsOnly = 2;
    /// <summary>The Tavern screen's state while its rumor list is up (its +0x98).</summary>
    internal const int RumorListBarState = 2;

    /// <summary>Whether any of ReMixed's missions is posted (Dispatch Missions' posting aside, which is never listed).</summary>
    internal static bool AnyMissionPosted =>
        Postings.Exists(p => p.Scenario != TavernStorage.DispatchScenario && Unlocked(p));

    /// <summary>Whether ReMixed has unlocked Dispatch Missions: its posting's unlock (<see cref="Unlocked"/>).</summary>
    internal static bool DispatchUnlocked =>
        Postings.Exists(p => p.Scenario == TavernStorage.DispatchScenario && Unlocked(p));

    /// <summary>Queue the native Dispatch screen from the stable Tavern menu. It runs in <see cref="Buttons"/> on the
    /// game thread, just like the player-facing posting, without opening and scrolling through Rumors first.</summary>
    internal static string RequestDispatchForHarness(string kind, int story, int month)
    {
        if (WorldDepth == null || WorldStates == null || *WorldDepth != 2
            || WorldStates[1] != TavernMenuState || (*_flags & 4) != 0 || BarScreen == 0)
            return "error: dispatch requires the stable Tavern menu";
        Nemesis.SetVariable(0x6F, Math.Clamp(story, 0, 0x10), 0);
        Nemesis.SetVariable(0x2E, Math.Clamp(month, 1, 12), 0);
        var selected = TavernStorage.SetHarnessKind(kind);
        PendingDispatchScreen = BarScreen;
        return $"queued Dispatch Missions ({selected}, story {Math.Clamp(story, 0, 0x10)}, month {Math.Clamp(month, 1, 12)})";
    }

    /// <summary>The replay screen's start of a scenario (0x2D28C8): var 0x1FC = 1, var 0x27 = the scenario, then the change
    /// of mode its replay screen uses. Not used to start ReMixed's scenarios any more (see <see cref="Begin"/>); kept as a
    /// landmark the offline check finds.</summary>
    internal static delegate* unmanaged<int, byte, void> StartScenario;

    /// <summary>The world map's start of a story event (0x247E10, what its conditions' type 25 action leads to on
    /// arrival): var 0x27 = the event in <see cref="WorldEvent"/>[n], then its state 0x23 (0x2CC2E0) with the mode in
    /// <see cref="WorldMode"/> (2 cuts straight to the event, as most of the remaster's starts do).</summary>
    internal static delegate* unmanaged<int, void> WorldStart;
    internal static int* WorldEvent, WorldMode, WorldDepth, WorldStates;
    internal const int WorldStartMode = 2;
    // push rbx; sub rsp, 0x20; movsxd rbx, ecx; call; mov eax, [depth]; lea rcx, [image]; and dword [..], 0; dec eax;
    // movsxd rdx, eax; imul rax, rdx, 0x5C (0x247E10).
    internal const string WorldStartPattern =
        "40 53 48 83 EC 20 48 63 D9 E8 ?? ?? ?? ?? 8B 05 ?? ?? ?? ?? 48 8D 0D ?? ?? ?? ?? 83 25 ?? ?? ?? ?? 00 FF C8 48 63 D0 48 6B C2 5C";

    // mov r9d, [the running event]; xor ebx, ebx; test r9d, r9d; js; lea rcx, [scenarios] (0x20DFAE).
    internal const string ScenariosPattern = "44 8B 0D ?? ?? ?? ?? 33 DB 45 85 C9 0F 88 ?? ?? ?? ?? 48 8D 0D";
    // mov rax, [formations]; lea rcx, [rdx+rdx*2]; mov ecx, [rax+rcx*4]; neg ecx; mov ecx, 0x1FE (0x2FB680).
    internal const string FormationsPattern = "48 8B 05 ?? ?? ?? ?? 48 8D 0C 52 8B 0C 88 F7 D9 B9 FE 01 00 00";
    // mov [rsp+8], rbx; mov [rsp+0x10], rsi; push rdi; sub rsp, 0x20; movzx ebx, dl; mov edi, ecx; mov esi, 1;
    // mov ecx, 0x1FC; mov edx, esi; call; mov edx, edi; lea ecx, [rsi+0x26] (0x2D28C8).
    internal const string StartPattern =
        "48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 20 0F B6 DA 8B F9 BE 01 00 00 00 B9 FC 01 00 00 8B D6 E8 ?? ?? ?? ?? 8B D7 8D 4E 26";

    // push rbx, rbp, rsi, rdi, r12-r15; sub rsp, 0x68; mov edi, 0x64 (var 100); mov ecx, edi; call (0x2FB7C8).
    internal const string SetupPattern =
        "40 53 55 56 57 41 54 41 55 41 56 41 57 48 83 EC 68 BF 64 00 00 00 8B CF E8";
    // The battle's own run (0x210AF0), before its setup: cmp [how it starts], esi (1); jne; call 0x257354 (the mid-battle
    // save read into the battle's block); call 0x2CE5C8 (vars 0x27, 0x32, 0x33 and the date out of it); or ebx, -1
    // (0x210C44).
    internal const string BattleStartPattern = "39 35 ?? ?? ?? ?? 75 0A E8 ?? ?? ?? ?? E8 ?? ?? ?? ?? 83 CB FF";
    // The rest of that save put back after the setup (0x2CE7A8): lea rax, [the variables]; lea rcx, [the save's copy of
    // them]; lea edx, [rsi+7]; lea ebx, [rsi+0x7F]; movups xmm0, [rcx] (0x2CE7F2).
    internal const string SavedVariablesPattern =
        "48 8D 05 ?? ?? ?? ?? 48 8D 0D ?? ?? ?? ?? 8D 56 07 8D 5E 7F 0F 10 01";
    // The event loader (0x2340A4): ... mov edi, 2; lea rbp, [the event buffer]; mov esi, ecx; mov r13d, 0x2800.
    internal const string LoadEventPattern =
        "48 83 EC 30 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 44 24 28 BF 02 00 00 00 48 8D 2D ?? ?? ?? ?? 8B F1 41 BD 00 28 00 00";
    // mov r10d, [the party's location]; lea rcx, [..]; test byte [rcx-4], 4; je; cmp r10d, -1 (0x2D4D19).
    internal const string PartyLocationPattern = "44 8B 15 ?? ?? ?? ?? 48 8D 0D ?? ?? ?? ?? F6 41 FC 04 74 11 41 83 FA FF";
    /// <summary>The world-map location the party stands on.</summary>
    internal static int* PartyLocation;

    // The world's buttons (0x2CC9C0): test byte [flags], 4; not r8d; mov [held before], r8d; je; xor edx, edx;
    // mov [held], edx; jmp; not edx; mov [held], r8d; and edx, r8d; mov [pressed], edx.
    internal const string WorldButtonsPattern =
        "F6 05 ?? ?? ?? ?? 04 41 F7 D0 44 89 05 ?? ?? ?? ?? 74 0A 33 D2 89 15 ?? ?? ?? ?? EB 0C F7 D2 44 89 05 ?? ?? ?? ?? 41 23 D0 89 15";

    internal static byte* Scenarios, Formations;
    /// <summary>The formations ReMixed's file put in the table: theirs carry a preset group at +9 (<see cref="PresetGroups"/>).</summary>
    internal static readonly HashSet<int> AddedFormations = [];
    /// <summary>For the offline check: the hooked setup and the world's flags and buttons.</summary>
    internal static nint SetupAt, ButtonsAt, LoadEventAt;
    internal static nint WorldFlags => (nint)_flags;
    internal static nint WorldHeld => (nint)_heldNow;
    internal static nint WorldHeldBefore => (nint)_heldBefore;
    /// <summary>The controller buttons newly held this world-UI frame. Native menus sometimes consume their own
    /// pressed word before a mod hook can observe it, so Dispatch uses this non-consuming edge as a fallback.</summary>
    internal static uint NewlyHeldButtons => _heldNow == null || _heldBefore == null ? 0 : *_heldNow & ~*_heldBefore;

    public static void Install(Game game, JsonElement sideChapterObjectives, JsonElement battleObjectives = default)
    {
        var image = game.Image;
        _log = game.Log;
        var scenarios0 = image.FindUnique(ScenariosPattern);
        Scenarios = (byte*)GameImage.Rip(scenarios0 + 0x12, 3, 7);
        RunningEvent = (int*)GameImage.Rip(scenarios0, 3, 7);
        Formations = (byte*)image.Pointer(*(nint*)GameImage.Rip(image.FindUnique(FormationsPattern), 3, 7));
        StartScenario = (delegate* unmanaged<int, byte, void>)image.FindUnique(StartPattern);
        // The world's start (0x247E10): the depth of its state stack at +0xE, the event at +0x49 (image-relative, by
        // n), the mode at +0x5A, then its call of 0x2CC2E0, which writes state 0x23 into the state array at +0xF8.
        var world = image.FindUnique(WorldStartPattern);
        var push = GameImage.Rip(world + 0x60, 1, 5);
        if ((*(uint*)(world + 0x49) & 0xFFFFFF) != 0x99948B || *(ushort*)(world + 0x5A) != 0x0D8B || *(byte*)(world + 0x60) != 0xE8
            || *(uint*)(push + 0xF8) != 0x9084C741 || *(int*)(push + 0x100) != 0x23)
            throw new InvalidDataException("the world map's start of an event isn't laid out as this DLL expects");
        WorldStart = (delegate* unmanaged<int, void>)world;
        WorldDepth = (int*)GameImage.Rip(world + 0xE, 2, 6);
        WorldEvent = (int*)(image.ImageStart + *(int*)(world + 0x4C));
        WorldMode = (int*)GameImage.Rip(world + 0x5A, 2, 6);
        WorldStates = (int*)(image.ImageStart + *(int*)(push + 0xFC));
        if (Id(Scenarios) != 1 || *(ushort*)(Formations + FormationSize + FormationId) != 1)
            throw new InvalidDataException("the scenario or formation table isn't the one this DLL expects");


        PartyLocation = (int*)GameImage.Rip(image.FindUnique(PartyLocationPattern), 3, 7);

        var buttons = image.FindUnique(WorldButtonsPattern);
        _flags = (uint*)GameImage.Rip(buttons, 2, 7);
        // The buttons held, kept every frame (mov [rip+X], r8d at +0xA) even while a menu clears the pressed word, and
        // the word before them (mov [rip+X], edx at the function's +0x14).
        _heldNow = (uint*)GameImage.Rip(buttons + 0xA, 3, 7);
        _heldBefore = (uint*)GameImage.Rip(buttons - 0x40 + 0x14, 2, 6);
        _pad1 = (byte**)GameImage.Rip(buttons - 0x40, 3, 7);
        _pad2 = (byte**)GameImage.Rip(buttons - 0x40 + 7, 3, 7);
        (_sets, _records) = EventTables.ConditionTables(image);
        if (Nemesis.GetVariable == null)
            Nemesis.FindVariables(image);
        HookResults(image);
        // The walker (0x2391C4) holds the conditions pattern at +0x53: its flags at +0xF and +0x18, its state at +0x43,
        // the checker's call at +0x96, the record lengths (image-relative) at +0xA3.
        WalkAt = image.FindUnique(EventTables.ConditionsPattern) - 0x53;
        if (*(uint*)WalkAt != 0x245C8948 || *(byte*)(WalkAt + 0x96) != 0xE8 || *(ushort*)(WalkAt + 0x9F) != 0xBE0F)
            throw new InvalidDataException("the condition walker isn't laid out as this DLL expects");
        _walkBusy = (int*)GameImage.Rip(WalkAt + 0xF, 2, 7);
        _walkBusy2 = (int*)GameImage.Rip(WalkAt + 0x18, 2, 6);
        _walkState = (nint*)GameImage.Rip(WalkAt + 0x43, 3, 7);
        CheckAt = GameImage.Rip(WalkAt + 0x96, 1, 5);
        _check = (delegate* unmanaged<int, int, int, int, int, long>)CheckAt;
        _recordLengths = (sbyte*)(image.ImageStart + *(int*)(WalkAt + 0xA3));
        _battleUnits = game.TurnCode.Units;
        OutMask = (byte*)GameImage.Rip(image.FindUnique(OutMaskPattern) + 0x15, 3, 7);
        Objective = (int*)GameImage.Rip(image.FindUnique(ObjectivePattern) + 7, 2, 6);
        EventReload = (short*)GameImage.Rip(image.FindUnique(EventReloadPattern) + 0x17, 3, 7);
        SetupAt = image.FindUnique(SetupPattern);
        BattleStart = (int*)GameImage.Rip(image.FindUnique(BattleStartPattern), 2, 6);
        SavedVariables = GameImage.Rip(image.FindUnique(SavedVariablesPattern) + 7, 3, 7);
        RumorShownAt = image.FindUnique(RumorShownPattern);
        BarListEventAt = image.FindUnique(BarListEventPattern) - 0x30;
        if (*(uint*)BarListEventAt != 0x245C8948 || (*(uint*)(BarListEventAt + 0x44) & 0xFFFFFF) != 0x158D48)
            throw new InvalidDataException("the bar's list handler isn't laid out as this DLL expects");
        RumorUnread = (byte*)GameImage.Rip(BarListEventAt + 0x44, 3, 7) + 0x19;
        ButtonsAt = buttons - 0x40;
        LoadEventAt = image.FindUnique(LoadEventPattern) - 0x18;
        UnitLookupAt = image.FindExactly(UnitLookupPattern, 2)[0];
        EntryRecordsAt = image.FindUnique(EntryRecordsPattern);
        RevealTimer = (ushort*)GameImage.Rip(image.FindUnique(RevealPattern) + 0x10, 4, 8);
        EntryAsked = (int*)GameImage.Rip(EntryRecordsAt, 2, 6); // mov eax, [the entry]
        FlowManagerAt = GameImage.Rip(image.FindUnique(NewGamePlusPattern), 3, 7);
        if (*(uint*)ButtonsAt != 0xC1058B48)  // mov rax, [first pad]
            throw new InvalidDataException("the world's button function isn't laid out as this DLL expects");
        FindTavernExit(game);

        NameGuard.Install(game);
        RosterGuard.Install(game);
        var folder = Path.GetDirectoryName(typeof(RemixedScenarios).Assembly.Location) ?? "";
        var file = Path.Combine(folder, FileName);
        if (!File.Exists(file))
        {
            game.Log.Info($"remixed scenarios: no {FileName} beside the DLL; none added");
            return;
        }
        LoadSideChapterCaptions(sideChapterObjectives);
        if (battleObjectives.ValueKind == JsonValueKind.Object)
            foreach (var entry in battleObjectives.EnumerateObject())
                Objectives[int.Parse(entry.Name, System.Globalization.CultureInfo.InvariantCulture)] = entry.Value.GetInt32();
        var captionLookup = SideChapterCaptions.Count > 0 ? game.Image.FindUnique(WorldCaptionPattern) : 0;
        var presets = Path.Combine(folder, PresetsFileName);
        _presets = File.Exists(presets) ? File.ReadAllBytes(presets) : null;
        var (scenarios, formations) = Add(File.ReadAllBytes(file));
        _roster = game.Units.Roster;
        foreach (var (from, to, _, names) in NamedHandOffs)
        {
            OwnHandOffs[from] = GetHandOff(from) ?? (0, 0);
            game.Log.Info($"remixed scenarios: scenario 0x{from:X} hands on to 0x{to:X} for a Ramza named {string.Join(" or ", names)}");
        }
        foreach (var (from, to, mode) in Offers)
        {
            var word = mode & ~SaveBeforeOffer.SaveFirst;
            game.Log.Info(SetHandOff(from, to, word)
                ? $"remixed scenarios: scenario 0x{from:X} hands on to 0x{to:X} (mode 0x{word:X})"
                  + ((mode & SaveBeforeOffer.SaveFirst) != 0 ? ", the save screen first" : "")
                : $"remixed scenarios: scenario 0x{from:X} isn't in the table; it isn't handed on to 0x{to:X}");
        }
        InstallEnding(image);
        // The save screen at a scenario's end: before an offer marked so, and for the Depths of Murond's Save.
        SaveBeforeOffer.Install(game);
        ArgathOpening.Install(game);
        GameSetup = (delegate* unmanaged<long>)game.Hooks.Hook(
            SetupAt, (nint)(delegate* unmanaged<long>)&Setup, "the scenario setup");
        if (OwnEntries.Count > 0 || ReloadEntries.Count > 0)
            GameEntryRecords = (delegate* unmanaged<byte*>)game.Hooks.Hook(
                EntryRecordsAt, (nint)(delegate* unmanaged<byte*>)&EntryRecords, "the battle entry's records");
        // The walker is replaced whole (an absolute jump at its start, no hook buffer: the space near some of the
        // other rules' hooks is short), since Walk does all it did.
        byte[] jump = [0x48, 0xB8, 0, 0, 0, 0, 0, 0, 0, 0, 0xFF, 0xE0]; // mov rax, Walk; jmp rax
        BitConverter.GetBytes((long)(nint)(delegate* unmanaged<long>)&Walk).CopyTo(jump, 2);
        GameImage.WriteCode(WalkAt, jump);
        GameButtons = (delegate* unmanaged<void>)game.Hooks.Hook(
            ButtonsAt, (nint)(delegate* unmanaged<void>)&Buttons, "the world map's buttons");
        if (captionLookup != 0)
            GameWorldCaption = (delegate* unmanaged<nint, int, int, byte*>)game.Hooks.Hook(
                captionLookup, (nint)(delegate* unmanaged<nint, int, int, byte*>)&WorldCaption,
                "the world map's objective caption");
        PackFiles.Watch = WatchRead;
        GameLoadEvent = (delegate* unmanaged<int, void>)game.Hooks.Hook(
            LoadEventAt, (nint)(delegate* unmanaged<int, void>)&LoadEvent, "the event loader");
        GameUnitLookup = (delegate* unmanaged<uint, byte, ulong>)game.Hooks.Hook(
            UnitLookupAt, (nint)(delegate* unmanaged<uint, byte, ulong>)&UnitLookup, "the event unit lookup");
        if (Postings.Count > 0 || ConditionalRumors.Count > 0)
        {
            GameRumorShown = (delegate* unmanaged<int, int, byte>)game.Hooks.Hook(
                RumorShownAt, (nint)(delegate* unmanaged<int, int, byte>)&RumorShown, "the bar's check of a rumor");
            GameBarListEvent = (delegate* unmanaged<nint, nint, int, int, int, void>)game.Hooks.Hook(
                BarListEventAt, (nint)(delegate* unmanaged<nint, nint, int, int, int, void>)&BarListEvent,
                "the bar's list events");
        }
        game.Log.Info($"remixed scenarios: {scenarios} scenario record(s) and {formations} formation record(s) added, "
                      + $"{Missions.Count} of them ReMixed's missions ({string.Join(", ", Missions.Select(p => $"{p.Key} 0x{p.Value:X}"))}), "
                      + $"{Postings.Count} posted in the taverns (rumors {string.Join(", ", Postings.Select(p => p.Rumor))})"
                      + $", {ConditionalRumors.Count} conditional rumor(s) ({string.Join(", ", ConditionalRumors.Select(p => p.Rumor))})"
                      + (_presets == null ? $"; no {PresetsFileName}, so their conditions are the remaster's" : ""));
    }

    [UnmanagedCallersOnly]
    private static byte* WorldCaption(nint world, int chapter, int progress)
    {
        var runs = SideChapterRuns(id => Nemesis.GetVariable(id));
        var story = Nemesis.GetVariable(StoryProgress);
        if (_captioned != (runs ? story : ~story))
        {
            _captioned = runs ? story : ~story;
            _log.Info($"remixed scenarios: the world map's objective line is {(runs ? "1-A's" : "the remaster's")} "
                      + $"(the story's progress is 0x{story:X}, 1-A's flag {Nemesis.GetVariable(SideChapter)})");
        }
        if (!runs)
            return GameWorldCaption(world, chapter, progress);

        fixed (byte* caption = SideChapterCaption(Nemesis.GetVariable(StoryProgress)))
            return caption;
    }

    /// <summary>Read the route's objectives from the build, in storage whose address the game can retain.</summary>
    private static void LoadSideChapterCaptions(JsonElement objectives)
    {
        SideChapterCaptions.Clear();
        if (objectives.ValueKind != JsonValueKind.Object)
            return;
        foreach (var entry in objectives.EnumerateObject())
        {
            var text = entry.Value.GetString()!;
            var size = Encoding.UTF8.GetByteCount(text);
            var caption = GC.AllocateArray<byte>(size + 1, pinned: true);
            Encoding.UTF8.GetBytes(text, caption);
            SideChapterCaptions.Add(int.Parse(entry.Name, System.Globalization.CultureInfo.InvariantCulture), caption);
        }
    }

    /// <summary>Whether side chapter 1-A runs: its flag (0x2EC) set, which stays set once the chapter is taken, and the
    /// story's progress no further than 1-A's last (<see cref="WorldRoads.LastProgress"/>; chapter 2 opens past it).
    /// With the flag alone every world map after 1-A said "Continue Chapter 1-A.".</summary>
    internal static bool SideChapterRuns(Func<int, int> variable) => WorldRoads.Runs(variable, SideChapter);

    private static ReadOnlySpan<byte> SideChapterCaption(int progress) =>
        SideChapterCaptions.TryGetValue(progress, out var caption) ? caption.AsSpan(0, caption.Length - 1) :
        "Continue Chapter 1-A."u8;

    /// <summary>The objective the remaster's pause menu shows (a row of BattleObjective), which it sets only as a battle's
    /// opening shows its conditions (DisplayConditions, 0x78: the handler 0x2CA3AC, from its mode less 8) and never
    /// resets. ReMixed's battles mostly show none, so they kept the last battle's ("Protect Cloud!" in the Shrine
    /// Knights' first round, a tester, 2026-11-28): their own, by the mod's scenario, from the build
    /// (SCENARIO_OBJECTIVES), go in as each is set up (<see cref="SetObjective"/>), and an opening that shows its
    /// conditions still sets its own after.</summary>
    internal static readonly Dictionary<int, int> Objectives = [];
    internal static int* Objective;
    /// <summary>In the handler: mov rax, [the UI]; mov [the objective], edi; mov rcx, [rax+0x10]; mov rax, [rcx+0x50];
    /// mov rbx, [rax+0x40]; test rbx, rbx; je; mov rbx, [rbx+0x528] (the menu's TextObjectiveDetail).</summary>
    internal const string ObjectivePattern =
        "48 8B 05 ?? ?? ?? ?? 89 3D ?? ?? ?? ?? 48 8B 48 10 48 8B 41 50 48 8B 58 40 48 85 DB 74 2F 48 8B 9B 28 05 00 00";

    /// <summary>The scenario's own objective (<see cref="Objectives"/>) if it's one of ReMixed's battles. True if set.</summary>
    internal static bool SetObjective(int scenario)
    {
        if (Objective == null || !Objectives.TryGetValue(scenario, out var objective))
            return false;
        if (*Objective != objective)
            _log?.Info($"remixed scenarios: scenario 0x{scenario:X}'s objective is row {objective} (it was {*Objective})");
        *Objective = objective;
        return true;
    }

    /// <summary>The game's mark of an event reloading its battle (a word at 0xD408F4): the instruction 0x82, alone
    /// (0x2357C4) or between AddUnitStart and AddUnitEnd (0x235D38), sets it to 2 and runs the scenario setup again for
    /// the battle going on, which the setup itself tells by it. The Shrine Knights' first three rounds end so (their
    /// units cleared for the next round's), and the Argath campaign's 0x007 and 0x008 and ReMixed's 0x06E use it too.
    /// Taken for a battle resumed from a save, that setup put the first round's conditions back over the second's,
    /// which the round's event had just loaded, so the second round never came (a tester, 2026-11-28; seen in the
    /// hidden game: "a battle resumed from a save is scenario 0x1F5 again, with its conditions 0xB0").</summary>
    /// <summary>Random battles' setup event, ReMixed's 0x191 (build_mod.py REMIXED_EVENTS).</summary>
    internal const int RandomBattleEvent = 0x191;
    internal static short* EventReload;
    internal const short EventReloading = 2;
    /// <summary>0x2357C4: sub rsp, 0x28; mov ecx, 0x1FC; call (the variable getter); test eax, eax; jne; mov eax, 2;
    /// mov [the mark], ax.</summary>
    internal const string EventReloadPattern = "48 83 EC 28 B9 FC 01 00 00 E8 ?? ?? ?? ?? 85 C0 75 28 B8 02 00 00 00 66 89 05";

    /// <summary>The setup, then for one of ReMixed's scenarios its preset in place of the conditions it loaded. A battle
    /// played after a scene gets its record set for the run first (<see cref="PrepareMenuBattle"/>).</summary>
    [UnmanagedCallersOnly]
    private static long Setup()
    {
        // An event's reload of its battle (EventReload): the same battle goes on, so it isn't a new one or one resumed
        // from a save, and the conditions loaded keep (the setup puts its NXD row's in their place).
        var reload = EventReload != null && *EventReload == EventReloading;
        var kept = reload ? LoadedPreset(_markedPreset) : -1;
        if (!reload && RandomBattleMap >= 0)
        {
            static string Vars() => string.Join(", ", new[] { 0x27, 0x32, 0x33, 0x2E, 0x2F, 0x23, 0x24 }.Select(
                v => $"var 0x{v:X} = 0x{Nemesis.GetVariable(v):X}"));
            _log.Info($"harness: a random battle's setup ({Vars()}) takes map {RandomBattleMap}, entry 0x{RandomBattleEntry:X}");
            Nemesis.SetVariable(0x33, RandomBattleMap, 0);
            Nemesis.SetVariable(0x32, RandomBattleEntry, 0);
            RandomBattleMap = RandomBattleEntry = -1;
        }
        if (!reload)
        {
            MissionPrompt.FinishMissionFade();
            ResetVictoryObservation();
            GoneBodiesFall = false;
            _battleMarkPending = true;
            _betaCameoEntry = null;
            RemixedEvents.SkipChocoboResults(false);
        }
        _lookupsAliased = 0;
        _revealPending = false;
        try
        {
            PrepareSplitBattle(Nemesis.GetVariable(0x27));
            if (MenuBattles.Count > 0)
                PrepareMenuBattle(Nemesis.GetVariable(0x27));
            NoteHeld = 0;
            // One of ReMixed's scenarios run as a scene (its record has no formation now): its units get no item
            // start statuses, as on the PS1 (StartStatuses.SceneRun). Any other setup, a battle's included, clears it.
            var run = Nemesis.GetVariable(0x27);
            if (!reload && run == _betaScenario && _betaCameoOneIn > 0 && BetaCameos.Count > 0
                && Random.Shared.Next(_betaCameoOneIn) == 0)
            {
                var (actor, records) = BetaCameos[Random.Shared.Next(BetaCameos.Count)];
                _betaCameoEntry = (byte*)records;
                _log.Info($"remixed scenarios: Be A Beta rolls its alternate cast (OronJoker build 0x{actor:X})");
            }
            var own = Presets.ContainsKey(run) ? FindRecord(run) : null;
            StartStatuses.SceneRun = own != null && *(ushort*)(own + 9) == 0;
            SpriteScale.ForScenario(run);
        }
        catch (Exception e)
        {
            _log.Error($"remixed scenarios: a battle after its scene: {e.Message}");
        }
        var result = GameSetup();
        try
        {
            var scenario = Nemesis.GetVariable(0x27);
            if (reload)
            {
                if (Presets.TryGetValue(scenario, out var own))
                {
                    LoadPreset(kept >= 0 ? kept : own, scenario);
                    _log.Info($"remixed scenarios: an event reloads scenario 0x{scenario:X}'s battle; its conditions "
                              + $"0x{(kept >= 0 ? kept : own):X} stay");
                }
                return result;
            }
            SetObjective(scenario);
            // The named hand-off (the Argath campaign's, from the opening): taken for Ramza named one of its names, as
            // in ReMixed, or with the Argath campaign setting on, as the remaster's enhanced game won't rename Ramza. The
            // setting is the mod's, not a save's: read from the settings, again if Config.json changed with the game open.
            if (NamedHandOffs.Count > 0 && Options.RefreshSettings() is { } changed)
                _log.Info(changed);
            var argath = Options.Settings.ArgathCampaign;
            if (Presets.ContainsKey(scenario) || FuneralEvent(scenario))
                _log.Info($"remixed scenarios: scenario 0x{scenario:X} sets up");
            // The funeral goes on to the Depths of Murond as ReMixed's does, which clears "came from the menu" first:
            // the Depths offer New Game+, Continue+ and the Regular Ending only without it. The setup is 0x146's
            // (FuneralSetup); the scene's event clears it too as it loads (LoadEvent).
            if (FuneralEvent(scenario))
                ClearFromTheMenu($"the funeral sets up (scenario 0x{scenario:X})");
            foreach (var (from, to, mode, names) in NamedHandOffs)
            {
                if (scenario != from)
                    continue;
                var name = RosterName(0);
                var named = names.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
                var taken = named || argath;
                var (ownTo, ownMode) = OwnHandOffs.GetValueOrDefault(from);
                SetHandOff(from, taken ? to : ownTo, taken ? mode : ownMode);
                _log.Info($"remixed scenarios: scenario 0x{from:X} with Ramza named \"{name}\"" +
                          $"{(argath ? " and the Argath campaign setting on" : "")} " +
                          $"hands on to 0x{(taken ? to : ownTo):X}");
            }
            SaveBeforeOffer.ClearQueue(scenario);
            if (Presets.TryGetValue(scenario, out var preset))
            {
                LoadPreset(preset, scenario);
                StartBattle(scenario, preset);
                // The replay screen's mark (var 0x1FC): with it set, the end of the scenario's events (0x23987C) sets
                // the same scenario up again instead of going where its word says. The mod's start doesn't set it any
                // more (Begin); a scenario of ReMixed's reached some other way with it set still runs as a story one.
                if (Nemesis.GetVariable(ReplayVariable) != 0)
                {
                    Nemesis.SetVariable(ReplayVariable, 0, 0);
                    _log.Info($"remixed scenarios: scenario 0x{scenario:X} runs as a story scenario, not a replay");
                }
            }
        }
        catch (Exception e)
        {
            _log.Error($"remixed scenarios: {e.Message}");
        }
        return result;
    }

    /// <summary>State ReMixed's Preparation Menu carries into a split battle's setup. Mandalia's source event sets
    /// flags 0xC1-0xCC before opening the menu; the direct remaster hand-off clears them before <see cref="GameSetup"/>
    /// can include the cast. They must be restored before setup; its opening can then visibly activate the prepared
    /// units. AddUnit alone consumed excluded units' stale resources and produced a Ramza-looking Luso; carrying the
    /// source scene's hidden-add mode into the fresh battle left monster portraits and HP bars but no models.</summary>
    internal static void PrepareSplitBattle(int scenario)
    {
        const int mandalia = 0x34D, first = 0xC1, last = 0xCC;
        if (scenario != mandalia)
            return;
        for (var flag = first; flag <= last; flag++)
            Nemesis.SetVariable(flag, 1, 0);
        _log?.Info("remixed scenarios: Mandalia's inclusion flags 0xC1-0xCC set before battle setup");
    }

    /// <summary>
    /// ReMixed's Preparation Menu's Start Battle, as the Nemesis's return needs it (the build's NEMESIS_SCENE): ReMixed's
    /// battles run its menu as they begin, whose Start Battle sets flag 0x8F and, with a Nemesis stored in var 0x40 and
    /// not disabled (bit 0x100000), clears it again with 0x11D's conditions loaded, so 0x11D runs at once; 0x11D sets the
    /// flag as it ends. The mod has no menu: the battles' conditions run 0x11D on "flag 0x8F = 0" themselves, in a set of
    /// that one condition walked after the opening's (<see cref="HasStartSet"/>, <see cref="WalkOrder"/>). So for one of
    /// ReMixed's scenarios whose conditions have it, flag 0x8F = 0 when its battle begins (its record has a formation: a
    /// scene's run has none, the first run of <see cref="MenuBattles"/> included) and the Nemesis System is on with a
    /// Nemesis stored; else 1, as the menu leaves it.
    /// </summary>
    internal static void StartBattle(int scenario, int preset)
    {
        const int bytes = RemixedEvents.PresetBytes;
        if (_presets == null || (preset + 1) * bytes > _presets.Length || !HasStartSet(_presets.AsSpan(preset * bytes, bytes)))
            return;
        var record = FindRecord(scenario);
        var battle = record != null && *(ushort*)(record + 9) != 0;
        var nemesis = Nemesis.GetVariable(Nemesis.Variable);
        var due = battle && Options.Current.NemesisSystem && NemesisStored(nemesis);
        Nemesis.SetVariable(StartFlag, due ? 0 : 1, 0);
        _log?.Info($"remixed scenarios: scenario 0x{scenario:X} " + (due
            ? $"runs the Nemesis's return as its battle begins (var 0x40 = 0x{nemesis:X8})"
            : battle ? "begins without the Nemesis's return (no Nemesis stored, or the system off)"
                     : "runs its scene first: no Nemesis's return before its battle"));
    }

    /// <summary>ReMixed's flag for its Preparation Menu having run (0x8F), on which its battles run the menu, and in the
    /// mod the Nemesis's return.</summary>
    internal const int StartFlag = 0x8F;

    /// <summary>A Nemesis stored and not disabled, as ReMixed's menu tests var 0x40 (bit 0x100000 its Disable, the
    /// port's off bit, <see cref="SaveOptions.NemesisOff"/>).</summary>
    internal static bool NemesisStored(int nemesis) => nemesis != 0 && (nemesis & SaveOptions.NemesisOff) == 0;

    /// <summary>Whether a preset (0x20 bytes of set offsets, then the records) has a set of the one condition "flag 0x8F
    /// = 0" (type 1) that runs an event (0x19): the Nemesis's return as the build gives it to ReMixed's battles.</summary>
    internal static bool HasStartSet(ReadOnlySpan<byte> preset)
    {
        const int offsets = RemixedEvents.PresetOffsets;
        var words = MemoryMarshal.Cast<byte, ushort>(preset[offsets..]);
        for (var k = 0; k < 16; k++)
        {
            int at = BitConverter.ToUInt16(preset[(2 * k)..]);
            if (k != 0 && at == 0)
                break;
            at /= 2;
            if (at + 5 <= words.Length && words[at] == 1 && words[at + 1] == StartFlag && words[at + 2] == 0
                && words[at + 3] == 0x19)
                return true;
        }
        return false;
    }

    internal static void LoadPreset(int preset, int scenario)
    {
        const int bytes = RemixedEvents.PresetBytes, offsets = RemixedEvents.PresetOffsets;
        if (_presets == null || (preset + 1) * bytes > _presets.Length)
            return;
        _presets.AsSpan(preset * bytes, offsets).CopyTo(new Span<byte>((void*)_sets, offsets));
        _presets.AsSpan(preset * bytes + offsets, bytes - offsets).CopyTo(new Span<byte>((void*)_records, bytes - offsets));
        _log.Info($"remixed scenarios: scenario 0x{scenario:X} takes ReMixed's battle conditions 0x{preset:X}");
    }

    /// <summary>The world map's buttons, each frame there (0x2CC980), which run under its towns' and taverns' screens
    /// too: a mission accepted in the Tavern's Missions (<see cref="MissionPrompt"/>) starts once the world map is back
    /// to itself (<see cref="Accepted"/>). Also the autopilot's scenario. The first presses are logged.</summary>
    [UnmanagedCallersOnly]
    private static void Buttons()
    {
        MissionPrompt.TickMissionFade();
        // Tear down the native screens under the fade. Give each newly exposed screen Back immediately and retry
        // if the first press came during its existing close animation.
        if (Accepted >= 0 && InjectFrames == 0 && AcceptedBackDue(ref _acceptedBackFrame, ref _acceptedBackState))
        {
            InjectHeld = BackButton;
            InjectFrames = 4;
        }
        var missionBack = Accepted >= 0 && InjectFrames > 0 && InjectHeld == BackButton;
        if (InjectFrames > 0 && *_pad1 != null && *_pad2 != null)
        {
            InjectFrames--;
            var held = InjectHeld;
            (*_pad1)[2] &= (byte)~(held >> 24);
            (*_pad1)[3] &= (byte)~(held >> 16);
            (*_pad2)[2] &= (byte)~(held >> 8);
            (*_pad2)[3] &= (byte)~held;
        }
        Autopilot.MissionBack(missionBack);
        GameButtons();
        WorldFrames++;
        // No battle on the world map: its mark goes, so a later battle's setup can't be taken for its resuming.
        if (Nemesis.GetVariable != null && Nemesis.SetVariable != null && Nemesis.GetVariable(BattleMarkVariable) != 0)
            Nemesis.SetVariable(BattleMarkVariable, 0, 0);
        // A save is loaded after the rules install. Repair old 1-A records here, once a second, so the three
        // Lionsguard are available in the party menu before another battle is started.
        if (WorldFrames % 60 == 1)
            OldGuests.RepairLoadedSideChapterRoster();
        SaveOptions.Sync();
        SyncNewGamePlus();
        TavernStorage.Tick();
        try
        {
            // The held-button edge is available even when a menu clears the world's pressed word (flag 4).
            var newly = *_heldNow & ~*_heldBefore;
            if (newly != 0 && SeenButtons.Count < 24 && SeenButtons.Add(newly))
                _log.Info($"remixed scenarios: world-map buttons pressed 0x{newly:X8} (world flags 0x{*_flags:X}, "
                          + $"the party at location {*PartyLocation})");
            // A mission's Rendezvous flag lasts its battle, as the next battle's start clears it in ReMixed; the
            // remaster's battles start from here (DeathCounter.RendezvousFlag).
            if (Nemesis.GetVariable(DeathCounter.RendezvousFlag) != 0)
            {
                Nemesis.SetVariable(DeathCounter.RendezvousFlag, 0, 0);
                _log.Info("remixed scenarios: the Rendezvous flag (0xD9) cleared on the world map");
            }
            var noted = Nemesis.GetVariable(0x3E);
            if (noted != NoteHeld)
                ClearStaleNote(noted);
#if DEVELOPER_MENU
            // A private build's Configure Mod actions wait until the save and world map are actually in play.
            var developerScenario = DeveloperMenu.ApplyPendingWorldMap(PartyLocation);
            if (developerScenario >= 0)
            {
                _watch = WatchLines;
                Begin(developerScenario);
                return;
            }
#endif
            var depth = *WorldDepth;
            var state = depth > 0 ? WorldStates[depth - 1] : -1;
            if (PendingDispatchScreen != 0 && depth == 2 && state == TavernMenuState && (*_flags & 4) == 0)
            {
                var screen = PendingDispatchScreen;
                PendingDispatchScreen = 0;
                TavernStorage.OpenDispatch(screen);
                return;
            }
            // Keep a harness request queued while the world-map UI is opening or closing. Exchanging it before the
            // flag check made a request sent during that short transition disappear instead of starting next frame.
            var asked = (*_flags & 4) == 0 ? Interlocked.Exchange(ref Requested, 0) : 0;
            if (asked != 0)
            {
                _log.Info($"remixed scenarios: the autopilot starts scenario 0x{asked:X}");
                var note = Interlocked.Exchange(ref RequestedNote, 0);
                if (note != 0)
                {
                    Nemesis.SetVariable(0x3E, note, 0);
                    NoteHeld = note;
                    _log.Info($"remixed scenarios: the autopilot notes event 0x{note:X}'s scene as seen (var 0x3E)");
                }
                _watch = WatchLines;
                Begin(asked);
                return;
            }
            var onMap = depth == 1 && state == MapState && (*_flags & 4) == 0;
            var leaving = Leaving;
            if (leaving >= 0 && leaving < Postings.Count)
            {
                LeaveTavern(leaving);
                return;
            }
            // A Dispatch report of Eureka won a spin of the Treasure Wheel (ReMixed's 0xE8 goes on to it after its
            // reports, var 0x15 its loot set); here once the party is back on the map.
            if (TavernStorage.WheelPending && onMap)
            {
                TavernStorage.WheelPending = false;
                _log.Info($"remixed scenarios: Eureka's spin of the Treasure Wheel (scenario 0x{TreasureWheel:X}, " +
                          $"loot set 0x{Nemesis.GetVariable(0x15):X})");
                _watch = WatchLines;
                Begin(TreasureWheel);
                return;
            }
            // Confirmation closes the Tavern and town screens with Back above. Begin once the map is clear.
            var accepted = Accepted;
            if (accepted >= 0 && accepted < Postings.Count && onMap)
            {
                Accepted = -1;
                Autopilot.MissionBack(false);
                InjectFrames = 0;
                StartPosting(accepted, WorldStartMode);
                return;
            }
        }
        catch (Exception e)
        {
            _log.Error($"remixed scenarios: {e.Message}");
        }
    }

    /// <summary>The breadcrumbs of each file read while one of ReMixed's scenarios starts (from <see cref="PackFiles"/>,
    /// before the read and after it, with the mod's bytes given).</summary>
    private static void WatchRead(uint file, int number, int size, nint buffer, long result, bool after)
    {
        if (!after)
        {
            if (_watch > 0)
            {
                _watch--;
                _log.Info($"remixed scenarios: reading file 0x{file:X} ({number}, 0x{size:X} bytes)");
            }
            return;
        }
        if (_watch > 0)
        {
            _log.Info($"remixed scenarios: read file 0x{file:X}: {result}");
            if (file is >= 0xE0 and <= 0xE3)
            {
                // The battle-data file just read: the units of each entry the added scenarios use in it.
                foreach (var entry in EntriesUsed.Where(e => e >> 7 == file - 0xE0))
                {
                    var data = (byte*)buffer + (entry & 0x7F) * 0x280;
                    _log.Info($"remixed scenarios: file 0x{file:X} entry 0x{entry:X}: " + string.Join(" ",
                        Enumerable.Range(0, 16).Where(u => data[u * 40] != 0).Select(u => $"{data[u * 40]:X2}/{data[u * 40 + 10]:X2}")));
                }
            }
        }
    }

    /// <summary>The event unit lookup (<see cref="UnitLookupPattern"/>): in one of ReMixed's scenarios, an id of
    /// <see cref="UnitAliases"/> no battle unit has is looked up as the port's number (<see cref="EventUnitId"/>).
    /// 1-A's events name its Agrias 0x22, ReMixed's sprite set for her, in some 320 instructions (her lines' boxes,
    /// her poses, walks and turns); in its battles she's the formation's unit of the remaster's Agrias, 0x1E, so they
    /// found no one, and her boxes there had no face (a tester, 2026-11-18: "This chase is ended." in 0x0EF's battle,
    /// and the river camp's closing lines).</summary>
    [UnmanagedCallersOnly]
    private static ulong UnitLookup(uint id, byte flag)
    {
        try
        {
            if (id < 0x100 && (id >= 0x80 || UnitAliases.ContainsKey((int)id)) && _battleUnits != null
                && Presets.ContainsKey(Nemesis.GetVariable(0x27)))
            {
                var now = (uint)EventUnitId(_battleUnits, (int)id);
                if (now != id && _lookupsAliased++ < 8)
                    _log.Info($"remixed scenarios: event unit 0x{id:X} looked up as 0x{now:X} (UnitAliases)");
                if (RemixedEvents.LastOp is DisplayMessage or ChangeDialog)
                {
                    var standIn = now == id ? SpeakerStandIn(_battleUnits, (int)id) : -1;
                    NoteStandIn(standIn, (int)id);
                    // 1-A's Agrias (0x22) with no formation Agrias on the field: the box names her off-field unit,
                    // as an absent Bryn's or Lorne's names theirs (a sprite set the game's lookup takes for the
                    // formation's unit of it found no one, and the remaster flashed the line across the screen).
                    if (standIn >= 0 && UnitAliases.ContainsKey((int)id))
                    {
                        now = _battleUnits[standIn * Battle.UnitSize + 0x191];
                        if (_lookupsAliased++ < 8)
                            _log.Info($"remixed scenarios: speech box unit 0x{id:X} is off the field: its off-field "
                                      + $"unit 0x{now:X} (battle unit {standIn})");
                    }
                }
                id = now;
            }
        }
        catch (Exception e)
        {
            if (_lookupsAliased++ < 8)
                _log.Warn($"remixed scenarios: the event unit lookup's alias failed: {e.Message}");
        }
        return GameUnitLookup(id, flag);
    }

    [UnmanagedCallersOnly]
    private static void LoadEvent(int number)
    {
        var asked = Interlocked.Exchange(ref RequestedEvent, -1);
        if (asked >= 0)
        {
            _log.Info($"remixed scenarios: the autopilot loads event {asked} in place of event {number}");
            number = asked;
        }
        if (_watch > 0)
        {
            _watch--;
            _log.Info($"remixed scenarios: loading event {number}");
        }
        // 1-A's units as they are before this event can dismiss one, kept for a New Game+ (SideChapterCarry).
        SideChapterCarry.Snapshot(number);
        // A random battle's setup event (401, ReMixed's 0x191) has no scenario setup of ReMixed's to set its objective
        // in (Setup), and shows no conditions: its own goes in as it loads (seen on the laptop, 2026-11-29: a random
        // battle kept the last battle's "Protect Cloud!").
        if (number == RandomBattleEvent)
            SetObjective(number);
        // The funeral's scene (FuneralSetup): "came from the menu" off before the Depths' welcome reads it.
        if (FuneralEvent(number))
        {
            try
            {
                ClearFromTheMenu($"the funeral's event {number} loads");
            }
            catch (Exception e)
            {
                _log.Error($"remixed scenarios: the funeral's clear of flag 0x{FromTheMenu:X}: {e.Message}");
            }
        }
        GameLoadEvent(number);
        if (_watch > 0)
            _log.Info($"remixed scenarios: loaded event {number}");
        if (Array.IndexOf(FinalBattleAlma.Events, number) >= 0)
        {
            try
            {
                var (_, note) = FinalBattleAlma.Prepare(_battleUnits, _roster);
                _log.Info($"remixed scenarios: event {number}, the final battle: {note}");
            }
            catch (Exception e)
            {
                _log.Error($"remixed scenarios: the final battle's Alma: {e.Message}");
            }
        }
    }

    /// <summary>Starts one of ReMixed's scenarios from the world map as the world map starts its story events (0x247E10:
    /// var 0x27, then its state 0x23, which leaves the map with the world's loop returning 0, a story scenario). Not
    /// through the replay screen's start (0x2D28C8): that marks the run as a replay (var 0x1FC, the world's flag
    /// 0x40000, its loop returning 2), and a battle started so went to a battle's preparation when its closing sent it
    /// back to the world map (0x80). The conditions' type 25 action (0x3443FC) only sets the globals this reads.</summary>
    /// <summary>ReMixed's Treasure Wheel (its 0xC3), where the build ships it (tools/build_mod.py, WHEEL).</summary>
    internal const int TreasureWheel = 0x368;

    private static void Begin(int scenario, int mode = WorldStartMode)
    {
        var depth = *WorldDepth;
        _log.Info($"remixed scenarios: scenario 0x{scenario:X} starts as a story event (the world map's state "
                  + $"{(depth > 0 ? WorldStates[depth - 1] : -1)}, depth {depth}, mode {mode})");
        WorldEvent[0] = scenario;
        *WorldMode = mode;
        WorldStart(0);
    }

    /// <summary>The bar's check of a rumor (which it lists): one of ReMixed's postings once its mission is unlocked
    /// (<see cref="Unlocked"/>), an ordinary conditional rumor while all of its conditions hold, or one of the game's
    /// own rumors as the game decides; under the Tavern's Missions only the postings, under its Rumors only the rest
    /// (<see cref="RumorFilter"/>). Dispatch Missions' posting is never listed: the Tavern has its own button.</summary>
    [UnmanagedCallersOnly]
    internal static byte RumorShown(int rumor, int location)
    {
        var filter = RumorFilter;
        try
        {
            foreach (var p in ConditionalRumors)
                if (rumor == p.Rumor)
                    return ConditionalShown(p, filter, location) ? (byte)1 : (byte)0;
            foreach (var p in Postings)
                if (rumor == p.Rumor)
                    return (byte)(filter != RumorsOnly && p.Scenario != TavernStorage.DispatchScenario
                                  && Unlocked(p) ? 1 : 0);
            if (filter == MissionsOnly)
                return 0;
        }
        catch (Exception e)
        {
            _log.Error($"remixed scenarios: {e.Message}");
        }
        return GameRumorShown(rumor, location);
    }

    /// <summary>The bar's list events: the game's, then the rumor list they name, kept for <see cref="PostingAt"/> (its
    /// events come as the tavern opens and as the list does: 65537, then 50 and 51).</summary>
    [UnmanagedCallersOnly]
    private static void BarListEvent(nint screen, nint node, int kind, int entry, int extra)
    {
        GameBarListEvent(screen, node, kind, entry, extra);
        try
        {
            var rumors = *(nint*)(screen + 0x70);
            if (rumors != 0 && node != 0 && *(int*)(rumors + 0x20) == *(int*)(node + 0x20))
            {
                BarScreen = screen;
                RumorList = rumors;
            }
        }
        catch (Exception e)
        {
            _log.Error($"remixed scenarios: {e.Message}");
        }
    }

    /// <summary>Whether a conditional rumor is listed under the filter in the town: one of its towns (or no town asked,
    /// a location below 0, as the game's own check takes it), the story at its progress, its required flag set and its
    /// two flags clear (each only if it names one: 0 names none).</summary>
    internal static bool ConditionalShown((int Rumor, int Progress, int Required, int Clear1, int Clear2, int Towns) p,
                                          int filter, int location) =>
        filter != MissionsOnly && (location < 0 || location > 14 || (p.Towns & (0x4000 >> location)) != 0)
        && ReadVariable(StoryProgress) >= p.Progress
        && (p.Required == 0 || ReadVariable(p.Required) != 0) && (p.Clear1 == 0 || ReadVariable(p.Clear1) == 0)
        && (p.Clear2 == 0 || ReadVariable(p.Clear2) == 0);

    /// <summary>The posting under the rumor list's cursor (its index in <see cref="Postings"/>), or -1: read only from
    /// the list's own frame (<see cref="MissionPrompt"/>), and checked readable first, as the list is freed when the
    /// tavern closes.</summary>
    internal static int PostingAt()
    {
        var rumor = RumorAt();
        return rumor < 0 ? -1 : Postings.FindIndex(p => p.Rumor == rumor);
    }

    /// <summary>The rumor under the rumor list's cursor (its Gossip row), or -1; as <see cref="PostingAt"/>.</summary>
    internal static int RumorAt()
    {
        var list = RumorList;
        if (list == 0 || !Harness.Readable(list, ListEntriesAt + 16))
            return -1;
        var cursor = *(int*)(list + ListCursorAt);
        var begin = *(nint*)(list + ListEntriesAt);
        var end = *(nint*)(list + ListEntriesAt + 8);
        var count = (end - begin) / ListEntryBytes;
        if (begin == 0 || end < begin || count > 0x100 || cursor < 0 || cursor >= count
            || !Harness.Readable(begin + cursor * ListEntryBytes, 4))
            return -1;
        return *(int*)(begin + cursor * ListEntryBytes);
    }

    /// <summary>The list's frame with the rumor under its cursor, its text shown beside it: a rumor with codes
    /// (<see cref="RumorCodes"/>) sets its variables, as ReMixed's text did when it was read. Once each time the cursor
    /// comes to it, so a rumor read again sets them again, as on the PS1.</summary>
    internal static void RumorRead(int rumor)
    {
        if (rumor == _rumorRead)
            return;
        _rumorRead = rumor;
        foreach (var code in RumorCodes)
            if (code.Rumor == rumor)
            {
                WriteVariable(code.Variable, code.Value);
                _log?.Info($"remixed scenarios: rumor {rumor} read: variable 0x{code.Variable:X} = {code.Value}");
            }
    }

    /// <summary>The list closed or moved off: the next rumor the cursor comes to is read afresh.</summary>
    internal static void RumorLeft() => _rumorRead = -1;

    /// <summary>The event variables the rumors set: the game's setter (the offline check gives its own).</summary>
    internal static Action<int, int> WriteVariable = (id, value) => Nemesis.SetVariable(id, value, 0);

    /// <summary>The event variables the postings read: the game's getter (the offline check gives its own).</summary>
    internal static Func<int, int> ReadVariable = id => Nemesis.GetVariable(id);

    /// <summary>A mission ReMixed's story has unlocked by now: the story progress reached (var 0x6E, which side chapter
    /// 1-A counts from 0 again), the flag ReMixed's own event sets for it, or every one in a game after an ending (a New
    /// Game+, or past ReMixed's Depths: <see cref="ClearedFlag"/>). The Depths' own two also with the ending left open
    /// (<see cref="EndingLeftOpen"/>): the way back to the menu the ending should have reached.</summary>
    internal static bool Unlocked((int Rumor, int Scenario, int Progress, int Unlock) p) =>
        (p.Progress != NoProgress && ReadVariable(StoryProgress) >= p.Progress)
        || (p.Unlock != 0 && ReadVariable(p.Unlock) != 0) || ReadVariable(ClearedFlag) != 0
        || (Visits.Contains(p.Rumor) && EndingLeftOpen());

    private static int Id(byte* record) => *(ushort*)record;

    /// <summary>The condition walker (0x2391C4), as the game's: while the game has an event waiting (its two flags), var
    /// 0x27 = that event and yes; otherwise its walk over the 16 sets, with var 1 set to the set that fires in one of
    /// ReMixed's scenarios (see the remarks).</summary>
    [UnmanagedCallersOnly]
    private static long Walk()
    {
        try
        {
            KeepBattleMark(); // first: a resumed battle is itself again before anything reads var 0x27
        }
        catch (Exception e)
        {
            _log.Error($"remixed scenarios: the battle's mark: {e.Message}");
        }
        if (*_walkBusy != 0 && *_walkBusy2 != 0)
        {
            // The game's own waiting event first; a harness request waits for the next walk. Taken first, a request
            // stood in for that event and was used up either way: the likely way that once in two runs of
            // tests/quick/dangerous-criminals-door-answer.txt the forced door phase never ran (2026-12-03; its logs
            // weren't kept).
            Nemesis.SetVariable(0x27, *_walkBusy2, 0);
            Rerun();
            return 1;
        }
        var request = Interlocked.Exchange(ref _requestedEventPhase, 0);
        if (request != 0)
        {
            var requested = request >> 4;
            var phase = request & 0xF;
            Nemesis.SetVariable(1, phase, 0);
            Nemesis.SetVariable(0x27, requested, 0);
            Rerun();
            _log.Info($"remixed scenarios: harness runs event 0x{requested:X} phase {phase} through the battle walker");
            return 1;
        }
        var remixed = false;
        var scenario = 0;
        try
        {
            scenario = Nemesis.GetVariable(0x27);
            remixed = Presets.ContainsKey(scenario);
        }
        catch (Exception)
        {
        }
        var fired = WalkSets((short*)_sets, (short*)_records, _recordLengths, _check, *_walkState, remixed, remixed ? _battleUnits : null);
        if (fired != 0)
        {
            // A won battle's set fires, but the turns go on until its event begins: a party song or dance went off again
            // each time it came round, held the closing up (23 s and two more dances in 1-A's last battle, 2026-12-27)
            // and left "The ability had no effect!" up behind the results. So they end once no enemy is left (type
            // 0x16: in all of ReMixed's battles that is the win).
            if (remixed && _check(AllEnemiesDefeated, 0, 0, 0, 0) == 1)
                Performances.EndPartyPerformances(_battleUnits);
            Rerun();
        }
        return fired;
    }

    private static void HookResults(GameImage image)
    {
        // The three mode-zero modal checks in the battle frame, all calling 0xB458C.
        var frameGate = image.FindUnique("33 D2 E8 ?? ?? ?? ?? 84 C0 0F 85 ?? ?? ?? ?? 8B 0D ?? ?? ?? ?? 83 F9 30") + 2;
        var gates = new[]
        {
            frameGate,
            image.FindUnique("33 D2 E8 ?? ?? ?? ?? 84 C0 74 0A E8 ?? ?? ?? ?? E9 ?? ?? ?? ?? 48 8B 05") + 2,
            image.FindUnique("33 D2 E8 ?? ?? ?? ?? 84 C0 0F 85 ?? ?? ?? ?? 44 39 2D ?? ?? ?? ?? 0F 84 ?? ?? ?? ?? 48 8B 0D") + 2,
        };
        var modalBlocksBattle = GameImage.Rip(frameGate, 1, 5);
        GameImage.Calls(modalBlocksBattle, "45 33 C0 4C 8B D1 85 D2 74 4C 83 FA 01 74 1B", "the battle's modal check");
        if (gates.Any(at => GameImage.Rip(at, 1, 5) != modalBlocksBattle))
            throw new InvalidDataException("a battle frame's modal check calls another routine");
        _modalBlocksBattle = (delegate* unmanaged<byte*, int, byte>)modalBlocksBattle;
        _battleFrameMode = (int*)GameImage.Rip(frameGate + 0xD, 2, 6);
        var stub = Stub.KeepingRegisters((nint)(delegate* unmanaged<byte*, int, byte>)&ResultsModalBlocksBattle, near: frameGate);
        foreach (var at in gates)
            TwoSpells.WriteCall(at, stub);
        ResultsGates = gates;
    }

    /// <summary>The battle frame's three pause checks, which go through <see cref="ResultsModalBlocksBattle"/>.</summary>
    internal static nint[] ResultsGates = [];

    // The results ("THE ENEMY IS VANQUISHED", then the spoils) hold the game's pause as its kind 5, which nothing else
    // uses (0x142398 is its one opener). The pause check (0xB458C) lets the battle's frames run under a pause only in
    // some of its modes (0x34, an event's, among them), and a ReMixed battle's closing waits on those frames for the
    // results to finish (instruction 0x78 2-6). A victory whose results open in another mode stands at the title for
    // good, as Shades of the Past did after a resume (0.9.98, whose fix was for that battle alone). A player on Nexus
    // (2026-12-27) had the same picture at the end of a quest with Agrias. Every ReMixed battle closes the same way, so
    // the frames run on under the results of any of ReMixed's events (see also Walk, on songs and dances at a win).
    [UnmanagedCallersOnly]
    private static byte ResultsModalBlocksBattle(byte* context, int flag)
    {
        var blocked = _modalBlocksBattle(context, flag);
        if (blocked == 0 || flag != 0 || RunningEvent == null || !ResultsRunOn(context, *RunningEvent))
            return blocked;
        if (ResultsNoted.Add(*RunningEvent))
            _log.Info($"remixed scenarios: event {*RunningEvent}'s results keep running in battle mode 0x{*_battleFrameMode:X}");
        return 0;
    }

    private static readonly HashSet<int> ResultsNoted = [];

    /// <summary>Whether the battle's frames run on: the pause on top of the game's (its depth at +0x17, each one's kind
    /// from +0x15) is the results', and the event running is one of ReMixed's.</summary>
    internal static bool ResultsRunOn(byte* context, int running) =>
        context[0x17] is 1 or 2 && context[0x14 + context[0x17]] == ResultsModal && Presets.ContainsKey(running);

    // The event runner's Reveal (instruction 0x4D, 0x23CCB0): cmp dword [the running event], 0x20E; mov r14d, 1;
    // mov [the timer], r15w (its frames).
    internal const string RevealPattern = "81 3D ?? ?? ?? ?? 0E 02 00 00 41 BE 01 00 00 00 66 44 89 3D";
    /// <summary>The event runner's fade-in request (0x2FEC528): instruction 0x4D stores its frames here, and the
    /// event's frame code (0x23A0B4) starts the fade from it and clears it.</summary>
    internal static ushort* RevealTimer;
    private static bool _revealPending;

    /// <summary>
    /// A continued battle's first event fades the picture in, as the battle's start does. A scene that hands on to
    /// its battle ends faded out, and the battle's opening fades in again (the build's MENU_FADE_IN); that state is
    /// saved with the battle. The four battles with a scenario of their own had no fade-in before 0.9.35, so their
    /// saves from then keep the picture out for every scene in the battle, on any build (seen in the hidden PC game,
    /// 2026-11-25: 1-A's last battle saved without the fade-in and continued, a child's cry in its box over black).
    /// So the first instruction of the first ReMixed event to run after a continued battle's first walk asks for the
    /// fade-in, as instruction 0x4D would (one frame: a battle that begins mid-fade crashed its first turn, see
    /// MENU_FADE_IN). A picture that is in already stays in.
    /// </summary>
    internal static void RevealContinued()
    {
        if (!_revealPending || RevealTimer == null)
            return;
        _revealPending = false;
        if (*RevealTimer == 0)
            *RevealTimer = 1;
        _log?.Info("remixed scenarios: a continued battle's first event fades the picture in");
    }

    /// <summary>A save-carried event variable neither game's events nor the exe name (read 2026-11-22: ReMixed's 512
    /// events, the remaster's 560 scripts, the decompile's direct reads): the battle's scenario in its low half and the
    /// preset its conditions were last loaded from, plus one, in its high half (<see cref="KeepBattleMark"/>).</summary>
    internal const int BattleMarkVariable = 0x4E;
    /// <summary>The battle-start flag every opening set tests ("var 0x1FD = 1"): 1 at a new battle's first walk, 0 at
    /// the first walk of one resumed from a save.</summary>
    internal const int BattleStartFlag = 0x1FD;
    private static bool _battleMarkPending;
    /// <summary>For the harness (`battlemark off`): no mark is kept, as before 0.9.34, so a test can make a mid-battle
    /// save as an older build left it and continue it on this one.</summary>
    internal static volatile bool BattleMarksOff;
    private static int _markedPreset = -1;

    /// <summary>
    /// Keeps a ReMixed battle's scenario and conditions across a mid-battle save. The remaster doesn't save the
    /// condition tables: a resumed battle is set up again from the record of the event var 0x27 names, which is the
    /// last in-battle event run (the Nemesis's return, a phase event), not the battle. Its record names other
    /// conditions or none, so a resumed battle lost its failure and its victory (a tester, 2026-11-22: 1-A's last
    /// battle went on with a child down and again with no enemy left; seen in the hidden PC game: saved after event
    /// 0x2FE, resumed as "scenario 0x2FE takes ReMixed's battle conditions 0x118"). So at each walk the battle's
    /// scenario and the preset in the tables (found by its bytes, as events load others with 0xCE) go in
    /// <see cref="BattleMarkVariable"/>; the first walk after a setup with the battle-start flag clear is a resumed
    /// battle's, which gets var 0x27 and the tables back from it. A new battle's first walk writes its own.
    /// </summary>
    internal static void KeepBattleMark()
    {
        // The first walk after a setup: by now a continued battle's variables are the save's (its setup ran before
        // they were loaded), so the save's own options are read here (SaveOptions).
        if (_battleMarkPending)
            SaveOptions.Sync();
        if (Nemesis.GetVariable == null || Nemesis.SetVariable == null || _presets == null)
            return;
        if (BattleMarksOff)
        {
            _battleMarkPending = false;
            return;
        }
        var pending = _battleMarkPending;
        _battleMarkPending = false;
        var mark = Nemesis.GetVariable(BattleMarkVariable);
        if (pending && Nemesis.GetVariable(BattleStartFlag) == 0 && ResumedBattle(mark, out var scenario, out var preset))
        {
            Nemesis.SetVariable(0x27, scenario, 0);
            LoadPreset(preset, scenario);
            _markedPreset = preset;
            _revealPending = true;
            RemixedEvents.SkipChocoboResults(scenario == 0x1ED);
            _log?.Info($"remixed scenarios: a battle resumed from a save is scenario 0x{scenario:X} again, with its "
                       + $"conditions 0x{preset:X} (var 0x{BattleMarkVariable:X})");
            return;
        }
        var now = Nemesis.GetVariable(0x27);
        if (pending)
        {
            // A new battle (or a scene): its own scenario, or none for one that isn't ReMixed's.
            _markedPreset = -1;
            _log?.Info($"remixed scenarios: scenario 0x{now:X}'s first walk, battle-start flag "
                       + $"{Nemesis.GetVariable(BattleStartFlag)}, the mark 0x{mark:X}");
            KeepScene(now);
            mark = Presets.ContainsKey(now) ? now : 0;
            // A battle continued with no mark: a save made before the mark was kept (0.9.33 and earlier), or the
            // game's own Retry of a battle begun on one. Its var 0x27 is the last event run in it, as ever.
            if (Nemesis.GetVariable(BattleStartFlag) == 0)
            {
                var battle = LoadedBattle(_battleUnits, Nemesis.GetVariable(0x32), Nemesis.GetVariable(0x33), _presets,
                                          out var others);
                if (battle != 0 && battle != now)
                {
                    Nemesis.SetVariable(0x27, battle, 0);
                    LoadPreset(Presets[battle], battle);
                    _markedPreset = Presets[battle];
                    _log?.Info($"remixed scenarios: a battle continued from an older build's save (no mark, var 0x27 = "
                               + $"0x{now:X}) is scenario 0x{battle:X} by its map, entry and units: its conditions "
                               + $"0x{Presets[battle]:X} again");
                    mark = battle;
                    GoneBodiesFall = true;
                }
                else if (battle == 0 && others > 1)
                    _log?.Warn($"remixed scenarios: a battle continued with no mark (var 0x27 = 0x{now:X}) could be "
                               + $"any of {others} of ReMixed's: left as it is");
                _revealPending = mark != 0;
                RemixedEvents.SkipChocoboResults((mark & 0xFFFF) == 0x1ED);
            }
        }
        if ((mark & 0xFFFF) == 0)
        {
            if (Nemesis.GetVariable(BattleMarkVariable) != 0)
                Nemesis.SetVariable(BattleMarkVariable, 0, 0);
            return;
        }
        var loaded = LoadedPreset(_markedPreset);
        if (loaded >= 0)
            _markedPreset = loaded;
        var next = (mark & 0xFFFF) | (_markedPreset + 1) << 16;
        if (next != Nemesis.GetVariable(BattleMarkVariable))
            Nemesis.SetVariable(BattleMarkVariable, next, 0);
    }

    /// <summary>
    /// The ReMixed battle that is loaded, told from what every save keeps of one, for a continued battle with no mark
    /// (<see cref="KeepBattleMark"/>): 0 for none, or when more than one fits (<paramref name="fitting"/>, how many
    /// did). A battle's scenario is one whose conditions open with its own event (<see cref="OpensItself"/>: an
    /// in-battle event's or a post-battle run's open with another's), with a formation (or one of
    /// <see cref="MenuBattles"/>, whose record gets its formation for the battle's run), on the map loaded (var 0x33,
    /// <paramref name="map"/>) with the entry loaded (var 0x32, <paramref name="entry"/>; or one its map reload brings
    /// in, <see cref="ReloadEntries"/>). The battles whose units are the mod's file's share two entry numbers
    /// (<see cref="OwnEntries"/>), so each of those also needs its units' battle ids where the field has a unit
    /// (<see cref="SameUnits"/>). A tester's 1-A battle at Dorter, saved on 0.9.33 after the Nemesis's return (var
    /// 0x27 = 0x1B5, whose conditions are empty), continued on 0.9.35 with no failure and no victory (seen in the
    /// hidden PC game, 2026-11-25); tools/check_story_regressions.py checks no two battles fit the same save.
    /// </summary>
    internal static int LoadedBattle(byte* units, int entry, int map, ReadOnlySpan<byte> presets, out int fitting)
    {
        fitting = 0;
        var found = 0;
        if (units == null)
            return 0;
        foreach (var (scenario, preset) in Presets)
        {
            if (!OpensItself(presets, preset, scenario))
                continue;
            var record = FindRecord(scenario);
            if (record == null || record[2] != map || (*(ushort*)(record + 9) == 0 && !MenuBattles.ContainsKey(scenario)))
                continue;
            if (*(ushort*)(record + 7) != entry && !ReloadEntries.ContainsKey((scenario, entry)))
                continue;
            if (OwnEntries.TryGetValue(scenario, out var own) && !SameUnits(units, (byte*)own))
                continue;
            fitting++;
            found = scenario;
        }
        return fitting == 1 ? found : 0;
    }

    /// <summary>Whether a preset opens with <paramref name="scenario"/>'s own event as things stand: one of its sets is
    /// "var 0x1FD = 1" (type 1), any more "variable = value" conditions that hold now (0x0F1's battle is told in two
    /// scripts, picked by flag 0xB2: the mod's 0x197 and 0x2F2, with the same map, entry and conditions), then "run
    /// the event" (0x19) with that number.</summary>
    internal static bool OpensItself(ReadOnlySpan<byte> presets, int preset, int scenario)
    {
        const int bytes = RemixedEvents.PresetBytes, offsets = RemixedEvents.PresetOffsets;
        if (preset < 0 || (preset + 1) * bytes > presets.Length)
            return false;
        var p = presets.Slice(preset * bytes, bytes);
        for (var k = 0; k < 16; k++)
        {
            var at = offsets + (Word(p, 2 * k) & ~1);
            if (k != 0 && at == offsets)
                break;
            if (Word(p, at) != 1 || Word(p, at + 2) != BattleStartFlag || Word(p, at + 4) != 1)
                continue;
            at += 6;
            while (at + 6 <= bytes && Word(p, at) == 1 && ReadVariable(Word(p, at + 2)) == Word(p, at + 4))
                at += 6;
            if (Word(p, at) == 0x19 && Word(p, at + 2) == scenario)
                return true;
        }
        return false;
    }

    /// <summary>A preset's halfword at a byte offset, or −1 past its end.</summary>
    private static int Word(ReadOnlySpan<byte> preset, int at) =>
        at >= 0 && at + 2 <= preset.Length ? BitConverter.ToUInt16(preset[at..]) : -1;

    /// <summary>Whether the battle's units are an entry's (16 records of 40 bytes, the battle id at +0x20): each of the
    /// first 16 battle units that exists (the entry's, in its order; the party's come after them) has its record's
    /// battle id, and at least one does. A unit keeps its battle id through a battle (the events name units by it),
    /// whatever its job or look has become.</summary>
    internal static bool SameUnits(byte* units, byte* entry)
    {
        var same = 0;
        for (var k = 0; k < 16; k++)
        {
            var unit = units + k * Battle.UnitSize;
            var record = entry + k * 40;
            if (unit[0] == 0)
                continue;
            if (record[0] == 0 || unit[0x191] != record[0x20])
                return false;
            same++;
        }
        return same > 0;
    }

    /// <summary>A mark's scenario and preset, if it names one of ReMixed's scenarios and a preset the file has.</summary>
    internal static bool ResumedBattle(int mark, out int scenario, out int preset)
    {
        scenario = mark & 0xFFFF;
        preset = (mark >> 16 & 0xFFFF) - 1;
        return scenario != 0 && Presets.ContainsKey(scenario) && _presets != null && preset >= 0
               && (preset + 1) * RemixedEvents.PresetBytes <= _presets.Length;
    }

    /// <summary>The preset whose bytes the condition tables hold: <paramref name="guess"/> if it still matches, else
    /// the first that does, or −1.</summary>
    private static int LoadedPreset(int guess)
    {
        if (_presets == null || _sets == 0 || _records == 0)
            return -1;
        if (guess >= 0 && PresetLoaded(guess))
            return guess;
        for (var n = 0; (n + 1) * RemixedEvents.PresetBytes <= _presets.Length; n++)
        {
            if (PresetLoaded(n))
                return n;
        }
        return -1;
    }

    private static bool PresetLoaded(int n)
    {
        const int bytes = RemixedEvents.PresetBytes, offsets = RemixedEvents.PresetOffsets;
        return (n + 1) * bytes <= _presets!.Length
               && new ReadOnlySpan<byte>((void*)_sets, offsets).SequenceEqual(_presets.AsSpan(n * bytes, offsets))
               && new ReadOnlySpan<byte>((void*)_records, bytes - offsets)
                   .SequenceEqual(_presets.AsSpan(n * bytes + offsets, bytes - offsets));
    }

    /// <summary>Queues a phase for the next battle condition walk. Available only through <see cref="Harness"/>, whose
    /// pipe exists only when the private autopilot marker file is installed beside the DLL.</summary>
    internal static string RequestEventPhase(int number, int phase)
    {
        if (number <= 0)
            return "error: the event number must be positive";
        if ((uint)phase >= 16)
            return "error: the phase must be from 0 through 15";
        if (!Messages.ContainsKey(number))
            return $"error: event 0x{number:X} isn't one of ReMixed's generated events";
        if (RunningEvent == null || *RunningEvent < 0)
            return "error: no battle event is loaded; start the scenario and commence its formation first";
        if (Interlocked.CompareExchange(ref _requestedEventPhase, number << 4 | phase, 0) != 0)
            return "error: another event phase is already queued";
        return $"event 0x{number:X} phase {phase} queued for the next battle condition walk";
    }

    private static void Rerun()
    {
        try
        {
            var next = Nemesis.GetVariable(0x27);
            if (ReloadOnRerun(next, RunningEvent) && RerunNoted.Add(next))
                _log.Info($"remixed scenarios: event {next} runs again, loaded afresh for its text");
        }
        catch (Exception e)
        {
            _log.Error($"remixed scenarios: an event run again: {e.Message}");
        }
    }

    private static readonly HashSet<int> RerunNoted = [];

    /// <summary>
    /// An event of ReMixed's (one with lines, <see cref="Messages"/>) that a set runs while it's the one loaded: the
    /// loaded number (<paramref name="loaded"/>, [0x782A94]) is cleared, so the runner's loader (0x23F37C, which loads an
    /// event only when var 0x27 isn't that number) loads it afresh, its text with it. An event's END unloads the scenario
    /// text (0x21F14C → 0x1DB06C: the text manager's table, +0x28, to 0) and keeps the number, so the same event run
    /// again showed its boxes with no line in them (a face, or nothing), and run from an END its loader said "nothing
    /// new" and the scenes ended there (seen on the PC: Algus's first line in the Argath campaign's 0x006, Luso's lines
    /// after his battle, 0x112's post-battle run run again). ReMixed's battles run one event for all their phases, picked
    /// by var 1 (<see cref="WalkSets"/>); the remaster's run an event per phase. True if it was cleared.
    /// </summary>
    internal static bool ReloadOnRerun(int next, int* loaded)
    {
        if (loaded == null || next != *loaded || !Messages.ContainsKey(next))
            return false;
        *loaded = -1;
        return true;
    }

    /// <summary>The walk itself: each set's records through <paramref name="check"/> while it says 1 (go on); 2 means the
    /// set fired, and with <paramref name="phase"/> var 1 gets its index. With <paramref name="units"/> (the battle's, in
    /// ReMixed's scenarios) ReMixed's own condition types are its own (<see cref="RemixedCheck"/>), its records are
    /// stepped by its lengths (<see cref="RemixedRecordLengths"/>) and the sets are walked in <see cref="WalkOrder"/>.</summary>
    internal static long WalkSets(short* sets, short* records, sbyte* lengths, delegate* unmanaged<int, int, int, int, int, long> check,
                                  nint state, bool phase, byte* units = null)
    {
        if (state != 0)
            *(byte*)(state + 0x6C) = 0;
        var order = stackalloc int[16];
        var count = WalkOrder(sets, records, units != null, order);
        for (var k = 0; k < count; k++)
        {
            var set = order[k];
            int at = sets[set];
            if (at < 0)
                at++;
            var record = records + (at >> 1);
            long result;
            do
            {
                var type = record[0];
                result = units != null ? RemixedCheck(units, record) : -1;
                if (result < 0)
                    result = check(type, units != null ? GameUnitId(units, type, record[1]) : record[1], record[2], record[3], record[4]);
                record += (units != null && (uint)type < (uint)RemixedRecordLengths.Length ? RemixedRecordLengths[type] : lengths[type]) + 1;
            }
            while (result == 1);
            if (result == 2)
            {
                if (phase && Nemesis.SetVariable != null)
                {
                    Nemesis.SetVariable(1, set, 0);
                    _log?.Info($"remixed scenarios: condition set {set} fires (its event's block {set})");
                }
                return 1;
            }
        }
        return 0;
    }

    /// <summary>The order the sets are walked in: their numbers into <paramref name="order"/> (16 at most), how many
    /// returned. As they stand, but in ReMixed's (<paramref name="remixed"/>) a set that runs the Nemesis's return
    /// (<see cref="IsStartSet"/>) comes right after the opening's, set 0, wherever it is. ReMixed's own presets have it
    /// there already (the Preparation Menu's set, second in all 108); the build gives the battles that hand on to the menu
    /// from their opening that set as their last, so that their own sets keep the numbers their events pick blocks by
    /// (var 1), and it still runs before any of them, as ReMixed's menu did: 0x11D clears flags 0x80–0x8E, where those
    /// sets' events keep their state.</summary>
    internal static int WalkOrder(short* sets, short* records, bool remixed, int* order)
    {
        var count = 1;
        while (count < 16 && sets[count] != 0)
            count++;
        var start = -1;
        for (var set = 2; remixed && set < count && start < 0; set++)
        {
            int at = sets[set];
            if (at < 0)
                at++;
            if (IsStartSet(records + (at >> 1)))
                start = set;
        }
        var n = 0;
        order[n++] = 0;
        if (start > 0)
            order[n++] = start;
        for (var set = 1; set < count; set++)
            if (set != start)
                order[n++] = set;
        return n;
    }

    /// <summary>A set of the one condition "flag 0x8F = 0" (type 1) that runs an event (0x19): the Nemesis's return as
    /// the build gives it to ReMixed's battles.</summary>
    internal static bool IsStartSet(short* record) =>
        record[0] == 1 && record[1] == StartFlag && record[2] == 0 && record[3] == 0x19;

    /// <summary>ReMixed's lengths of its condition records (BATTLE.BIN 0x801696BC: the halfwords after the type), types
    /// 0x00–0x27: vanilla's, with its own types' (0x1C, 0x21–0x27) and none for 0x17. The remaster's table (0x672140) has
    /// its own types' there, and 0 for 0x26, which ReMixed's presets 0xF7 (0x0F8's battle) and 0x103 use: their sets were
    /// read out of step.</summary>
    internal static ReadOnlySpan<byte> RemixedRecordLengths =>
        [0, 2, 2, 2, 1, 2, 2, 2, 2, 2, 2, 1, 1, 1, 2, 2, 3, 3, 2, 2, 2, 2, 0, 0, 4, 2, 8, 1, 2, 0, 0, 0, 0, 7, 7, 3, 3, 4, 2, 2];

    /// <summary>ReMixed's own condition types, which the remaster's checker doesn't have or has as others (ReMixed's
    /// BATTLE.BIN 0x80142A78 and 0x8015996C): 1 if the record holds (the set goes on), 0 if not, −1 for the other types
    /// (the game's checker). <paramref name="units"/> are the battle's (21 of 0x200 bytes).
    /// <list type="bullet">
    /// <item>0x14, 0x15 (unit, status): the unit (<see cref="RemixedUnit"/>) has, or hasn't, the status, numbered through
    /// its five current-status bytes (+0x61–0x65, the PS1's +0x58) from the first byte's 0x80 bit (1 Crystal, 2 Dead, 15
    /// Treasure). No such unit: no. 0x0F0's rescue waits on them (Hirame revived, or too late).</item>
    /// <item>0x25 (team, x, y, level): a unit of that team (+0x1EE's bits 4–5, the PS1's +0x1BA) on the tile, or for a
    /// team of 4 or more, a unit of any team but the player's. Vanilla's, which the remaster keeps, wants the unit whose
    /// +4 is the first value (Treasure Hunt's goal tile).</item>
    /// <item>0x26, 0x27 (unit, n): the unit has finished more, or fewer, than n turns this battle (ReMixed's count at
    /// 0x80150284, <see cref="Movement.TurnsEndedBy"/>; its 0x26 also compares the unit's address with n first, which
    /// never holds).</item>
    /// </list>
    /// The others ReMixed adds (0x1C, 0x21–0x24, 0x27) no preset of its uses.</summary>
    internal static long RemixedCheck(byte* units, short* record)
    {
        switch (record[0])
        {
            // Vanilla's "the variable is at least" (2) and "at most" (3) the value (BATTLE.BIN 0x80142694: the
            // variable's value against the record's, signed), which the remaster's evaluator (0x239294) has no case for:
            // there they never held. Of ReMixed's presets only Nightmares' (0xB6) has them, a "var 0x7D at most 4" in
            // each demon's fall (sets 2-6), so no fall ran its block: each demon stayed in its death frame, taking no
            // more damage, and the next never came (a tester; reproduced on the laptop on 0.9.89, 2026-12-04).
            case 2 or 3:
            {
                var value = ReadVariable(record[1]);
                return (record[0] == 2 ? value >= record[2] : value <= record[2]) ? 1 : 0;
            }
            // The remaster can leave an absent roster-backed actor's battle id in an otherwise empty unit slot. Its
            // stock HP/status checker finds that id and reads the zeroed record as HP 0, so Araguay's missing Boco
            // (battle id 0x80) immediately satisfies its loss condition. A condition about an actor that does not
            // exist is false, as ReMixed's own lookup is for the first actual unit.
            case >= 4 and <= 8:
            {
                var id = record[1];
                var found = RemixedUnit(units, id);
                // A fallen unit whose body has turned to a crystal or a treasure chest: the remaster's checker no
                // longer finds it, so "its HP is at most 0" stops holding, as ReMixed's does (on the PS1, Brave
                // Story's seventh round's enemy Zalbag, 0x89, made a crystal by its own event, set 4's, didn't fire
                // that set again over 15,000 frames of turns, 2026-12-04). A fall fails its battle at the end of that
                // turn, long before the body goes; but a battle that ran without its conditions (continued from a
                // save of 0.9.33 or earlier) and got them back with both children of 1-A's last battle gone and no
                // enemy left went to its victory scene (seen in the hidden PC game, 2026-11-25). So in such a battle
                // alone (GoneBodiesFall) the body's HP still counts. Counted always (0.9.37-0.9.88), the set
                // that watched the crystal's fall held at every walk: Brave Story's seventh round played its crystal
                // scene again and again, no turn coming (a tester, 2026-12-04).
                if (found >= 0 && GoneBodiesFall && record[0] is 5 or 6 && BodyGone(units + found * Battle.UnitSize))
                {
                    int hp = *(ushort*)(units + found * Battle.UnitSize + UnitHp);
                    return (record[0] == 5 ? hp >= record[2] : hp <= record[2]) ? 1 : 0;
                }
                if (found >= 0)
                    return -1;
                if (UnitAliases.TryGetValue(id, out var alias) && AliasUnit(units, alias) >= 0)
                    return -1;
                return 0;
            }
            case 0x14 or 0x15:
            {
                var k = RemixedUnit(units, record[1]);
                if (k < 0)
                    return 0;
                int bit = record[2];
                var has = bit is >= 0 and < 40
                          && (units[k * Battle.UnitSize + UnitStatuses + (bit >> 3)] & (0x80 >> (bit & 7))) != 0;
                return has == (record[0] == 0x14) ? 1 : 0;
            }
            case 0x25:
                for (var k = 0; k < Battle.UnitCount; k++)
                {
                    var unit = units + k * Battle.UnitSize;
                    if (unit[1] == 0xFF || unit[UnitX] != record[2] || unit[UnitY] != record[3] || unit[UnitY + 1] >> 7 != record[4])
                        continue;
                    var team = (unit[UnitBaseTeam] & 0x30) >> 4;
                    if (record[1] < 4 ? team == record[1] : team > 0)
                        return 1;
                }
                return 0;
            case 0x26 or 0x27:
            {
                var k = RemixedUnit(units, record[1]);
                if (k < 0)
                    return 0;
                var turns = Movement.TurnsEndedBy(k);
                return (record[0] == 0x26 ? turns > record[2] : turns < record[2]) ? 1 : 0;
            }
            // ReMixed's plain-victory condition is "no live enemy unit remains". The remaster's checker misses the
            // first Brave Story round's event-made Death Knights/monsters, so that round never advances and eventually
            // lets an actor target a unit with no sprite. Check the battle array directly, including all 21 slots.
            // A unit is out as ReMixed's test (0x80183374 through 0x8005E1B0's first row) and the remaster's
            // (0x30FC00 through 0x278FA8) have it: a status the status table marks so (<see cref="OutOfBattle"/>), not
            // Dead, Crystal and Treasure alone. With those three a petrified, vampire (Blood Suck) or invited enemy
            // held the round open for good (the Shrine Knights' first round, a tester, 2026-11-28).
            case 0x16:
                var sawEnemy = false;
                for (var k = 0; k < Battle.UnitCount; k++)
                {
                    var unit = units + k * Battle.UnitSize;
                    if (unit[1] == 0xFF || (unit[UnitBaseTeam] & 0x30) == 0)
                        continue;
                    sawEnemy = true;
                    if (!OutOfBattle(unit))
                    {
                        _victorySawEnemy = true;
                        return 0;
                    }
                }
                _victorySawEnemy |= sawEnemy;
                return _victorySawEnemy ? 1 : 0;
            default:
                return -1;
        }
    }

    /// <summary>A battle unit's current statuses (the PS1's +0x58), its tile (+0x4F x, +0x50 y, +0x51's top bit the level;
    /// the PS1's +0x47) and its base team byte (+0x1EE, the PS1's +0x1BA).</summary>
    private const int UnitStatuses = 0x61, UnitX = 0x4F, UnitY = 0x50, UnitBaseTeam = 0x1EE, UnitHp = 0x30;

    /// <summary>The statuses that put a unit out of the battle (5 bytes, as +0x61-0x65): the remaster's first row of
    /// status masks (0x1411A6A70, made from the status table's flags as a battle loads: 0x274DB0), found through its
    /// test 0x278FA8 (<see cref="OutMaskPattern"/>); null offline.</summary>
    internal static byte* OutMask;
    /// <summary>The status test 0x278FA8 (unit, row): movsxd rax, edx; lea r8, [rcx+0x61]; mov rdx, -0x61; lea r9,
    /// [rax+rax*4]; sub r9, rcx; lea rax, [the masks].</summary>
    internal const string OutMaskPattern = "48 63 C2 4C 8D 41 61 48 C7 C2 9F FF FF FF 4C 8D 0C 80 4C 2B C9 48 8D 05";
    /// <summary>The vanilla table's marks (the remaster's own, read 2026-11-28: Crystal, Dead, Petrify, Invite, Blood
    /// Suck, Treasure), for the offline check and a mask not made yet.</summary>
    internal static ReadOnlySpan<byte> VanillaOutMask => [0x60, 0xC5, 0x00, 0x00, 0x00];

    /// <summary>A unit out of the battle by its statuses (+0x61-0x65), as the game's own victory test counts it.</summary>
    internal static bool OutOfBattle(byte* unit)
    {
        var made = OutMask != null && (OutMask[0] | OutMask[1] | OutMask[2] | OutMask[3] | OutMask[4]) != 0;
        for (var k = 0; k < 5; k++)
            if ((unit[UnitStatuses + k] & (made ? OutMask[k] : VanillaOutMask[k])) != 0)
                return true;
        return false;
    }

    /// <summary>Whether a fallen unit whose body is gone (<see cref="BodyGone"/>) still meets its HP conditions in
    /// <see cref="RemixedCheck"/>: only in a battle continued from a save that kept no battle mark (0.9.33 and
    /// earlier), whose conditions came back after its bodies may have gone (<see cref="KeepBattleMark"/>); each
    /// battle's setup clears it.</summary>
    internal static bool GoneBodiesFall;

    /// <summary>A unit whose body is a crystal (+0x61 &amp; 0x40) or a treasure chest (+0x62 &amp; 1).</summary>
    internal static bool BodyGone(byte* unit) => (unit[UnitStatuses] & 0x40) != 0 || (unit[UnitStatuses + 1] & 0x01) != 0;

    /// <summary>A new scenario setup cannot inherit an earlier battle's observed enemies.</summary>
    internal static void ResetVictoryObservation() => _victorySawEnemy = false;

    /// <summary>ReMixed's lookup of a condition's unit (BATTLE.BIN 0x801585B8): the first battle unit whose battle id
    /// (+0x191, the PS1's +0x161) or sprite set (+0) is <paramref name="id"/>; its index, or −1. An id of
    /// <see cref="UnitAliases"/> that no unit has is the formation's unit of the port's number (<see cref="AliasUnit"/>).</summary>
    internal static int RemixedUnit(byte* units, int id)
    {
        for (var k = 0; k < Battle.UnitCount; k++)
        {
            var unit = units + k * Battle.UnitSize;
            if (unit[0] != 0 && (unit[0x191] == id || unit[0] == id))
                return k;
        }
        if (NameAliases.TryGetValue(id, out var names))
            return NamedPartyUnit(units, names);
        return UnitAliases.TryGetValue(id, out var alias) ? AliasUnit(units, alias) : -1;
    }

    /// <summary>ReMixed's sprite sets that the port gives another number (the build's REMIXED_SPRITE_SETS), as its
    /// conditions name units: side chapter 1-A's young Agrias, 0x22 (the remaster's Mustadio), is the remaster's Agrias,
    /// 0x1E. Its battles name the player's Agrias 0x22: 0x0F1's dialogue on her turn (preset 0xF0, type 0xB), 0x0F5's
    /// failure when she falls (0xF4, type 6: HP at most 0), 0x0EE's and 0x0F4's lines while she stands (0xED and 0xF3,
    /// type 5: HP at least 1).</summary>
    internal static readonly Dictionary<int, int> UnitAliases = new() { [0x22] = 0x1E };

    /// <summary>Battle ids ReMixed's random battles' setup (0x191) gives party units by name as 1-A's battles begin
    /// (battle entries 0x1D7–0x1E0): Bryn or Valmafra (name ids 0x69, 0x21) 0x9A, Lorne or Elias (0x6A, 0x6B) 0x9B. Its
    /// lines and conditions name them so (the river camp's Bryn line and Agrias's choice, set 1: 0x9A and 0x22). The
    /// port never runs 0x191 there, so no unit had them; an id here that no unit has is the party unit of one of its
    /// names (<see cref="NamedPartyUnit"/>).</summary>
    internal static readonly Dictionary<int, ushort[]> NameAliases = new()
    {
        [0x9A] = [0x69, 0x21],
        [0x9B] = [0x6A, 0x6B],
    };

    /// <summary>The event instructions that open or swap a speech box (DisplayMessage, ChangeDialog).</summary>
    private const int DisplayMessage = 0x10, ChangeDialog = 0x51;

    /// <summary>A speech box naming a party member by name (<see cref="NameAliases"/>) who isn't on the field: the battle
    /// data's off-field unit of that name, if the battle has one (its index), else −1. In 1-A's dark-Agrias battle
    /// (0x2EB) the doppelganger's first turn ends with Elias's "..." (0x117, block 2), named 0x9B; with Elias not
    /// deployed (ReMixed doesn't require him) the box had his name and no face, no tail and only the dots, which read
    /// as an empty box (a tester, 2026-11-25; ReMixed on the PS1 has the same gap). That battle keeps the summoning
    /// scene's actor of him off the field (battle id 0x92), whose graphic is his look there. The game's lookup gives a
    /// box no off-field unit (seen on the PC: named 0x92, the box still had none), so the box keeps its place and the
    /// face comes from that unit's graphic (<see cref="StandInFace"/>, read by <see cref="RemixedFaces"/>). Not his
    /// doppelganger, an enemy on the field with the same name.</summary>
    internal static int SpeakerStandIn(byte* units, int id)
    {
        if (UnitAliases.TryGetValue(id, out var sprites))
            return OffFieldUnit(units, sprites);
        if (!NameAliases.TryGetValue(id, out var names))
            return -1;
        for (var k = 0; k < Battle.UnitCount; k++)
        {
            var unit = units + k * Battle.UnitSize;
            if (unit[0] != 0 && unit[1] == 0xFF && unit[0x191] is not (>= FirstPartyId and <= LastPartyId)
                && Array.IndexOf(names, *(ushort*)(unit + 0x1FC)) >= 0)
                return k;
        }
        return -1;
    }

    /// <summary>The battle data's off-field unit of a sprite set (its index), or −1. Side chapter 1-A's Agrias, named
    /// 0x22 (<see cref="UnitAliases"/>), is off the field in her own rescue (0x196, the mod's 0x112 block 4 when Hirame
    /// is raised: "You were cast down from the crag..."), where the battle data keeps her as sprite set 0x1E, battle id
    /// 0x90 (seen on the laptop, 2026-11-29). ReMixed's PS1 shows those lines in boxes with her face; the remaster's
    /// lookup of the sprite set found no formation unit, and her two lines flashed across the screen as caption text
    /// (a tester on 0.9.48-0.9.50, bug 29).</summary>
    internal static int OffFieldUnit(byte* units, int sprites)
    {
        for (var k = 0; k < Battle.UnitCount; k++)
        {
            var unit = units + k * Battle.UnitSize;
            if (unit[0] == sprites && unit[1] == 0xFF && unit[0x191] >= 0x80)
                return k;
        }
        return -1;
    }

    /// <summary>The stand-in's graphic for the speech box the event last opened or swapped (−1: none), and that
    /// instruction's offset (<see cref="RemixedEvents.LastPc"/>).</summary>
    private static int _standInGraphic = -1, _standInPc = -1;

    /// <summary>Notes the speech box an instruction is opening: its stand-in (a battle unit's index, or −1).</summary>
    private static void NoteStandIn(int standIn, int id)
    {
        var graphic = standIn >= 0 && _battleUnits != null ? _battleUnits[standIn * Battle.UnitSize + 0x18F] : -1;
        if (graphic >= 0 && graphic != _standInGraphic)
            _log.Info($"remixed scenarios: a speech box names 0x{id:X}, no one on the field: the face of its off-field "
                      + $"stand-in 0x{_battleUnits![standIn * Battle.UnitSize + 0x191]:X} (battle unit {standIn}, graphic 0x{graphic:X2})");
        _standInGraphic = graphic;
        _standInPc = RemixedEvents.LastPc;
    }

    /// <summary>The face (a graphic) for a speech box with no battle unit while the event still stands on the box an
    /// absent party member's line opened (that instruction, or the wait after it), or −1.</summary>
    internal static int StandInFace()
    {
        var pc = RemixedEvents.LastPc;
        return _standInGraphic >= 10 && pc >= _standInPc && pc - _standInPc <= 0x20 ? _standInGraphic : -1;
    }

    /// <summary>The party unit on the field (battle id 0x78–0x7F) with one of the name ids, or −1.</summary>
    internal static int NamedPartyUnit(byte* units, ushort[] names)
    {
        for (var k = 0; k < Battle.UnitCount; k++)
        {
            var unit = units + k * Battle.UnitSize;
            if (unit[0] != 0 && unit[1] != 0xFF && unit[0x191] is >= FirstPartyId and <= LastPartyId
                && Array.IndexOf(names, *(ushort*)(unit + 0x1FC)) >= 0)
                return k;
        }
        return -1;
    }

    /// <summary>Whether some unit has <paramref name="id"/> as its battle id or sprite set.</summary>
    private static bool AnyUnit(byte* units, int id)
    {
        for (var k = 0; k < Battle.UnitCount; k++)
        {
            var unit = units + k * Battle.UnitSize;
            if (unit[0] != 0 && (unit[0x191] == id || unit[0] == id))
                return true;
        }
        return false;
    }

    /// <summary>The id an event instruction's unit lookup takes for <paramref name="id"/> in one of ReMixed's scenarios:
    /// <list type="bullet">
    /// <item>a unit on the field (+1 not 0xFF) with that battle id or sprite set: the id itself;</item>
    /// <item>else a battle-data unit of that battle id off the field whose name a party unit on the field has
    /// (battle id 0x78-0x7F): that unit's battle id. ReMixed's Preparation Menu puts its second squad in the battle
    /// data's places (1-A's Bryn and Lorne, 0x91 and 0x92), where the remaster's formation gives them party ids, so
    /// their lines named the place-holder and showed no face (seen on the PC, 2026-11-19);</item>
    /// <item>else an id of <see cref="UnitAliases"/>: the battle id of the formation's unit of the port's number
    /// (<see cref="AliasUnit"/>), as the conditions take it; not the battle data's own unit of it (in 1-A's river
    /// camp a place-holder off the field, battle id 0x90);</item>
    /// <item>else the id itself.</item>
    /// </list></summary>
    internal static int EventUnitId(byte* units, int id)
    {
        byte* placeHolder = null;
        for (var k = 0; k < Battle.UnitCount; k++)
        {
            var unit = units + k * Battle.UnitSize;
            if (unit[0] == 0 || (unit[0x191] != id && unit[0] != id))
                continue;
            if (unit[1] != 0xFF)
                return id;
            if (unit[0x191] == id)
                placeHolder = unit;
        }
        if (placeHolder != null)
        {
            var name = *(ushort*)(placeHolder + 0x1FC);
            for (var k = 0; name != 0 && k < Battle.UnitCount; k++)
            {
                var unit = units + k * Battle.UnitSize;
                if (unit[0] != 0 && unit[1] != 0xFF && unit[0x191] is >= FirstPartyId and <= LastPartyId
                    && *(ushort*)(unit + 0x1FC) == name)
                    return unit[0x191];
            }
            return id;
        }
        if (NameAliases.TryGetValue(id, out var names))
        {
            var named = NamedPartyUnit(units, names);
            return named >= 0 ? units[named * Battle.UnitSize + 0x191] : id;
        }
        if (!UnitAliases.TryGetValue(id, out var alias))
            return id;
        var stands = AliasUnit(units, alias);
        return stands >= 0 ? units[stands * Battle.UnitSize + 0x191] : id;
    }

    /// <summary>The battle ids the remaster's formation gives the party's units (0x78 on; a sixth after them,
    /// <see cref="SixPlaces"/>).</summary>
    internal const byte FirstPartyId = 0x78, LastPartyId = 0x7F;

    /// <summary>The formation's unit of sprite set <paramref name="sprites"/>: a roster unit (+1, its roster slot, not
    /// 0xFF as the battle data's units have) with a formation's battle id (0x78–0x7C, as the remaster's lookup 0x239144
    /// wants for a sprite set); not a scene's actor of the same sprite set (1-A's Agrias, battle id 0x90) or a battle
    /// data's unit of it (0x0F1's battle has one, battle id 0x7B, on the PS1). Its index, or −1.</summary>
    internal static int AliasUnit(byte* units, int sprites)
    {
        for (var k = 0; k < Battle.UnitCount; k++)
        {
            var unit = units + k * Battle.UnitSize;
            if (unit[1] != 0xFF && unit[0] == sprites && unit[0x191] is >= FirstPartyId and <= LastPartyId)
                return k;
        }
        return -1;
    }

    /// <summary>The unit a record of the game's checker names, for one of ReMixed's scenarios: for a type that names a
    /// unit (4–8: there, or its HP at least, at most, its HP % at least, at most; 0xB: the acting unit) an id of
    /// <see cref="UnitAliases"/> that no unit has becomes the battle id of the formation's unit it stands for, which the
    /// checker finds first (by battle id, 0x27260C; the first unit with it, and battle ids can repeat: on the PS1 a
    /// battle data's unit of 0x0F1's has the young Agrias's) and which type 0xB compares with the acting unit's first.</summary>
    internal static int GameUnitId(byte* units, int type, int id)
    {
        if (type is < 4 or > 8 and not 0xB)
            return id;
        if (NameAliases.TryGetValue(id, out var names))
        {
            if (AnyUnit(units, id))
                return id;
            var named = NamedPartyUnit(units, names);
            return named >= 0 ? units[named * Battle.UnitSize + 0x191] : id;
        }
        if (!UnitAliases.TryGetValue(id, out var alias))
            return id;
        for (var k = 0; k < Battle.UnitCount; k++)
        {
            var unit = units + k * Battle.UnitSize;
            if (unit[0x191] == id || unit[0] == id)
                return id;
        }
        var stands = AliasUnit(units, alias);
        return stands >= 0 ? units[stands * Battle.UnitSize + 0x191] : id;
    }

    /// <summary>An instruction of a ReMixed event about to run: a MESSAGE (0x10, its line's Id a u32 at +3) or 0x51 (at
    /// +2), in the remaster's layout as the build converts them. The build gives each its line's Id; where ReMixed's
    /// code writes a message number n in as it runs (0xE6, into the Id's low half: 0x40000 + n), this gives it the
    /// line's Id. One with its line's Id is past the count, so it's left alone.</summary>
    internal static void MoveMessage(byte* instruction)
    {
        var at = instruction[0] switch { 0x10 => MessageAt, 0x51 => ChangeAt, _ => 0 };
        if (at == 0 || RunningEvent == null || !Messages.TryGetValue(*RunningEvent, out var lines))
            return;
        var message = (long)*(uint*)(instruction + at) - LineIdBase;
        if (message < 1 || message > lines.Count)
            return;
        *(uint*)(instruction + at) = (uint)(LineIdBase + lines.Base + message);
        if (_log != null && MovedNoted.Add(*RunningEvent * 0x10000 + (int)message))
            _log.Info($"remixed scenarios: event {*RunningEvent}'s message {message} shown as line {LineIdBase + lines.Base + message}");
    }

    /// <summary>The file's records into the tables: u16 count, the scenario records; u16 count, the formation records;
    /// u16 count, (u16 location, u16 scenario) pairs; u16 count, (u16 event, u16 message base, u16 messages); u16 count,
    /// (u16 scenario, u16 its hand-off, u8 mode, with <see cref="SaveBeforeOffer.SaveFirst"/> for the save screen
    /// first) for <see cref="Offers"/>. A scenario id the table has already is replaced.</summary>
    internal static (int Scenarios, int Formations) Add(byte[] data)
    {
        var at = 0;
        int Count() { var n = BitConverter.ToUInt16(data, at); at += 2; return n; }
        var scenarios = Count();
        for (var k = 0; k < scenarios; k++, at += ScenarioSize)
        {
            var record = data.AsSpan(at, ScenarioSize).ToArray();
            Presets[BitConverter.ToUInt16(record)] = BitConverter.ToUInt16(record, ConditionsKey);
            EntriesUsed.Add(BitConverter.ToUInt16(record, 7));
            BitConverter.TryWriteBytes(record.AsSpan(ConditionsKey), (ushort)SafeConditions);
            PutScenario(record);
        }
        var formations = Count();
        for (var k = 0; k < formations; k++, at += FormationSize)
        {
            var id = BitConverter.ToUInt16(data, at + FormationId);
            if (id >= FormationCount)
                throw new InvalidDataException($"formation 0x{id:X} is past the table");
            data.AsSpan(at, FormationSize).CopyTo(new Span<byte>(Formations + id * FormationSize, FormationSize));
            AddedFormations.Add(id);
        }
        if (at < data.Length)
        {
            var missions = Count();
            for (var k = 0; k < missions; k++, at += 4)
                Missions[BitConverter.ToUInt16(data, at)] = BitConverter.ToUInt16(data, at + 2);
        }
        if (at < data.Length)
        {
            var events = Count();
            for (var k = 0; k < events; k++, at += 6)
                Messages[BitConverter.ToUInt16(data, at)] = (BitConverter.ToUInt16(data, at + 2), BitConverter.ToUInt16(data, at + 4));
        }
        if (at < data.Length)
        {
            var offers = Count();
            for (var k = 0; k < offers; k++, at += 5)
                Offers.Add((BitConverter.ToUInt16(data, at), BitConverter.ToUInt16(data, at + 2), data[at + 4]));
        }
        if (at < data.Length)
        {
            var own = Count();
            for (var k = 0; k < own; k++, at += 2 + EntryBytes)
            {
                var records = (byte*)NativeMemory.Alloc(EntryBytes);
                data.AsSpan(at + 2, EntryBytes).CopyTo(new Span<byte>(records, EntryBytes));
                OwnEntries[BitConverter.ToUInt16(data, at)] = (nint)records;
            }
        }
        if (at < data.Length)
        {
            var named = Count();
            for (var k = 0; k < named; k++)
            {
                int from = BitConverter.ToUInt16(data, at), to = BitConverter.ToUInt16(data, at + 2), mode = data[at + 4];
                var names = new string[data[at + 5]];
                at += 6;
                for (var n = 0; n < names.Length; n++)
                {
                    names[n] = Encoding.UTF8.GetString(data, at + 1, data[at]);
                    at += 1 + data[at];
                }
                NamedHandOffs.Add((from, to, mode, names));
            }
        }
        if (at < data.Length)
        {
            var postings = Count();
            for (var k = 0; k < postings; k++, at += 8)
                Postings.Add((BitConverter.ToUInt16(data, at), BitConverter.ToUInt16(data, at + 2),
                              BitConverter.ToUInt16(data, at + 4), BitConverter.ToUInt16(data, at + 6)));
        }
        if (at < data.Length)
        {
            var battles = Count();
            for (var k = 0; k < battles; k++)
            {
                int scenario = BitConverter.ToUInt16(data, at), first = BitConverter.ToUInt16(data, at + 2),
                    second = BitConverter.ToUInt16(data, at + 4);
                var events = new int[data[at + 6]];
                at += 7;
                for (var n = 0; n < events.Length; n++, at += 2)
                    events[n] = BitConverter.ToUInt16(data, at);
                MenuBattles[scenario] = ((ushort)first, (ushort)second, events);
            }
        }
        if (at < data.Length)
        {
            var rumors = Count();
            for (var k = 0; k < rumors; k++, at += 12)
                ConditionalRumors.Add((BitConverter.ToUInt16(data, at), BitConverter.ToUInt16(data, at + 2),
                                       BitConverter.ToUInt16(data, at + 4), BitConverter.ToUInt16(data, at + 6),
                                       BitConverter.ToUInt16(data, at + 8), BitConverter.ToUInt16(data, at + 10)));
        }
        if (at < data.Length)
        {
            var reloads = Count();
            for (var k = 0; k < reloads; k++, at += 4 + EntryBytes)
            {
                var records = (byte*)NativeMemory.Alloc(EntryBytes);
                data.AsSpan(at + 4, EntryBytes).CopyTo(new Span<byte>(records, EntryBytes));
                ReloadEntries[(BitConverter.ToUInt16(data, at), BitConverter.ToUInt16(data, at + 2))] = (nint)records;
            }
        }
        if (at < data.Length)
        {
            var codes = Count();
            for (var k = 0; k < codes; k++, at += 6)
                RumorCodes.Add((BitConverter.ToUInt16(data, at), BitConverter.ToUInt16(data, at + 2),
                                BitConverter.ToUInt16(data, at + 4)));
        }
        if (at < data.Length)
        {
            var visits = Count();
            for (var k = 0; k < visits; k++, at += 2)
                Visits.Add(BitConverter.ToUInt16(data, at));
        }
        if (data.Length - at == 4 + EntryBytes)
        {
            // The earlier data carried only OronJoker's alternate entry.
            _betaScenario = BitConverter.ToUInt16(data, at);
            _betaCameoOneIn = BitConverter.ToUInt16(data, at + 2);
            AddBetaCameo(0x88, data.AsSpan(at + 4, EntryBytes));
        }
        else if (data.Length - at >= 6)
        {
            var count = BitConverter.ToUInt16(data, at + 4);
            if (data.Length - at == 6 + count * (2 + EntryBytes))
            {
                _betaScenario = BitConverter.ToUInt16(data, at);
                _betaCameoOneIn = BitConverter.ToUInt16(data, at + 2);
                at += 6;
                for (var k = 0; k < count; k++, at += 2 + EntryBytes)
                    AddBetaCameo(BitConverter.ToUInt16(data, at), data.AsSpan(at + 2, EntryBytes));
            }
        }
        return (scenarios, formations);
    }

    private static void AddBetaCameo(int actor, ReadOnlySpan<byte> entry)
    {
        var records = (byte*)NativeMemory.Alloc(EntryBytes);
        entry.CopyTo(new Span<byte>(records, EntryBytes));
        BetaCameos.Add((actor, (nint)records));
    }

    /// <summary>
    /// ReMixed's battles played after a scene on their own map (the build's MENU_BATTLES): the mod's scenario -> the
    /// formations of its battle and the events whose scene hands on to it. ReMixed's scene hands on to its Preparation
    /// Menu, whose Start Battle sets the battle up again and runs the scenario's event once more, with var 0x3A = the event
    /// the scene noted in var 0x3E: the event's opening keeps var 0x3A in var 0x18 and, finding it var 0x27, skips the
    /// scene (GOTO ff), and the battle begins. The mod's scene hands on to its scenario itself, whose record has no
    /// formations (so the scene runs without one, as ReMixed's does); <see cref="PrepareMenuBattle"/> sets that second run
    /// up as the menu does.
    /// </summary>
    internal static readonly Dictionary<int, (ushort First, ushort Second, int[] Events)> MenuBattles = [];
    /// <summary>A scenario record's two music tracks (+5, +6), and each of <see cref="MenuBattles"/>' own as the build
    /// gave them (<see cref="PrepareMenuBattle"/>).</summary>
    internal const int MusicAt = 5;
    private static readonly Dictionary<int, (byte, byte)> MenuMusic = [];

    /// <summary>Before the setup reads the scenario's record (<see cref="Setup"/>): for a scenario of
    /// <see cref="MenuBattles"/>, its second run (var 0x3E names one of its events: its scene just ran and handed on to
    /// it) gets its battle's formations in the record and var 0x3A = that event, and var 0x3E is cleared; any other run
    /// (from the world map) gets none, so its scene runs first.</summary>
    internal static void PrepareMenuBattle(int scenario)
    {
        if (!MenuBattles.TryGetValue(scenario, out var battle))
            return;
        var record = FindRecord(scenario);
        if (record == null)
            return;
        var noted = Nemesis.GetVariable(0x3E);
        var start = BattleStart == null ? 0 : *BattleStart;
        var run = MenuBattleRun(Array.IndexOf(battle.Events, noted) >= 0, BegunAgain(start), SaveOptions.HeldBack);
        var second = run != MenuRun.Scene;
        // A battle continued from its save has the save's own second group and tracks, in its copy of the variables
        // (the live ones are the title's, or those of the game that was in play when it was loaded).
        var continued = run == MenuRun.Again && start == StartContinued && SavedVariables != 0;
        int Var(int id) => continued ? SaveOptions.ReadIn(SavedVariables, id) : Nemesis.GetVariable(id);
        (ushort? Group, (byte, byte)? Music) last = default;
        if (run == MenuRun.Again && !continued)
            LastMenuRuns.TryGetValue(scenario, out last);
        var group = last.Group ?? SecondGroup(battle.Second, SecondGroupsOn ? Var(0x36) : 0);
        *(ushort*)(record + 9) = second ? battle.First : (ushort)0;
        *(ushort*)(record + 0xB) = second ? group : (ushort)0;
        // Its two tracks, as the menu took them: the scene's opening leaves the battle's record in vars 0x3A-0x3C, its
        // music in var 0x3C's high bytes (the build's battle_music). The scene fades its own track out as it ends, and
        // the record has none (the scene's run plays its own), so the battle began in silence (a tester, 2026-11-22:
        // Mount Bervenia's). The scene's run gets the record's own back. A battle retried has no var 0x3C at its setup:
        // it gets the tracks its run had last.
        if (!MenuMusic.TryGetValue(scenario, out var own))
            MenuMusic[scenario] = own = (record[MusicAt], record[MusicAt + 1]);
        var tracks = Var(0x3C);
        var (first, battleTrack) = ((byte)(tracks >> 16), (byte)(tracks >> 24));
        var given = (run == MenuRun.AfterScene || continued) && own == (0, 0) && first != 0 && battleTrack != 0;
        var music = given ? (first, battleTrack) : last.Music ?? own;
        record[MusicAt] = music.Item1;
        record[MusicAt + 1] = music.Item2;
        if (second)
            LastMenuRuns[scenario] = (group, ((byte)record[MusicAt], (byte)record[MusicAt + 1]));
        if (run == MenuRun.AfterScene)
        {
            Nemesis.SetVariable(0x3A, noted, 0);
            Nemesis.SetVariable(0x3E, 0, 0);
        }
        if (second)
            _log?.Info($"remixed scenarios: scenario 0x{scenario:X}'s battle plays tracks 0x{record[MusicAt]:X2} and "
                       + $"0x{record[MusicAt + 1]:X2}" + (given ? " (the scene's, var 0x3C)"
                           : last.Music != null ? " (its last run's)" : " (its record's)"));
        _log?.Info($"remixed scenarios: scenario 0x{scenario:X} " + run switch
        {
            MenuRun.AfterScene => $"sets its battle up after event 0x{noted:X}'s scene (formations 0x{battle.First:X}, 0x{group:X})",
            MenuRun.Again => $"sets its battle up again, continued or retried (formations 0x{battle.First:X}, 0x{group:X}; "
                             + $"its variables are put back after the setup; the game's start {start})",
            _ => "plays its scene first, without a formation",
        });
    }

    internal enum MenuRun { Scene, AfterScene, Again }

    /// <summary>How the game starts the battle being set up ([0x2FF9E2C]): 0 anew, 1 a mid-battle save continued (the
    /// title's Continue, or Load from the world map or a battle's System Menu), 3 "Change Formation and Retry", 4 "Retry
    /// from Start of Battle" (2 is a return to the world map). It holds through the setup and is 0 once the battle runs.</summary>
    internal static int* BattleStart;
    internal const int StartContinued = 1, StartNewFormation = 3, StartFromStart = 4;
    /// <summary>The variables in the mid-battle save just read, in its place in the battle's block (0x81A0E8), laid out as
    /// the live ones (<see cref="SaveOptions.ReadIn"/>): the game puts them back only after the setup.</summary>
    internal static nint SavedVariables;

    /// <summary>Whether a <see cref="BattleStart"/> is a battle begun again or continued, not a new one.</summary>
    internal static bool BegunAgain(int start) => start is StartContinued or StartNewFormation or StartFromStart;

    /// <summary>Which run of a battle of <see cref="MenuBattles"/> a setup is: its battle's again, for a battle continued
    /// from a save or begun again from the System Menu (<paramref name="begunAgain"/>, the game's own word for it,
    /// <see cref="BegunAgain"/>; or <paramref name="heldBack"/>, no options in the variables,
    /// <see cref="SaveOptions.HeldBack"/>), which is set up before the save's variables are put back, so with no note of
    /// its own; its battle's, after its scene noted itself (<paramref name="noted"/>); else its scene's. Only a battle is
    /// begun again or continued, never the scene that comes before it: the scene's run has no encounter, so no save.
    /// "Change Formation and Retry" in 1-A's desert battle (0x2ED) crashed the game (a player on the Deck, 0.9.45,
    /// 2026-11-28: a fault at exe+0x202804 as the formation came up): the retry took the scene's run, with no formation
    /// in the record. That fix (0.9.47) told a battle begun again only by its empty variables; the game's own word for the
    /// start doesn't depend on what is in them.</summary>
    internal static MenuRun MenuBattleRun(bool noted, bool begunAgain, bool heldBack) =>
        begunAgain || heldBack ? MenuRun.Again : noted ? MenuRun.AfterScene : MenuRun.Scene;

    /// <summary>At a new battle's first walk: whether a battle of <see cref="MenuBattles"/> with var 0x3A already one of
    /// its events (<paramref name="marked"/>), which skips its scene, was never made ready: its record has no
    /// <paramref name="formation"/> (its scene's run), or no unit is in the battle's turns (<paramref name="inTurns"/>,
    /// <see cref="JumpPreview.AnyInTurns"/>), which every unit is once the formation is confirmed, before the first walk.</summary>
    internal static bool SkipsItsScene(int formation, bool inTurns, int marked, int[] events) =>
        (formation == 0 || !inTurns) && marked != 0 && Array.IndexOf(events, marked) >= 0;

    /// <summary>A battle of <see cref="MenuBattles"/> that <see cref="SkipsItsScene"/> plays its scene after all: var 0x3A
    /// is cleared, and the scene hands on to the battle's formation as ever. A player on Nexus (2026-12-24) got there each
    /// time they went into Finnath Creek, two days after starting chapter 4, though the event that ran is of 1-A's battle
    /// at Yuguewood: the scene was skipped, the formation never came up, nobody of the party's was in the battle, and the
    /// game closed as it drew the turn order with no unit in it (exe+0x21690A, <see cref="JumpPreview"/>). How the game was
    /// brought there isn't known; the same state set by hand gives the player's log line for line and the same fault
    /// (tests/quick/menu-battle-unready.txt).</summary>
    private static void KeepScene(int scenario)
    {
        if (!MenuBattles.TryGetValue(scenario, out var battle))
            return;
        var record = FindRecord(scenario);
        var marked = Nemesis.GetVariable(0x3A);
        var inTurns = _battleUnits == null || JumpPreview.AnyInTurns(_battleUnits);
        if (record == null || !SkipsItsScene(*(ushort*)(record + 9), inTurns, marked, battle.Events))
            return;
        Nemesis.SetVariable(0x3A, 0, 0);
        _log?.Warn($"remixed scenarios: scenario 0x{scenario:X} would skip its scene and begin its battle without its "
                   + $"formation (var 0x3A = 0x{marked:X}, formation 0x{*(ushort*)(record + 9):X} in its record, "
                   + $"{(inTurns ? "units" : "no unit")} in the battle's turns, var 0x3E = 0x{Nemesis.GetVariable(0x3E):X}, "
                   + $"side chapter {Nemesis.GetVariable(0x2EC)}, story 0x{Nemesis.GetVariable(StoryProgress):X}, continued "
                   + $"{SaveFiles.ResumedBattle}): the scene plays and hands on to it");
    }

    /// <summary>Each battle of <see cref="MenuBattles"/>' second group and tracks as its battle's run last had them, for
    /// the same battle retried (its setup has no var 0x36 or 0x3C to read).</summary>
    private static readonly Dictionary<int, (ushort? Group, (byte, byte)? Music)> LastMenuRuns = [];

    /// <summary>A scene of <see cref="MenuBattles"/> that noted itself (var 0x3E, <paramref name="noted"/>) and ended
    /// without handing on to its battle (its question answered no: on the PS1 the note only counts once the menu has set
    /// var 0x3A from it) leaves the note behind; with the world map running, the next start of that scenario is its scene
    /// again, not the battle's run (seen on the PC: 0x0F0's rescue declined, then started again, went to its battle
    /// without its scene). A scene's hand-off goes on to its battle's run without the world map in between.</summary>
    internal static void ClearStaleNote(int noted)
    {
        if (noted == 0 || !MenuBattles.Values.Any(b => Array.IndexOf(b.Events, noted) >= 0))
            return;
        Nemesis.SetVariable(0x3E, 0, 0);
        _log?.Info($"remixed scenarios: event 0x{noted:X}'s scene note (var 0x3E) cleared on the world map: its battle "
                   + "wasn't set up after it");
    }

    /// <summary>Whether a marked second group is put in when the scene's run set it, as ReMixed's Preparation Menu does
    /// (0x0F1's, seen on the PS1: a squad of 4 and one of 2). It was off while two groups put in for the battle's run
    /// never commenced (0x0F0's, seen on the PC 2026-11-12): 4 + 2 is six places, and the remaster took five at most;
    /// <see cref="SixPlaces"/> lets it take six (tools/check_story_regressions.py checks every battle's places).</summary>
    internal static bool SecondGroupsOn = true;

    /// <summary>The build's mark on a battle's second group that ReMixed's code sets only under an IF (0x0EE's with Bryn
    /// and Lorne along, 0x0F1's): the build's MENU_SECOND_GROUP.</summary>
    internal const ushort SecondGroupMark = 0x8000;

    /// <summary>A battle's second group as its scene's run left it: a marked one only when ReMixed's code set its second
    /// group's variable (var 0x36, <paramref name="setByCode"/>), as its Preparation Menu reads it.</summary>
    internal static ushort SecondGroup(ushort second, int setByCode) =>
        (second & SecondGroupMark) == 0 ? second : setByCode != 0 ? (ushort)(second & ~SecondGroupMark) : (ushort)0;

    /// <summary>A scenario's record in the remaster's table, or null.</summary>
    internal static byte* FindRecord(int scenario)
    {
        for (var k = 0; k < ScenarioRoom && Id(Scenarios + k * ScenarioSize) != 0; k++)
        {
            var record = Scenarios + k * ScenarioSize;
            if (Id(record) == scenario)
                return record;
        }
        return null;
    }

    /// <summary>The battle entry's records: the game's; a map reload's of an entry ReMixed's code names, where the port
    /// keeps it elsewhere (<see cref="ReloadEntries"/>, by var 0x27 and the entry asked); or for a scenario of
    /// <see cref="OwnEntries"/> (var 0x27, the scenario being set up) its own.</summary>
    [UnmanagedCallersOnly]
    private static byte* EntryRecords()
    {
        var records = GameEntryRecords();
        try
        {
            var scenario = Nemesis.GetVariable(0x27);
            var reload = ReloadRecords(scenario, EntryAsked == null ? -1 : *EntryAsked);
            if (records != null && reload != null)
            {
                if (ReloadEntriesNoted.Add((scenario, *EntryAsked)))
                    _log?.Info($"remixed scenarios: scenario 0x{scenario:X}'s map reload takes entry 0x{*EntryAsked:X}'s "
                               + "units from the mod's file (MAP_RELOAD)");
                return reload;
            }
            if (records != null && scenario == _betaScenario && _betaCameoEntry != null)
                return _betaCameoEntry;
            if (records != null && OwnEntries.TryGetValue(scenario, out var own))
            {
                if (OwnEntriesNoted.Add(scenario))
                    _log?.Info($"remixed scenarios: scenario 0x{scenario:X} takes its units from the mod's file");
                return (byte*)own;
            }
        }
        catch (Exception e)
        {
            _log?.Error($"remixed scenarios: the battle entry's records: {e.Message}");
        }
        return records;
    }

    /// <summary>The records a map reload of <paramref name="entry"/> takes in <paramref name="scenario"/>
    /// (<see cref="ReloadEntries"/>), or null for the game's (or the scenario's own).</summary>
    internal static byte* ReloadRecords(int scenario, int entry) =>
        ReloadEntries.TryGetValue((scenario, entry), out var records) ? (byte*)records : null;

    /// <summary>A roster slot's name (+0xDC, UTF-8 up to its first 0), trimmed.</summary>
    internal static string RosterName(int slot)
    {
        var name = _roster + slot * UnitTables.RosterSize + RosterNameAt;
        var length = 0;
        while (length < NameBytes && name[length] != 0)
            length++;
        return Encoding.UTF8.GetString(name, length).Trim();
    }

    /// <summary>The end of the game moved to the Depths' Regular Ending (<see cref="Funeral"/>), when the file hands the
    /// funeral on to the Depths: the scenario end's test of var 0x27 against 0x147 tests <see cref="RegularEnding"/>.</summary>
    private static void InstallEnding(GameImage image)
    {
        if (!Offers.Exists(o => o.From == Funeral))
            return;
        EndingTestAt = image.FindUnique(EndingTestPattern);
        GameImage.WriteCode(EndingTestAt + 6, BitConverter.GetBytes(RegularEnding));
        _endingMoved = true;
        _log.Info($"remixed scenarios: the game ends at the Depths' Regular Ending (scenario 0x{RegularEnding:X}), not " +
                  $"after the funeral (0x{Funeral:X}), as in ReMixed");
    }

    /// <summary>A scenario's map-settings word from its record (the scenario it hands on to, the mode); null if the table
    /// hasn't it.</summary>
    internal static (int To, int Mode)? GetHandOff(int scenario)
    {
        for (var k = 0; k < ScenarioRoom && Id(Scenarios + k * ScenarioSize) != 0; k++)
        {
            var record = Scenarios + k * ScenarioSize;
            if (Id(record) == scenario)
                return (record[0x12] | record[0x13] << 8, record[0x14]);
        }
        return null;
    }

    /// <summary>A scenario's map-settings word, in its record (+0x12 the scenario's low byte, +0x13 its high bits, +0x14
    /// the mode: the setup builds the word as +0x12 + 0x400 × +0x13 | 0x100 × +0x14); false if it isn't in the table.</summary>
    internal static bool SetHandOff(int scenario, int to, int mode)
    {
        for (var k = 0; k < ScenarioRoom && Id(Scenarios + k * ScenarioSize) != 0; k++)
        {
            var record = Scenarios + k * ScenarioSize;
            if (Id(record) != scenario)
                continue;
            record[0x12] = (byte)to;
            record[0x13] = (byte)(to >> 8);
            record[0x14] = (byte)mode;
            // The table the world setup filled from the records is what the scenario's end reads: set as the scenario
            // starts (a hand-off by name), the record alone came too late (seen on the PC: scenario 2 went on to 3).
            if (RemixedEvents.MapSettings != null && scenario < 0x400)
                RemixedEvents.MapSettings[scenario] = (ushort)((to & 0xFF) + ((to >> 8) << 10) | mode << 8);
            return true;
        }
        return false;
    }

    private static void PutScenario(ReadOnlySpan<byte> record)
    {
        var id = BitConverter.ToUInt16(record);
        var k = 0;
        while (k < ScenarioRoom && Id(Scenarios + k * ScenarioSize) != 0 && Id(Scenarios + k * ScenarioSize) != id)
            k++;
        if (k >= ScenarioRoom - 1)
            throw new InvalidDataException("the scenario table is full");
        var end = Id(Scenarios + k * ScenarioSize) == 0;
        record.CopyTo(new Span<byte>(Scenarios + k * ScenarioSize, ScenarioSize));
        if (end)
            new Span<byte>(Scenarios + (k + 1) * ScenarioSize, ScenarioSize).Clear();
    }
}
