using System.Runtime.InteropServices;
using System.Text.Json;

namespace IvaliceRemixed.Patches;

/// <summary>
/// ReMixed's Dispatch Missions in the Tavern, in Errands' place (as ReMixed's replaces vanilla's errands), with the
/// remaster's native errand controls: a virtual catalog of Propositions, repeatable Jobs, Special Training and the
/// current Contest uses the native list, roster picker, away-unit locks, timers, cancellation/recall and report
/// screens. The remaster's 96 errands can no longer be started; ones already under way still come back.
/// </summary>
internal static unsafe class TavernStorage
{
    internal const uint Ps1Count = 0x80057CE8, Ps1Records = 0x80057EEC, Ps1States = 0x80057978;
    internal const int RecordBytes = 9, Records = 8, NativeRecords = 14, StatesBytes = 48;
    internal const int FirstState = 0x360, LastState = 0x3BF;
    internal const int NativeRows = 96, TrainingFirst = 89, TrainingLast = 95,
                       TrainingTextFirst = 96, TrainingTextLast = 102,
                       PropositionTextFirst = 103, PropositionTextLast = 194,
                       JobTextFirst = 195, JobTextLast = 198,
                       ContestTextFirst = 199, ContestTextLast = 210,
                       DispatchMenuFirst = 211, DispatchMenuLast = 221,
                       DispatchTextLast = DispatchMenuLast, ProfitRowBytes = 0x17;
    internal const int DispatchScenario = 0x355;
    /// <summary>The Tavern screen's states (its +0x98, set by <see cref="BarStateAt"/>): 0 the farewell, 1 its menu,
    /// 2 Rumors, 4 Errands, 5 Errands while the story keeps them locked. Each frame the world map's Tavern state
    /// (0x2D5210) asks the screen for a request (<see cref="BarRequestAt"/>: the first int it fills in) and acts on it:
    /// 0 leave, 2 open Rumors (0x36EE50, which also pushes the world map's Rumors state), 4 Errands, 5 the locked
    /// Errands' note; -1 is nothing. Its menu (0x19F498) requests 4 or 5 for its second button, by whether that
    /// button is enabled, and 2 for any other (seen in the PC game, 2026-11-18). Dispatch Missions replaces Errands
    /// there (tools/build_mod.py, TAVERN_MENU_ROW), as ReMixed's replaces vanilla's errands.</summary>
    internal const int MenuState = 1, RumorsRequest = 2, ErrandsRequest = 4, LockedErrandsRequest = 5, NoRequest = -1,
                       MenuAt = 0x68, MenuCursorAt = 0x1F0, MissionsButton = 2, RumorsCrumb = 0x731;
    /// <summary>The Tavern screen's rumor list (its +0x70), laid out as the Errands screen is: its layout text nodes
    /// from the one at its +0x1B8 (the heading "Rumors", 0x741, the 5th; seen in the PC game, 2026-11-18), and its
    /// prompt, "Select a rumor to learn more." (0x749), the node at +0x378 with its text at +0x3C8, set through the
    /// formatter at +0x3A8 (<see cref="ApplyProfitPrompt"/>'s, which the Errands screen's has at the same places).
    /// The catalog's list state is 4; its roster picker 6.</summary>
    internal const int RumorsAt = 0x70, RumorsLayoutAt = 0x1B8, RumorsHeadText = 0x741, RumorsHelpText = 0x749,
                       PromptNodeAt = 0x378, PromptTextAt = 0x3C8, PromptFormatAt = 0x3A8, CatalogListState = 4;
    /// <summary>The Tavern menu's setup (0x19F330) asks the unlock table whether Errands are open (0xFF8A4, row
    /// 0xC94) and builds UIMenuButtonLeft row 3 if so, row 7 (Errands as a locked "???") if not: that call, which
    /// <see cref="OnTavernUnlock"/> answers with ReMixed's unlock of Dispatch Missions instead.</summary>
    internal const string TavernUnlockPattern = "BA 94 0C 00 00 E8 ?? ?? ?? ?? 8A C8 C7 44 24 20 17 00 00 00 F6 D9";
    internal const int TavernUnlockCallAt = 5;
    internal const string CatalogFileName = "dispatch-missions.json";
    private const byte DispatchRecord = 0x80;
    private const int NumericTemplateRow = 89;
    // ProfitMain's row renderer receives this object at +0x30, so its decompiled formatter fields
    // (+0x6F8/+0x6FC/+0x700) live at these offsets from the actual ProfitMain object.
    private const int ProfitCostTextOffset = 0x728, ProfitDayStartTextOffset = 0x72C,
                      ProfitDayEndTextOffset = 0x730;
    private const int EmptyUiText = 0x74C;
    /// <summary>The Errands screen's layout text nodes (vtable-checked, <see cref="LayoutNodeBytes"/> apart, from the
    /// one at its +0x420): the column heads "Days" and "Finder's Fee", and the "-" each row copies for a job with no
    /// days, are three of them (seen in the PC game, 2026-11-18, as the 14th, 15th and 8th). A node's UI text is at
    /// +0xF8, re-read when +0x13C is set; a row's nodes are copied from these as the list is shown (0x3F0E40).</summary>
    private const int ColumnHeadAnchor = 0x420, LayoutNodeBytes = 0x1C8, LayoutNodesScanned = 24,
                      NodeTextAt = 0xF8, NodeDirtyAt = 0x13C, DaysHeadText = 0x74F, FeeHeadText = 0x750,
                      NoDaysText = 0x75A, NoErrandsText = 0x758, ErrandsHeadingText = 0x74E;
    private static readonly List<(nint Node, int Text)> ColumnHeads = [];
    private static nint _emptyListNode;

    internal const string DayChangePattern =
        "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 41 54 41 55 41 56 41 57 48 83 EC 30 BB 2E 00 00 00 8B CB E8";
    internal const string ErrandLoopPattern =
        "8A 15 ?? ?? ?? ?? 33 ED 45 33 FF 45 33 F6 8D 4D 20 84 D2 0F 84 ?? ?? ?? ?? 48 8D 1D ?? ?? ?? ?? 8A 4B FE F6 C1 04";
    internal const string CountDownsPattern = "41 BF 60 00 00 00 48 8D 15 ?? ?? ?? ?? 45 8B CF 44 0F B6 02";
    internal const string ErrandListPattern =
        "48 89 5C 24 10 48 89 6C 24 18 48 89 74 24 20 57 48 83 EC 30 4C 8B 05 ?? ?? ?? ?? 48 8B E9";
    internal const string NewInMenuPattern =
        "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 48 83 EC 20 33 DB 83 FA 05 0F 8F";
    internal const string ReportPattern =
        "48 89 5C 24 18 48 89 6C 24 20 48 89 4C 24 08 56 57 41 54 41 56 41 57 48 83 EC 20 48 63 41 2C 4C 8D 25";
    internal const string ProfitRowsPattern =
        "01 02 01 01 02 05 05 08 01 04 00 01 06 01 01 01 0D 01 01 04 0C 05 00";
    internal const string NumericProfitPattern =
        "44 8B 05 ?? ?? ?? ?? 4C 8D 1D ?? ?? ?? ?? 4C 8B D1 48 63 C2 48 6B C8 17";
    internal const string PreparePattern =
        "48 8B C4 48 89 58 08 48 89 70 10 48 89 78 18 55 41 54 41 55 41 56 41 57 48 8D A8 08 FC FF FF 48 81 EC D0 04 00 00";
    internal const string SendPattern =
        "40 53 48 83 EC 30 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 44 24 28 BB 2C 00 00 00 8B CB E8";
    internal const string TableRowPattern =
        "40 53 48 83 EC 20 8B DA 8B D1 48 8B 0D ?? ?? ?? ?? 48 85 C9 74 ?? E8 ?? ?? ?? ?? 4C 8B C0 " +
        "48 85 C0 74 ?? 8B 48 0C 83 E9 02 83 F9 01 77 ?? 48 8B C8 E8 ?? ?? ?? ?? 84 C0 75 ?? " +
        "8B D3 49 8B C8 E8";
    internal const string BarStatePattern =
        "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 41 56 41 57 48 83 EC 20 8B B1 98 00 00 00 48 8B F9 3B F2";
    internal const string BarRequestPattern =
        "48 89 5C 24 08 57 48 83 EC 20 48 8B FA 48 8B D9 8B 91 98 00 00 00 83 FA 0A 0F 8F";
    /// <summary>A screen's breadcrumb (rcx its object, edx the level, r8d the UI text): the Tavern's state 4 names
    /// level 2 "Errands" (<see cref="ErrandsCrumb"/>), which the Dispatch view names Dispatch Missions.</summary>
    internal const string BreadcrumbPattern =
        "48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 20 48 8D 99 18 02 00 00 41 8B F0 48 8B CB 8B FA E8";
    internal const int ErrandsCrumb = 0x732, CrumbLevel = 2;
    internal const string WorkHistoryEventPattern =
        "48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 30 49 8B F0 48 8B DA 48 8B F9 E8 ?? ?? ?? ?? 8B 0E 83 E9 1B";
    internal const string ListCountPattern =
        "48 89 5C 24 08 57 48 83 EC 20 48 8B D9 8B FA 48 8B 49 18 48 85 C9 0F 84 ?? ?? ?? ?? 83 4B 60 FF";
    internal const string ListSelectPattern =
        "48 89 5C 24 08 44 88 44 24 18 88 54 24 10 55 56 57 41 54 41 55 41 56 41 57 48 8B EC 48 83 EC 70";
    internal const string ListDetailPattern =
        "48 89 5C 24 18 48 89 6C 24 20 56 57 41 56 48 83 EC 30 48 83 B9 98 01 00 00 00 48 8B F9";
    internal const string AbandonPattern =
        "48 89 5C 24 08 48 89 74 24 10 57 48 81 EC 90 01 00 00 48 8B 05 ?? ?? ?? ?? 48 33 C4";
    internal const string ProfitMainUpdatePattern =
        "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 56 48 83 EC 20 48 8B 01 49 8B F0 44 8B F2";
    internal const string ProfitMainStatePattern =
        "48 89 5C 24 08 48 89 74 24 10 48 89 7C 24 18 41 56 48 83 EC 30 41 8B F0 48 8B D9 83 EA 01";
    internal const string ProfitMainShowPattern =
        "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 56 48 83 EC 40 48 8D 69 60 48 8B F9";
    /// <summary>The Errands list's description panel ("Contents", the list's +0x58) shown or hidden (0x19F100: rcx the
    /// list, dl show, r8b force). A focused row shows it with its text (0x1A0D64); only the list's first entry hides
    /// it, so a page with no rows kept the last row's description (seen in the PC game, 2026-12-09).</summary>
    internal const string ProfitContentsPattern =
        "48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 30 41 8A F0 40 8A FA 48 8B D9 3A 91 DC 03 00 00 75 05 45 84 C0 74 28 48 8B 51 58";
    internal const string ProfitHeaderPattern =
        "B8 4E 07 00 00 39 82 F8 00 00 00 74 0D 89 82 F8 00 00 00 C6 82 3C 01 00 00 01 C3";
    internal const string SetTextPattern =
        "48 89 5C 24 08 57 48 83 EC 20 48 8B D9 49 8B F8 8B CA E8 ?? ?? ?? ?? 48 8B D0 4C 8B C7 48 8B CB";
    /// <summary>The roster picker's answer to a press (0x1A2E90: rcx the picker, the Tavern screen's +0x80; rdx the
    /// press its unit view read, which it turns into the Tavern's next state). The press is 0 for Back, 1 for Select
    /// Unit (the confirm button) and 2 for Confirm Units, which only Start (Space) gave. Select Unit on a unit already
    /// picked did nothing (0x1A2C80 buzzes); filling every place went on by itself (to the confirmation, state 7), and
    /// any fewer needed Start. <see cref="OnPickerPress"/> makes Select on a picked unit Confirm Units, so the confirm
    /// button sends a group of any size; the remaster's own confirmation (its units, then "Dispatch" or "Cancel")
    /// still follows. The button bar says so (tools/build_mod.py, PICKER_GUIDE).</summary>
    internal const string PickerPressPattern =
        "48 89 5C 24 10 48 89 6C 24 18 48 89 74 24 20 57 48 83 EC 30 48 8B F1 48 8D A9 3C 0B 00 00 8B 0A 48 8B FA 85 C9 0F 84";
    /// <summary>The picker's picked units (their unit view indices, 4 bytes each) and how many; the unit view
    /// ([[UI root] + 0x10] + 0x58) has the cursor's unit at +0xB4, as the picker's button bar (0x19E1C8) reads it.</summary>
    internal const int PickedAt = 0xB30, PickedCountAt = 0xB40, MostPicked = 3, UnitViewAt = 0x58, CursorUnitAt = 0xB4,
                       SelectPress = 1, ConfirmUnitsPress = 2;
    /// <summary>A finished errand's results (0x2D29C0, ecx the record's index), worked out before its report shows
    /// them: the errand's numeric row into the results (rcx of its first call, 0xD49430: its 23 halfwords), then
    /// <see cref="ResultOutcome"/> 0 a success, 1 a part success, 2 a failure; each unit's JP and gil
    /// (<see cref="ResultJp"/>, <see cref="ResultGil"/>, ints in the record's unit order); something found
    /// (<see cref="ResultFound"/> 1 a treasure, flag 0x321 + <see cref="ResultFoundId"/>; 2 a wonder, 0x350 + id;
    /// 3 an item sold for <see cref="ResultFoundGil"/>). The report's last screen (0x36FF30) makes the gil
    /// (<see cref="ResultTotalGil"/>) the units' gil and the find's, and its payout (<see cref="ReportAt"/>) adds it,
    /// each unit's JP to its job's and its total, and the find's flag. ReMixed's groups are given ReMixed's results here
    /// (<see cref="DispatchRules"/>), so the report shows and pays them.</summary>
    internal const string ResultsPattern =
        "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 54 41 56 41 57 48 83 EC 20 48 63 D9 " +
        "4C 8D 35 ?? ?? ?? ?? 48 8D 0D ?? ?? ?? ?? 48 8D 3C DB 42 0F B6 94 37";
    internal const int ResultTotalGil = 0x30, ResultUnit = 0x40, ResultIndex = 0x4C, ResultOutcome = 0x50,
                       ResultFound = 0x54, ResultFoundId = 0x58, ResultFoundGil = 0x5C, ResultSkipped = 0x60,
                       ResultJp = 0x74, ResultBase = 0x80, ResultGil = 0x8C;
    /// <summary>The Tavern's state for the catalog's requests (0x2ED540): request 0xD reports the focused finished
    /// errand, found by its row (the catalog record's +0x138) among the records' +1. ReMixed's groups keep their
    /// entry's key there, not the carrier row, so <see cref="OnReportRequest"/> lends them their rows meanwhile.</summary>
    internal const string ReportRequestPattern =
        "48 89 5C 24 10 48 89 74 24 18 57 48 83 EC 40 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 44 24 30 8B 15 ?? ?? ?? ?? " +
        "33 DB 48 8B F1 F6 C2 04";
    /// <summary>The finished errands' dates, 9 bits an errand from 0x11A70D0 (the payout writes the row's), which ends
    /// where the count downs (<see cref="States"/>) begin.</summary>
    internal const int DateBits = 9, DatesBefore = 0x70, ReportFinishedRequest = 0xD;
    /// <summary>Whether a roster unit can go on an errand (0x2EE37C, ecx the slot; its record, or 0): the remaster's
    /// errand picker lists only a generic human who isn't away. ReMixed's tavern (0xC7, its free-unit list) lists any
    /// unit but Ramza (slot 0) that isn't away or kept (+4 &amp; 4), monsters and special characters among them; the
    /// PS1's slots 1-19 are its whole party but Ramza, so here it's every party slot before the guests'
    /// (<see cref="OldGuests.FirstGuestSlot"/>).</summary>
    internal const string CandidatePattern =
        "83 F9 36 72 04 33 C0 EB 14 48 63 C1 48 8D 0D ?? ?? ?? ?? 48 69 C0 58 02 00 00 48 03 C1 " +
        "80 B8 1E 01 00 00 00 75 21";

    internal const int ProfitTable = 0xB6, ListBegin = 0x60, ListEnd = 0x68;
    internal static nint DayChangeAt { get; private set; }
    internal static nint ErrandListAt { get; private set; }
    internal static nint NewInMenuAt { get; private set; }
    internal static nint ReportAt { get; private set; }
    internal static nint ProfitRowsAt { get; private set; }
    internal static nint NumericProfitAt { get; private set; }
    internal static nint PrepareAt { get; private set; }
    internal static nint SendAt { get; private set; }
    internal static nint TableRowAt { get; private set; }
    internal static nint BarStateAt { get; private set; }
    internal static nint BarRequestAt { get; private set; }
    internal static nint BreadcrumbAt { get; private set; }
    internal static nint TavernUnlockAt { get; private set; }
    internal static nint ProfitTableSlot { get; private set; }
    internal static nint ProfitTableLoaderAt { get; private set; }
    internal static nint WorkHistoryEventAt { get; private set; }
    internal static nint ListCountAt { get; private set; }
    internal static nint ListSelectAt { get; private set; }
    internal static nint ListDetailAt { get; private set; }
    internal static nint AbandonAt { get; private set; }
    internal static nint ProfitMainUpdateAt { get; private set; }
    internal static nint ProfitMainStateAt { get; private set; }
    internal static nint ProfitMainShowAt { get; private set; }
    internal static nint ProfitHeaderAt { get; private set; }
    internal static nint SetTextAt { get; private set; }
    internal static nint PickerPressAt { get; private set; }
    internal static nint ResultsAt { get; private set; }
    internal static nint ReportRequestAt { get; private set; }
    internal static nint CandidateAt { get; private set; }
    internal static byte* Results { get; private set; }
    internal static byte* Count { get; private set; }
    internal static byte* RecordsAt { get; private set; }
    internal static byte* States { get; private set; }
    internal static ushort* SelectedRow { get; private set; }
    internal static bool DispatchView => _dispatchView;

    private sealed record DispatchEntry(int Key, string Kind, string Name, string Category, int Set,
                                        int UnlockStory, int Days, int MaxUnits, int Effect, string Nav = "");

    private enum DispatchPage { Main, PropositionKinds, Propositions, Jobs, Training, Contests, Recall }

    private static delegate* unmanaged<void> _dayChange;
    private static delegate* unmanaged<nint, void> _errandList;
    private static delegate* unmanaged<nint, int, byte> _newInMenu;
    private static delegate* unmanaged<nint, void> _report;
    private static delegate* unmanaged<ushort*, int, void> _numericProfit;
    private static delegate* unmanaged<void> _prepare;
    private static delegate* unmanaged<void> _send;
    private static delegate* unmanaged<int, int, nint> _tableRow;
    private static delegate* unmanaged<nint, int, void> _barState;
    private static delegate* unmanaged<nint, int*, nint> _barRequest;
    private static delegate* unmanaged<nint, int, int, nint> _breadcrumb;
    private static delegate* unmanaged<nint, int, nint> _profitTableLoader;
    private static delegate* unmanaged<nint, nint, int*, void> _workHistoryEvent;
    private static delegate* unmanaged<nint, int, void> _listCount;
    private static delegate* unmanaged<nint, int, byte, void> _listSelect;
    private static delegate* unmanaged<nint, int, void> _listDetail;
    private static delegate* unmanaged<void> _abandon;
    private static delegate* unmanaged<nint, int, int*, void> _profitMainUpdate;
    private static delegate* unmanaged<nint, int, int, void> _profitMainState;
    private static delegate* unmanaged<nint, int, void> _profitMainShow;
    private static delegate* unmanaged<nint, byte, byte, void> _profitContents;
    private static delegate* unmanaged<nint, nint, void> _profitHeader;
    private static delegate* unmanaged<nint, int, nint, void> _setText;
    private static delegate* unmanaged<nint, int*, void> _pickerPress;
    private static delegate* unmanaged<int, void> _results;
    private static delegate* unmanaged<int*, void> _reportRequest;
    private static delegate* unmanaged<int, byte*> _candidate;
    /// <summary>The records <see cref="OnReportRequest"/> lent their carrier rows, by index (-1 none), with their
    /// entries' keys, while the native request runs.</summary>
    private static readonly int[] LentKeys = Enumerable.Repeat(-1, NativeRecords).ToArray();
    private static bool _inReportRequest;
    private static byte* _inventory;
    /// <summary>A Eureka report's spin of the Treasure Wheel, for <see cref="RemixedScenarios"/> to start on the map.</summary>
    internal static volatile bool WheelPending;
    /// <summary>ReMixed's results for the group being reported, worked out with the report's results and applied with
    /// its payout.</summary>
    private static DispatchRules.Outcome? _pendingOutcome;
    private static delegate* unmanaged<nint, nint> _profitRecordInit;
    private static nint* _profitTable;
    private static nint* _tableManager;
    private static nint* _uiRoot;
    private static byte* _roster;
    private static Log _log = null!;
    private static volatile bool _dispatchView;
    private static int _migrations;
    private static bool _catalogLoaded;
    private static DispatchEntry[] _catalog = [];
    private static readonly Dictionary<int, DispatchEntry> Entries = [];
    private static readonly int[] CarrierKeys = Enumerable.Repeat(-1, NativeRows).ToArray();
    private static readonly Dictionary<int, int> Carriers = [];
    private static readonly Dictionary<int, byte[]> PreparedRecords = [];
    private static int _carrierCount;
    private static bool _buildingPool;
    private static string? _harnessKind;
    private static DispatchPage _page;
    private static string? _category;
    private static nint _listAddon;
    private static nint _listModel;
    private static nint _barScreen;
    /// <summary>The Tavern screen whose Dispatch Missions button was chosen, until Errands' Prepare opens the view.</summary>
    private static nint _menuDispatchScreen;
    private static nint _profitMain;
    /// <summary>The list's heading node(s), which the remaster names once, as the Tavern screen's list is built
    /// (<see cref="OnProfitHeader"/>), and the list they belong to. They are kept while the Tavern screen lasts: a
    /// Dispatch view opened again in one visit had no node to rename and read the native "Errands".</summary>
    private static readonly HashSet<nint> ProfitHeaderNodes = [];
    private static nint _profitHeaderMain;
    private static int _dispatchTitleText;
    private static int _dispatchPromptText;
    private static int _dispatchEmptyText;
    private static int _missionsText;
    private static nint _missionsScreen;
    private static nint _missionsHeadNode;
    private static bool _missionsTextsShown;
    private static int _lastCatalogState = -1;
    private static int _missionsHelpText;
    private static int _missionsQuestionText, _missionsAcceptedText, _visitQuestionText, _visitAcceptedText;
    private static bool _uiTextsLoaded;
    private static bool _nativeNumericTextCaptured;
    private static int _nativeCostText;
    private static int _nativeDayStartText;
    private static int _nativeDayEndText;
    private static bool _needsRefresh;
    private static int _refreshDelay;
    private static DispatchPage _pendingBackPage;
    private static int _pendingBackFrame = -1;

    internal static void Find(GameImage image)
    {
        var loop = image.FindUnique(ErrandLoopPattern);
        Count = (byte*)GameImage.Rip(loop, 2, 6);
        RecordsAt = (byte*)(GameImage.Rip(loop + 0x19, 3, 7) - 2);
        States = (byte*)GameImage.Rip(image.FindUnique(CountDownsPattern) + 6, 3, 7);
    }

    public static void Install(Game game)
    {
        _log = game.Log;
        _roster = game.Units.Roster;
        if (Count == null)
            Find(game.Image);

        var image = game.Image;
        ProfitRowsAt = image.FindUnique(ProfitRowsPattern, ".data");
        DayChangeAt = image.FindUnique(DayChangePattern);
        ErrandListAt = image.FindUnique(ErrandListPattern);
        NewInMenuAt = image.FindUnique(NewInMenuPattern);
        ReportAt = image.FindUnique(ReportPattern);
        NumericProfitAt = image.FindUnique(NumericProfitPattern);
        PrepareAt = image.FindUnique(PreparePattern);
        SendAt = image.FindUnique(SendPattern);
        TableRowAt = image.FindUnique(TableRowPattern);
        BarStateAt = image.FindUnique(BarStatePattern);
        BarRequestAt = image.FindUnique(BarRequestPattern);
        BreadcrumbAt = image.FindUnique(BreadcrumbPattern);
        TavernUnlockAt = image.FindUnique(TavernUnlockPattern) + TavernUnlockCallAt;
        ProfitTableSlot = GameImage.Rip(ErrandListAt + 0x14, 3, 7);
        ProfitTableLoaderAt = GameImage.Rip(ErrandListAt + 0x3C, 1, 5);
        _profitTable = (nint*)ProfitTableSlot;
        _tableManager = (nint*)GameImage.Rip(ErrandListAt + 0x2B, 3, 7);
        _profitTableLoader = (delegate* unmanaged<nint, int, nint>)ProfitTableLoaderAt;
        _uiRoot = (nint*)GameImage.Rip(BarStateAt + 0x29, 3, 7);
        WorkHistoryEventAt = image.FindUnique(WorkHistoryEventPattern);
        ListCountAt = image.FindUnique(ListCountPattern);
        ListSelectAt = image.FindUnique(ListSelectPattern);
        ListDetailAt = image.FindUnique(ListDetailPattern);
        AbandonAt = image.FindUnique(AbandonPattern);
        ProfitMainUpdateAt = image.FindUnique(ProfitMainUpdatePattern);
        ProfitMainStateAt = image.FindUnique(ProfitMainStatePattern);
        ProfitMainShowAt = image.FindUnique(ProfitMainShowPattern);
        ProfitHeaderAt = image.FindUnique(ProfitHeaderPattern);
        SetTextAt = image.FindUnique(SetTextPattern);
        PickerPressAt = image.FindUnique(PickerPressPattern);
        ResultsAt = image.FindUnique(ResultsPattern);
        Results = (byte*)GameImage.Rip(ResultsAt + 0x27, 3, 7);
        ReportRequestAt = image.FindUnique(ReportRequestPattern);
        CandidateAt = image.FindUnique(CandidatePattern);
        DispatchRules.Install(game, ReportAt);
        _inventory = (byte*)IvaliceCore.Inventory.FindCount(image).Inventory;
        FindPickedSlots(image);
        if (*(byte*)(SendAt + 0x37) != 0x0F || *(byte*)(SendAt + 0x38) != 0xB7)
            throw new InvalidDataException("the native errand sender's selected row moved");
        SelectedRow = (ushort*)GameImage.Rip(SendAt + 0x37, 3, 7);

        _dayChange = (delegate* unmanaged<void>)game.Hooks.Hook(
            DayChangeAt, (nint)(delegate* unmanaged<void>)&OnDayChange, "the native dispatch day change");
        _errandList = (delegate* unmanaged<nint, void>)game.Hooks.Hook(
            ErrandListAt, (nint)(delegate* unmanaged<nint, void>)&OnErrandList, "the native errand list");
        _newInMenu = (delegate* unmanaged<nint, int, byte>)game.Hooks.Hook(
            NewInMenuAt, (nint)(delegate* unmanaged<nint, int, byte>)&OnNewInMenu,
            "the Tavern's new-content check");
        _report = (delegate* unmanaged<nint, void>)game.Hooks.Hook(
            ReportAt, (nint)(delegate* unmanaged<nint, void>)&OnReport, "the native dispatch report");
        _numericProfit = (delegate* unmanaged<ushort*, int, void>)game.Hooks.Hook(
            NumericProfitAt, (nint)(delegate* unmanaged<ushort*, int, void>)&OnNumericProfit,
            "the native errand's numeric row");
        _prepare = (delegate* unmanaged<void>)game.Hooks.Hook(
            PrepareAt, (nint)(delegate* unmanaged<void>)&OnPrepare, "the native errand screen preparation");
        _send = (delegate* unmanaged<void>)game.Hooks.Hook(
            SendAt, (nint)(delegate* unmanaged<void>)&OnSend, "the native errand sender");
        // The Tavern list's builder (0x36EB9E) keeps xmm1 and xmm2 across two calls to the lookup, then writes them
        // into the list's entry.
        _tableRow = (delegate* unmanaged<int, int, nint>)game.Hooks.Hook(TableRowAt,
            ScratchStub.Keeping((nint)(delegate* unmanaged<int, int, nint>)&OnTableRow, TableRowAt),
            "the localized table row lookup");
        _barState = (delegate* unmanaged<nint, int, void>)game.Hooks.Hook(
            BarStateAt, (nint)(delegate* unmanaged<nint, int, void>)&OnBarState, "the Tavern screen state");
        _barRequest = (delegate* unmanaged<nint, int*, nint>)game.Hooks.Hook(
            BarRequestAt, (nint)(delegate* unmanaged<nint, int*, nint>)&OnBarRequest, "the Tavern screen's request");
        PatchTavernUnlock();
        _breadcrumb = (delegate* unmanaged<nint, int, int, nint>)game.Hooks.Hook(
            BreadcrumbAt, (nint)(delegate* unmanaged<nint, int, int, nint>)&OnBreadcrumb, "a screen's breadcrumb");
        _workHistoryEvent = (delegate* unmanaged<nint, nint, int*, void>)game.Hooks.Hook(
            WorkHistoryEventAt, (nint)(delegate* unmanaged<nint, nint, int*, void>)&OnWorkHistoryEvent,
            "the native Errands list's selection event");
        _listCount = (delegate* unmanaged<nint, int, void>)ListCountAt;
        _listSelect = (delegate* unmanaged<nint, int, byte, void>)ListSelectAt;
        _listDetail = (delegate* unmanaged<nint, int, void>)game.Hooks.Hook(
            ListDetailAt, (nint)(delegate* unmanaged<nint, int, void>)&OnListDetail,
            "the native Errands list's focused detail");
        _abandon = (delegate* unmanaged<void>)game.Hooks.Hook(
            AbandonAt, (nint)(delegate* unmanaged<void>)&OnAbandon, "the native dispatch recall");
        _profitMainUpdate = (delegate* unmanaged<nint, int, int*, void>)game.Hooks.Hook(
            ProfitMainUpdateAt, (nint)(delegate* unmanaged<nint, int, int*, void>)&OnProfitMainUpdate,
            "the Tavern Errands catalog's controls");
        _profitMainState = (delegate* unmanaged<nint, int, int, void>)ProfitMainStateAt;
        _profitMainShow = (delegate* unmanaged<nint, int, void>)ProfitMainShowAt;
        _profitContents = (delegate* unmanaged<nint, byte, byte, void>)image.FindUnique(ProfitContentsPattern);
        _profitRecordInit = (delegate* unmanaged<nint, nint>)(BarStateAt - 0x78);
        _profitHeader = (delegate* unmanaged<nint, nint, void>)game.Hooks.Hook(
            ProfitHeaderAt, (nint)(delegate* unmanaged<nint, nint, void>)&OnProfitHeader,
            "the Tavern Errands catalog's heading");
        _setText = (delegate* unmanaged<nint, int, nint, void>)SetTextAt;
        _pickerPress = (delegate* unmanaged<nint, int*, void>)game.Hooks.Hook(
            PickerPressAt, (nint)(delegate* unmanaged<nint, int*, void>)&OnPickerPress,
            "the roster picker's presses (confirm on a picked unit)");
        _results = (delegate* unmanaged<int, void>)game.Hooks.Hook(
            ResultsAt, (nint)(delegate* unmanaged<int, void>)&OnResults, "a finished errand's results");
        _reportRequest = (delegate* unmanaged<int*, void>)game.Hooks.Hook(
            ReportRequestAt, (nint)(delegate* unmanaged<int*, void>)&OnReportRequest, "the Tavern catalog's requests");
        // Both callers keep their loop in r8 and r9 across it (0x1A32DE counts, 0x2EDE98 looks for any).
        _candidate = (delegate* unmanaged<int, byte*>)game.Hooks.Hook(CandidateAt,
            ScratchStub.Keeping((nint)(delegate* unmanaged<int, byte*>)&OnCandidate, CandidateAt),
            "the errand picker's units");

        _log.Info("dispatch missions: in the Tavern's menu in place of Errands, with Propositions, Jobs, Special " +
                  "Training, Contests and recall/reports in the native view");
    }

    internal static bool OpenDispatch(nint barScreen)
    {
        if (barScreen == 0 || _prepare == null)
            return false;
        try
        {
            LoadCatalog();
            MigrateLegacyRecords();
            CountJobCrewsHome();
            _dispatchView = true;
            _barScreen = barScreen;
            _page = HarnessPage();
            _category = null;
            _listAddon = 0;
            _profitMain = FindProfitMain(barScreen);
            if (_profitMain == 0)
                throw new InvalidDataException("the Tavern's Errands catalog is unavailable");
            _nativeNumericTextCaptured = false;
            _needsRefresh = false;
            _refreshDelay = 0;
            _pendingBackFrame = -1;
            // Prepare is a whole-screen routine which also pushes the Tavern's world-UI state. Run it once with a
            // full carrier pool, then rewrite that native record pool for category changes instead of calling it again.
            // The rows copy the layout's texts as Prepare makes them, so the category page's blanks go in first.
            FindColumnHeads();
            ApplyColumnHeads(IsNavigationPage());
            _buildingPool = true;
            BuildCarrierPool();
            ClearProfitMain();
            ((delegate* unmanaged<void>)PrepareAt)();
            _buildingPool = false;
            if (ColumnHeads.Count == 0)
                FindColumnHeads();
            CachePreparedRecords();
            BuildCarrierMap();
            RewriteProfitRecords();
            RefreshProfitMain();
            _profitMainState(_profitMain, 4, 6);
            HideEmptyContents();
            ApplyProfitHeading(true);
            ApplyProfitPrompt(true);
            _log.Info($"dispatch missions: opened the native view with {_carrierCount} available row(s)");
            return true;
        }
        catch (Exception e)
        {
            _buildingPool = false;
            RestoreProfitNumericText();
            ApplyColumnHeads(false);
            SetEmptyListText(false);
            _dispatchView = false;
            _log.Error($"dispatch missions: the native view couldn't open ({e.Message})");
            return false;
        }
    }

    /// <summary>Restrict the next private-harness opening to one catalog kind. The ordinary player path never sets
    /// this; it lets tools/harness.py capture each part of the native view without scrolling through unrelated rows.</summary>
    internal static string SetHarnessKind(string kind)
    {
        _harnessKind = kind.ToLowerInvariant() switch
        {
            "all" => null,
            "proposition" or "propositions" => "Proposition",
            "job" or "jobs" => "Job",
            "training" => "Training",
            "contest" or "contests" => "Contest",
            _ => throw new ArgumentException($"unknown Dispatch kind '{kind}'"),
        };
        return _harnessKind ?? "all";
    }

    /// <summary>For the harness: every one of ReMixed's groups out home now (its days up, done), as a won battle brings
    /// them (ReMixed's flag 0xD4, which 0xC7 reads as the tavern opens).</summary>
    internal static string HarnessHome()
    {
        var count = Math.Min(*Count, (byte)NativeRecords);
        var home = 0;
        for (var i = 0; i < count; i++)
        {
            var record = RecordsAt + i * RecordBytes;
            if (!IsDispatchRecord(record) || (record[0] & 4) != 0)
                continue;
            record[2] = record[3];
            record[0] |= 4;
            home++;
        }
        return $"{home} group(s) home";
    }

    /// <summary>The groups out, for the harness: each record's state, entry, days and units.</summary>
    private static string HarnessGroups()
    {
        var count = Math.Min(*Count, (byte)NativeRecords);
        var lines = new List<string>();
        for (var i = 0; i < count; i++)
        {
            var record = RecordsAt + i * RecordBytes;
            var name = IsDispatchRecord(record) && Entries.TryGetValue(record[1], out var entry)
                ? $"{entry.Kind} '{entry.Name}'" : $"the remaster's errand {record[1]}";
            lines.Add($"group {i}: {name}, state 0x{record[0]:X2}, day {record[2]} of {record[3]}, " +
                      $"{record[5]} unit(s): {string.Join(",", Enumerable.Range(0, Math.Min(record[5], (byte)MostPicked)).Select(k => record[6 + k]))}");
        }
        return lines.Count == 0 ? "no groups out" : string.Join("\n", lines);
    }

    internal static string HarnessSummary()
    {
        var entries = CarrierKeys.Take(_carrierCount).Select(key => Entries.GetValueOrDefault(key)).OfType<DispatchEntry>().ToArray();
        var profitRows = _profitMain == 0 ? -1 :
            (int)((*(nint*)(_profitMain + 0x3F0) - *(nint*)(_profitMain + 0x3E8)) / 0x158);
        var profitFocus = _profitMain == 0 ? -1 : *(int*)(_profitMain + 0xC0);
        var profitState = _profitMain == 0 ? -1 : *(int*)(_profitMain + 0x40);
        var profitGate = _profitMain == 0 ? -1 : *(byte*)(_profitMain + 0xDC);
        var profitPending = _profitMain == 0 ? -2 : *(int*)(_profitMain + 0xC8);
        return $"{_page} ({_category ?? "-"}), {entries.Length} row(s): " + string.Join(", ", entries.GroupBy(e => e.Kind)
            .Select(group => $"{group.Count()} {group.Key}")) + "\n" + string.Join("\n", entries.Select((e, k) =>
                $"{k + 1}: {e.Kind} | {e.Category} | {e.Name} | key {e.Key}")) +
                $"\nprofit-main: rows {profitRows}, focus {profitFocus}, state {profitState}, gate {profitGate}, " +
                $"pending {profitPending}, at 0x{_profitMain:X}, heading nodes " +
                string.Join(" ", ProfitHeaderNodes.Select(node => $"0x{node:X}")) + "\n" + HarnessGroups();
    }

    /// <summary>The native list add-on is created just after Prepare returns on some Tavern paths. Retry on the next
    /// world UI frame so stale ordinary Errand widgets cannot remain below the Dispatch page.</summary>
    internal static void Tick()
    {
        ShowMissionsTexts();
        if (!_dispatchView)
            return;
        try
        {
            var frame = RemixedScenarios.WorldFrames;
            // The list's state, now and the frame before: B inside the roster picker (state 6) removes a unit or
            // closes the picker, and the list it closes to must not take that press as its own Back (seen on the
            // Deck, 2026-11-18: Special Training's picker stayed drawn over the main page).
            var listState = _profitMain == 0 ? -1 : *(int*)(_profitMain + 0x40);
            var onList = listState == CatalogListState && _lastCatalogState == CatalogListState;
            _lastCatalogState = listState;
            if (_harnessKind == null && _page != DispatchPage.Main && !_needsRefresh && onList &&
                (RemixedScenarios.NewlyHeldButtons & 0x20) != 0)
            {
                // Give ProfitMain its normal update later in this frame. A zero-row native page does not always
                // publish its Back transition; if it still has not done so next frame, unwind our page directly.
                _pendingBackPage = _page;
                _pendingBackFrame = frame;
            }
            if (_pendingBackFrame >= 0 && frame > _pendingBackFrame)
            {
                var page = _pendingBackPage;
                _pendingBackFrame = -1;
                if (!_needsRefresh && _page == page && listState == CatalogListState)
                {
                    NavigateBack();
                    _needsRefresh = true;
                    _refreshDelay = 1;
                    _log.Info($"dispatch missions: controller Back fallback returned from {page}");
                }
            }
            if (!_needsRefresh)
                return;
            if (_refreshDelay-- > 0)
                return;
            if (_profitMain != 0)
                RebuildProfitMain();
            else
            {
                var addon = CurrentListAddon();
                if (addon != 0)
                    RefreshList(addon);
            }
        }
        catch (Exception e)
        {
            _needsRefresh = false;
            _log.Error($"dispatch missions: the native list couldn't finish opening ({e.Message})");
        }
    }

    [UnmanagedCallersOnly]
    private static byte OnNewInMenu(nint screen, int kind)
    {
        // Kind 6 marked Errands' button for new errands. Dispatch Missions has its place and the remaster's errands
        // can't be reached, so the mark would only ever point at them.
        return kind == 6 ? (byte)0 : _newInMenu(screen, kind);
    }

    /// <summary>The Tavern menu's unlock call (<see cref="TavernUnlockPattern"/>) goes to a stub that jumps to
    /// <see cref="OnTavernUnlock"/>; it only reads the table, so nothing is lost by not asking it.</summary>
    private static void PatchTavernUnlock()
    {
        if (*(byte*)TavernUnlockAt != 0xE8)
            throw new InvalidDataException("the Tavern menu's unlock call moved");
        var stub = GameImage.AllocateCodeNear(TavernUnlockAt, 16);
        var code = new byte[12];
        code[0] = 0x48;
        code[1] = 0xB8; // mov rax, OnTavernUnlock
        BitConverter.GetBytes((long)(nint)(delegate* unmanaged<nint, int, byte>)&OnTavernUnlock).CopyTo(code, 2);
        code[10] = 0xFF;
        code[11] = 0xE0; // jmp rax
        code.CopyTo(new Span<byte>(stub, code.Length));
        var call = new byte[5];
        call[0] = 0xE8;
        BitConverter.GetBytes((int)((nint)stub - (TavernUnlockAt + 5))).CopyTo(call, 1);
        GameImage.WriteCode(TavernUnlockAt, call);
    }

    /// <summary>Whether the Tavern menu's second button, Dispatch Missions, is open: when ReMixed posts it.</summary>
    [UnmanagedCallersOnly]
    private static byte OnTavernUnlock(nint table, int row)
    {
        try
        {
            return RemixedScenarios.DispatchUnlocked ? (byte)1 : (byte)0;
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: the Tavern menu's unlock couldn't be read ({e.Message})");
            return 0;
        }
    }

    /// <summary>The Tavern menu's Dispatch Missions button, in Errands' place: the world map's Tavern state runs
    /// Errands' own case for it (closing the Tavernmaster's line, preparing the screen, clearing its world flag 4), and
    /// the Prepare it calls opens the Dispatch view (<see cref="OnPrepare"/>). Locked, the button does nothing: the
    /// remaster's note for it speaks of Errands.</summary>
    [UnmanagedCallersOnly]
    private static nint OnBarRequest(nint screen, int* request)
    {
        var result = _barRequest(screen, request);
        try
        {
            if (!_dispatchView && request != null && *(int*)(screen + 0x98) == MenuState && *request == RumorsRequest)
            {
                // Rumors and Missions both open the rumor list; RemixedScenarios.RumorShown lists one or the other.
                var missions = MenuCursor(screen) == MissionsButton;
                if (missions && !RemixedScenarios.AnyMissionPosted)
                {
                    *request = NoRequest;
                    _log.Info("remixed scenarios: Missions chosen before any mission is posted; nothing opens");
                }
                else
                {
                    LoadUiTexts();
                    _missionsScreen = missions ? screen : 0;
                    RemixedScenarios.RumorFilter = missions ? RemixedScenarios.MissionsOnly : RemixedScenarios.RumorsOnly;
                    _log.Info($"remixed scenarios: the Tavern's {(missions ? "Missions" : "Rumors")} chosen");
                }
            }
            if (_inReportRequest && _dispatchView && request != null && *request == ReportFinishedRequest)
                LendCarrierRows();
            if (!_dispatchView && request != null && *(int*)(screen + 0x98) == MenuState
                && *request is ErrandsRequest or LockedErrandsRequest)
            {
                if (*request == ErrandsRequest && RemixedScenarios.DispatchUnlocked)
                {
                    _menuDispatchScreen = screen;
                    _log.Info("dispatch missions: chosen in the Tavern's menu");
                }
                else
                {
                    *request = NoRequest;
                    _log.Info("dispatch missions: chosen in the Tavern's menu before ReMixed unlocks it; nothing opens");
                }
            }
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: the Tavern menu's button couldn't be read ({e.Message})");
        }
        return result;
    }

    /// <summary>The Missions list's heading and prompt, once the rumor list is up for the Tavern's Missions button.</summary>
    private static void ShowMissionsTexts()
    {
        if (_missionsTextsShown || _missionsScreen == 0 || _missionsText == 0 || _setText == null)
            return;
        try
        {
            if (*(int*)(_missionsScreen + 0x98) != RemixedScenarios.RumorListBarState)
                return;
            var rumors = *(nint*)(_missionsScreen + RumorsAt);
            if (rumors == 0)
                return;
            _missionsTextsShown = true;
            _missionsHeadNode = FindLayoutText(*(nint*)(rumors + RumorsLayoutAt), RumorsHeadText);
            SetNodeText(_missionsHeadNode, _missionsText);
            SetPrompt(rumors, _missionsHelpText);
        }
        catch (Exception e)
        {
            _log.Error($"remixed scenarios: the Missions list's texts couldn't change ({e.Message})");
        }
    }

    private static void HideMissionsTexts()
    {
        try
        {
            if (_missionsTextsShown && _missionsScreen != 0)
            {
                SetNodeText(_missionsHeadNode, RumorsHeadText);
                var rumors = *(nint*)(_missionsScreen + RumorsAt);
                if (rumors != 0)
                    SetPrompt(rumors, RumorsHelpText);
            }
        }
        catch (Exception e)
        {
            _log.Error($"remixed scenarios: the Rumors list's texts couldn't come back ({e.Message})");
        }
        _missionsTextsShown = false;
        _missionsScreen = 0;
        _missionsHeadNode = 0;
    }

    /// <summary>The layout text node (vtable-checked, <see cref="LayoutNodeBytes"/> apart from <paramref name="first"/>)
    /// that shows <paramref name="text"/>, or 0.</summary>
    private static nint FindLayoutText(nint first, int text)
    {
        if (first == 0 || !Harness.Readable(first, LayoutNodeBytes))
            return 0;
        var vtable = *(nint*)first;
        for (var k = 0; k < LayoutNodesScanned; k++)
        {
            var node = first + k * LayoutNodeBytes;
            if (!Harness.Readable(node, LayoutNodeBytes) || *(nint*)node != vtable)
                return 0;
            if (*(int*)(node + NodeTextAt) == text)
                return node;
        }
        return 0;
    }

    private static void SetNodeText(nint node, int text)
    {
        if (node == 0 || text <= 0 || *(int*)(node + NodeTextAt) == text)
            return;
        *(int*)(node + NodeTextAt) = text;
        *(byte*)(node + NodeDirtyAt) = 1;
    }

    private static void SetPrompt(nint screen, int text)
    {
        var node = *(nint*)(screen + PromptNodeAt);
        if (node == 0 || text <= 0)
            return;
        *(int*)(screen + PromptTextAt) = text;
        _setText(node, text, screen + PromptFormatAt);
    }

    /// <summary>The Tavern menu's cursor (its button), or -1 while it has no menu.</summary>
    internal static int MenuCursor(nint screen)
    {
        if (screen == 0 || *(int*)(screen + 0x98) != MenuState)
            return -1;
        var menu = *(nint*)(screen + MenuAt);
        return menu == 0 ? -1 : *(int*)(menu + MenuCursorAt);
    }

    [UnmanagedCallersOnly]
    private static nint OnBreadcrumb(nint crumbs, int level, int text)
    {
        if (_dispatchView && level == CrumbLevel && text == ErrandsCrumb && _dispatchTitleText > 0)
            text = _dispatchTitleText;
        else if (RemixedScenarios.RumorFilter == RemixedScenarios.MissionsOnly && level == CrumbLevel
                 && text == RumorsCrumb && _missionsText > 0)
            text = _missionsText;
        return _breadcrumb(crumbs, level, text);
    }

    /// <summary>The Rumors list as the Tavern's farewell (state 0) leaves it: its own heading and prompt back and every
    /// rumor listed. For a Tavern left without its farewell (a mission accepted: RemixedScenarios.LeaveTavern), whose
    /// next visit reaches its menu without a state change seen here: the Missions heading stayed "Rumors" on it.</summary>
    internal static void ListLeft()
    {
        if (RemixedScenarios.RumorFilter == RemixedScenarios.AllRumors)
            return;
        HideMissionsTexts();
        RemixedScenarios.RumorFilter = RemixedScenarios.AllRumors;
    }

    [UnmanagedCallersOnly]
    private static void OnBarState(nint screen, int state)
    {
        try
        {
            if (state is 0 or MenuState)
                ListLeft();
            // The view closes as the Tavern leaves its errand screens: its farewell (0), menu (1), Rumors (2, 3) or the
            // locked Errands' note (5). A report runs through states past 12 (13: its story and results), where the
            // view closing let the report read the borrowed row as a native errand and the list come back without
            // ReMixed's groups.
            if (_dispatchView && state is 0 or 1 or 2 or 3 or 5)
            {
                ApplyProfitHeading(false);
                ApplyProfitPrompt(false);
                RestoreProfitNumericText();
                ApplyColumnHeads(false);
                ColumnHeads.Clear();
                SetEmptyListText(false);
                _dispatchView = false;
                _harnessKind = null;
                _listAddon = 0;
                _listModel = 0;
                _barScreen = 0;
                _profitMain = 0;
                _nativeNumericTextCaptured = false;
                _needsRefresh = false;
                _refreshDelay = 0;
                _pendingBackFrame = -1;
            }
            // The farewell ends the visit and the screen with its heading; its menu, Rumors or another Dispatch
            // view keep them.
            if (state == 0)
                ForgetProfitHeading();
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: the Tavern state couldn't be observed ({e.Message})");
        }
        _barState(screen, state);
    }

    [UnmanagedCallersOnly]
    private static void OnProfitHeader(nint main, nint node)
    {
        _profitHeader(main, node);
        if (node == 0)
            return;
        try
        {
            if (main != _profitHeaderMain)
            {
                ForgetProfitHeading();
                _profitHeaderMain = main;
            }
            ProfitHeaderNodes.Add(node);
            if (_dispatchView && _dispatchTitleText > 0)
            {
                *(int*)(node + 0xF8) = _dispatchTitleText;
                *(byte*)(node + 0x13C) = 1;
            }
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: the catalog heading couldn't change ({e.Message})");
        }
    }

    [UnmanagedCallersOnly]
    private static void OnProfitMainUpdate(nint main, int state, int* nextState)
    {
        _profitMainUpdate(main, state, nextState);
        if (!_dispatchView || nextState == null || main != _profitMain || state != 4)
            return;
        try
        {
            var requested = *nextState;
            if (requested >= 0 && requested != 4)
                _log.Info($"dispatch missions: catalog requested Tavern state {requested}, row " +
                          $"{*(int*)(main + 0xC0)} on {_page}");
            if (requested == 6)
            {
                var entry = EntryForCarrier(*(int*)(main + 0xC0));
                if (entry?.Kind == "Menu" && Navigate(entry))
                {
                    _pendingBackFrame = -1;
                    _needsRefresh = true;
                    _refreshDelay = 1;
                    *nextState = -1;
                    return;
                }
            }
            if (requested == 1 && _page != DispatchPage.Main && _harnessKind == null)
            {
                _pendingBackFrame = -1;
                NavigateBack();
                _needsRefresh = true;
                _refreshDelay = 1;
                *nextState = -1;
            }
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: the Tavern catalog couldn't navigate ({e.Message})");
        }
    }

    [UnmanagedCallersOnly]
    private static void OnWorkHistoryEvent(nint addon, nint node, int* message)
    {
        try
        {
            if (_dispatchView)
                _listAddon = addon;
            // 0x1C is the native list's Confirm event. The addon's +0x34 is the focused Profit row, maintained by
            // its ordinary focus handler. Navigation rows are consumed here; dispatchable leaves continue unchanged.
            var carrier = *(int*)(addon + 0x34);
            var entry = EntryForCarrier(carrier);
            if (_dispatchView && message != null && *message == 0x1C && entry?.Kind == "Menu")
            {
                if (Navigate(entry))
                    RefreshList(addon);
                return;
            }
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: a native menu selection couldn't navigate ({e.Message})");
        }
        _workHistoryEvent(addon, node, message);
    }

    /// <summary>The roster picker's press (<see cref="PickerPressPattern"/>): Select Unit on a unit already picked is
    /// Confirm Units, as Start was. A group ReMixed's picker wouldn't send (0xE6 1CCF43-1CD025: no human for a
    /// Proposition, Job or Contest; a pass-or-fail mission's requirement unmet) isn't confirmed: Confirm Units buzzes as
    /// it does with nobody picked, and filling the last place keeps picking.</summary>
    [UnmanagedCallersOnly]
    private static void OnPickerPress(nint picker, int* press)
    {
        var hidden = false;
        byte picked = 0;
        try
        {
            if (press != null && *press == SelectPress && PickedUnderCursor(picker))
            {
                *press = ConfirmUnitsPress;
                _log.Info($"dispatch missions: confirm on a picked unit confirms the {*(byte*)(picker + PickedCountAt)} " +
                          "unit(s) picked");
            }
            if (press != null && *press == ConfirmUnitsPress && Refused(picker))
            {
                picked = *(byte*)(picker + PickedCountAt);
                *(byte*)(picker + PickedCountAt) = 0;
                hidden = true;
            }
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: the roster picker's press couldn't be read ({e.Message})");
        }
        _pickerPress(picker, press);
        if (hidden)
            *(byte*)(picker + PickedCountAt) = picked;
        try
        {
            if (!hidden && press != null && *press == ConfirmState && Refused(picker))
                *press = KeepPickingState;
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: the roster picker's full group couldn't be checked ({e.Message})");
        }
    }

    internal const int ConfirmState = 7, KeepPickingState = 0x19;

    /// <summary>Whether the picked group can't go on the focused entry, as ReMixed's picker refuses it; logged.</summary>
    private static bool Refused(nint picker)
    {
        if (!_dispatchView || _pickRecord == null || EntryForCarrier(FocusedCarrier()) is not { } entry)
            return false;
        Span<byte> slots = stackalloc byte[MostPicked];
        var units = PickedSlots(picker, slots);
        if (units == 0)
            return false;
        string? why = null;
        if (DispatchRules.NeedsHuman(entry.Kind))
        {
            var human = false;
            foreach (var slot in slots[..units])
                human |= slot < UnitTables.RosterSlots && DispatchRules.IsHuman(_roster + slot * UnitTables.RosterSize);
            if (!human)
                why = "needs a human in the group";
        }
        if (why == null && entry.Kind == "Proposition"
            && DispatchRules.Missions[entry.Effect - 1].Level == DispatchRules.Requirement
            && !DispatchRules.RequirementMet(slots[..units], _roster))
            why = "needs a unit who can reach it (job 0x5F or 0x57, or a human with movement 0x1EC, 0x1FB, 0x1F2 or 0x1F3)";
        if (why == null)
            return false;
        _log.Info($"dispatch missions: {entry.Kind} '{entry.Name}' {why}; the group isn't confirmed");
        return true;
    }

    /// <summary>The send's way from the picker's picks to roster slots (0x36CE26 in 0x36CC50): a unit list's filter
    /// (0x2C0D14, its struct with 0x101 at +8), each pick's place in it (0x0FABC4) and that menu record's slot
    /// (<see cref="MenuRecordsAt"/>[place] + 0x2C).</summary>
    internal const string PickedSlotsPattern =
        "4C 89 7C 24 48 C7 44 24 50 01 01 00 00 4C 89 7C 24 40 E8 ?? ?? ?? ?? 4C 8B 35 ?? ?? ?? ?? 48 8D 1D";
    private static delegate* unmanaged<byte*, void> _pickFilter;
    private static delegate* unmanaged<int, byte*, byte*, int, int> _pickRecord;
    private static nint* _menuRecords;
    internal static nint PickFilterAt => (nint)_pickFilter;
    internal static nint PickRecordAt => (nint)_pickRecord;
    internal static nint MenuRecordsAt => (nint)_menuRecords;

    private static void FindPickedSlots(GameImage image)
    {
        var at = image.FindUnique(PickedSlotsPattern);
        if (*(byte*)(at + 0x12) != 0xE8 || *(byte*)(at + 0x68) != 0xE8 || *(ushort*)(at + 0x71) != 0x8D48)
            throw new InvalidDataException("the send's picks-to-slots steps moved");
        _pickFilter = (delegate* unmanaged<byte*, void>)GameImage.Rip(at + 0x12, 1, 5);
        _pickRecord = (delegate* unmanaged<int, byte*, byte*, int, int>)GameImage.Rip(at + 0x68, 1, 5);
        _menuRecords = (nint*)GameImage.Rip(at + 0x71, 3, 7);
    }

    /// <summary>The picker's picks as roster slots, as the send finds them.</summary>
    private static int PickedSlots(nint picker, Span<byte> slots)
    {
        var buffer = stackalloc byte[0x40];
        new Span<byte>(buffer, 0x40).Clear();
        *(int*)(buffer + 0x10) = 0x101;
        _pickFilter(buffer + 8);
        var units = 0;
        var picked = Math.Min((int)*(byte*)(picker + PickedCountAt), MostPicked);
        for (var k = 0; k < picked && units < slots.Length; k++)
        {
            var view = *(int*)(picker + PickedAt + 4 * k);
            if (view < 0)
                break;
            *(int*)(buffer + 4) = view;
            var place = _pickRecord(0, buffer + 8, buffer, 0);
            if (place >= 0 && _menuRecords[place] != 0)
                slots[units++] = (byte)*(short*)(_menuRecords[place] + 0x2C);
        }
        return units;
    }

    /// <summary>The Tavern screen ([[0x3CD9DA8] + 0x10] + 0x148), or 0.</summary>
    internal static nint BarScreenObject()
    {
        var root = _uiRoot == null ? 0 : *_uiRoot;
        var context = root == 0 ? 0 : *(nint*)(root + 0x10);
        return context == 0 ? 0 : *(nint*)(context + 0x148);
    }

    /// <summary>Whether the unit under the picker's cursor is one of its picked units.</summary>
    private static bool PickedUnderCursor(nint picker)
    {
        var count = picker == 0 ? 0 : Math.Min((int)*(byte*)(picker + PickedCountAt), MostPicked);
        var root = _uiRoot == null ? 0 : *_uiRoot;
        var context = root == 0 ? 0 : *(nint*)(root + 0x10);
        var view = context == 0 ? 0 : *(nint*)(context + UnitViewAt);
        if (count == 0 || view == 0)
            return false;
        var cursor = *(int*)(view + CursorUnitAt);
        for (var k = 0; k < count; k++)
            if (*(int*)(picker + PickedAt + 4 * k) == cursor)
                return true;
        return false;
    }

    [UnmanagedCallersOnly]
    private static void OnListDetail(nint addon, int row)
    {
        if (_dispatchView)
        {
            _listAddon = addon;
            var source = *(nint*)(addon + 0x38);
            if (source != 0)
                _listModel = source - 0x58;
        }
        _listDetail(addon, row);
    }

    /// <summary>The text rows of a contest's report by its placing, four a contest (first, second, third, none), after
    /// the catalog's (tools/build_mod.py, DISPATCH_PLACING_FIRST): its row stands in for the contest's own while its
    /// report is up, so the report says what ReMixed's 0xE8 does for that placing.</summary>
    internal const int ContestPlacingFirst = 222;

    /// <summary>The text rows of a Proposition's report when its success raises its kind's mission level, one a
    /// Proposition in the catalog's order, after the contests' (tools/build_mod.py, DISPATCH_LEVEL_UP_FIRST): its report
    /// with ReMixed's "Well, look at that! You've increased your ... mission level!" (0xE9's message 10). A mission
    /// completes the set it's in, so the level it can raise its kind to is its set's number.</summary>
    internal const int LevelUpFirst = ContestPlacingFirst + 4 * 12;

    [UnmanagedCallersOnly]
    private static nint OnTableRow(int table, int key)
    {
        try
        {
            if (_dispatchView && table == ProfitTable && EntryForCarrier(key) is { } entry)
            {
                key = entry.Key;
                if (entry.Kind == "Contest" && _pendingOutcome is { Kind: "Contest", Placing: >= 1 and <= 4 } report
                    && report.Effect == entry.Effect)
                    key = ContestPlacingFirst + 4 * entry.Effect + report.Placing - 1;
                else if (entry.Kind == "Proposition" && _pendingOutcome is { Kind: "Proposition", Success: true } done
                         && done.LevelUp > 0 && done.Effect == entry.Effect)
                    key = LevelUpFirst + entry.Key - PropositionTextFirst;
            }
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: a virtual text row couldn't be selected ({e.Message})");
        }
        return _tableRow(table, key);
    }

    [UnmanagedCallersOnly]
    private static void OnNumericProfit(ushort* output, int row)
    {
        var entry = _dispatchView ? EntryForCarrier(row) : null;
        _numericProfit(output, entry == null ? row : NumericTemplateRow);
        if (entry == null)
            return;
        try
        {
            PrepareNumericEntry(output, entry);
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: {entry.Name}'s numeric row couldn't be prepared ({e.Message})");
        }
    }

    /// <summary>An entry's numbers in its native row (23 halfwords, as 0x2CCDC4 leaves them): the most units (+1),
    /// the fee (+4 and +5, which the sender adds up and takes), the days (+6, +7). ReMixed's: <see
    /// cref="DispatchRules.MaxUnits"/>, <see cref="DispatchRules.Cost"/> and <see cref="DispatchRules.Days"/>.</summary>
    private static void PrepareNumericEntry(ushort* output, DispatchEntry entry)
    {
        output[16] = 0;
        output[17] = 0;
        if (entry.Kind == "Menu")
        {
            // Navigation is not an errand and must not look as if accepting the row costs gil or takes days.
            output[1] = 0;
            output[4] = 0;
            output[5] = 0;
            output[6] = output[7] = 0;
            return;
        }
        var story = Math.Max(0, Nemesis.GetVariable(StoryVariable));
        output[1] = (ushort)DispatchRules.MaxUnits(entry.Kind, story);
        output[4] = (ushort)DispatchRules.Cost(entry.Kind, entry.Effect, story, Get);
        output[5] = 0;
        output[6] = output[7] = (ushort)DispatchRules.Days(Get);
    }

    [UnmanagedCallersOnly]
    private static void OnErrandList(nint screen)
    {
        Span<int> variables = stackalloc int[NativeRows];
        Span<byte> countdowns = stackalloc byte[NativeRows];
        var forced = false;
        int* rowCount = null;
        var savedRowCount = 0;
        var limited = false;
        try
        {
            MigrateLegacyRecords();
            _listModel = screen;
            if (_dispatchView)
            {
                BuildCarrierMap();
                SaveCarrierState(variables, countdowns, open: false);
                forced = true;
            }
            rowCount = NativeProfitRowCount();
            if (rowCount == null)
                throw new InvalidDataException("the Profit table's native row count is unavailable");
            savedRowCount = *rowCount;
            if (savedRowCount > NativeRows)
            {
                *rowCount = NativeRows;
                limited = true;
            }
            _errandList(screen);
            if (limited)
            {
                *rowCount = savedRowCount;
                limited = false;
            }
            var before = (*(nint*)(screen + ListEnd) - *(nint*)(screen + ListBegin)) / 8;
            FilterList(screen, _dispatchView);
            var after = (*(nint*)(screen + ListEnd) - *(nint*)(screen + ListBegin)) / 8;
            _log.Info($"dispatch missions: native list built {before} row(s), kept {after}; separate view {_dispatchView}");
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: the native list couldn't be virtualized ({e.Message})");
        }
        finally
        {
            if (limited)
                *rowCount = savedRowCount;
            if (forced)
                RestoreCarrierState(variables, countdowns);
        }
    }

    /// <summary>
    /// The native list assumes Profit has exactly 96 rows: for every row it reads event variable 0x360 + row, whose
    /// valid storage ends at 0x3BF. The localized table is larger only so the virtual rows have native text records.
    /// Limit the original scan through this count, then restore it before the virtual text lookups in FilterList.
    /// </summary>
    private static int* NativeProfitRowCount()
    {
        var table = _profitTable == null ? 0 : *_profitTable;
        if (table == 0 && _tableManager != null && *_tableManager != 0 && _profitTableLoader != null)
        {
            table = _profitTableLoader(*_tableManager, ProfitTable);
            if (table != 0)
                *_profitTable = table;
        }
        if (table == 0)
            return null;
        var rows = *(nint*)(table + 0x30);
        if (rows == 0)
            return null;
        rows = *(nint*)(rows + 0x38);
        return rows == 0 ? null : (int*)(rows + 0x24);
    }

    private static void FilterList(nint screen, bool dispatch)
    {
        var begin = *(nint*)(screen + ListBegin);
        var end = *(nint*)(screen + ListEnd);
        if (begin == 0 || end < begin || (end - begin) % 8 != 0 || end - begin > 0x1000)
            return;
        var write = begin;
        for (var read = begin; read < end; read += 8)
        {
            var row = *(int*)read;
            var entry = dispatch ? EntryForCarrier(row) : null;
            var keep = dispatch ? entry != null : row < NativeRows;
            if (!keep)
                continue;
            *(long*)write = *(long*)read;
            if (entry != null)
            {
                var text = _tableRow(ProfitTable, entry.Key);
                if (text != 0)
                    *(int*)(write + 4) = *(int*)(text + 0x24);
            }
            write += 8;
        }
        *(nint*)(screen + ListEnd) = write;
    }

    [UnmanagedCallersOnly]
    private static void OnPrepare()
    {
        // The Tavern menu's Dispatch Missions button, by Errands' own case: the view prepares the screen itself
        // (calling Prepare again, which comes back here with no button pending). If it can't, Errands open as usual.
        var chosen = _menuDispatchScreen;
        _menuDispatchScreen = 0;
        if (chosen != 0 && OpenDispatch(chosen))
            return;
        Span<int> variables = stackalloc int[NativeRows];
        Span<byte> countdowns = stackalloc byte[NativeRows];
        Span<byte> rows = stackalloc byte[NativeRecords];
        Span<byte> states = stackalloc byte[NativeRecords];
        Span<byte> indices = stackalloc byte[NativeRecords];
        var mapped = 0;
        var forced = false;
        var called = false;
        try
        {
            MigrateLegacyRecords();
            if (_dispatchView)
            {
                if (!_buildingPool)
                    BuildCarrierMap();
                SaveCarrierState(variables, countdowns, open: true);
                forced = true;
                var count = Math.Min(*Count, (byte)NativeRecords);
                for (var i = 0; i < count; i++)
                {
                    var record = RecordsAt + i * RecordBytes;
                    if (!IsDispatchRecord(record) || !Carriers.TryGetValue(record[1], out var carrier))
                        continue;
                    rows[mapped] = record[1];
                    states[mapped] = record[0];
                    indices[mapped] = (byte)i;
                    record[1] = (byte)carrier;
                    record[0] &= 0x7F;
                    mapped++;
                }
            }
            _prepare();
            called = true;
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: the native screen couldn't prepare ({e.Message})");
        }
        finally
        {
            if (!called)
                _prepare();
            for (var k = 0; k < mapped; k++)
            {
                var record = RecordsAt + indices[k] * RecordBytes;
                record[1] = rows[k];
                record[0] = states[k];
            }
            if (forced)
                RestoreCarrierState(variables, countdowns);
        }
    }

    /// <summary>The native sender (0x36A7D8), run by the world map's Tavern state once "Dispatch" is answered: it pays
    /// the fee, sets the selected errand's nibble (var 0x35F + the errand: |8, then |2), writes the next record (+0 1,
    /// +1 the errand less one) and counts it. The selected errand (<see cref="SelectedRow"/>) isn't the carrier row
    /// for Dispatch's rows, whose text records are virtual (<see cref="OnTableRow"/>): Valor, carrier 0 and key 96, was
    /// sent as errand 90 (seen in the hidden PC game, 2026-11-19). So the group was never marked as ReMixed's (the
    /// remaster's day change would have reported it as its own errand 90), the native nibble and record went to that
    /// errand, and an errand past the native 96 would put the nibble past their variables (0x3BF). The row sent is now
    /// the catalog's focused one (<see cref="FocusedCarrier"/>), which opened the picker; the sender is given that
    /// carrier's own errand, so what it writes stays in the carrier's nibble and count down, which are put back after,
    /// and the record is marked as ReMixed's group with the entry's key. Each send is logged.</summary>
    [UnmanagedCallersOnly]
    private static void OnSend()
    {
        var selected = SelectedRow == null ? -1 : (int)*SelectedRow;
        var carrier = FocusedCarrier();
        var entry = _dispatchView ? EntryForCarrier(carrier) : null;
        var before = Math.Min(*Count, (byte)NativeRecords);
        _log.Info($"dispatch missions: sending row {carrier} (the game's errand {selected}) " +
                  (_dispatchView ? $"on {_page}" : "outside the Dispatch view") + " as " +
                  (entry == null ? "nothing of Dispatch's" : $"{entry.Kind} '{entry.Name}' (key {entry.Key})") +
                  $"; {before} group(s) out");
        if (entry == null || SelectedRow == null)
        {
            _send();
            return;
        }
        var variable = FirstState + carrier;
        var savedVariable = Nemesis.GetVariable(variable);
        var savedCountdown = States[carrier];
        var sent = false;
        try
        {
            *SelectedRow = (ushort)(carrier + 1);
            _send();
            if (*Count == before + 1 && before < NativeRecords)
            {
                var record = RecordsAt + before * RecordBytes;
                record[0] |= DispatchRecord;
                record[1] = (byte)entry.Key;
                // ReMixed's days (0xE6 1CD24A): out from the Exploration level, of 7; no stale units past the group's.
                record[2] = (byte)DispatchRules.KindLevel(DispatchRules.Exploration, Get);
                record[3] = 7;
                for (var k = Math.Min(record[5], (byte)MostPicked); k < MostPicked; k++)
                    record[6 + k] = 0;
                sent = true;
                _log.Info($"dispatch missions: sent {record[5]} unit(s) on {entry.Kind} '{entry.Name}'");
            }
            else
                _log.Warn($"dispatch missions: {entry.Name}'s group wasn't counted (groups {before} -> {*Count})");
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: {entry.Name} couldn't send its group ({e.Message})");
        }
        finally
        {
            *SelectedRow = (ushort)selected;
            Nemesis.SetVariable(variable, savedVariable, 0);
            States[carrier] = savedCountdown;
        }
        if (sent && entry.Kind == "Proposition")
            Set(0x35F + entry.Effect, 0xA);
        if (sent && entry.Kind == "Contest")
            States[ContestByte] = (byte)ContestId(entry);
    }

    private static int ContestId(DispatchEntry entry) => entry.Effect < 6 ? 0xA1 + entry.Effect : 0xB1 + entry.Effect - 6;

    /// <summary>The carrier of the catalog's focused record, as the remaster's own abandon (0x2EE1C8) finds it: the
    /// record at the focus (ProfitMain's +0xC0; 0x1A1D28: the records 0x158 bytes each from +0x3E8 to +0x3F0), its row
    /// at +0x138. The focus is a place in the list, not the carrier: groups out are listed last (seen in the hidden PC
    /// game, 2026-11-19: Valor out was the 7th place, carrier 0). -1 outside the Dispatch view or past the native rows.</summary>
    private static int FocusedCarrier()
    {
        if (!_dispatchView || _profitMain == 0)
            return -1;
        var focused = *(int*)(_profitMain + 0xC0);
        var begin = *(nint*)(_profitMain + 0x3E8);
        var end = *(nint*)(_profitMain + 0x3F0);
        if (begin == 0 || end < begin || focused < 0 || focused >= (end - begin) / 0x158)
            return -1;
        var carrier = *(int*)(begin + focused * 0x158L + 0x138);
        return carrier is >= 0 and < NativeRows ? carrier : -1;
    }

    /// <summary>The native abandon (0x2EE1C8): it takes the catalog's focused record's row (+0x138, the carrier),
    /// frees the units of the record whose +1 is that row, closes the records up and clears the row's nibble's bit 2.
    /// It went by <see cref="SelectedRow"/> here, which is left from the last send (<see cref="OnSend"/>), not the row
    /// recalled, so a recall from Dispatch found no entry and the native looked for a record by the carrier, which
    /// ReMixed's group keeps as its key; it goes by the focused record's row now, as the native does (seen in the
    /// hidden PC game, 2026-11-19: Valor recalled, its unit back).</summary>
    [UnmanagedCallersOnly]
    private static void OnAbandon()
    {
        var carrier = FocusedCarrier();
        var entry = _dispatchView ? EntryForCarrier(carrier) : null;
        _log.Info($"dispatch missions: recalling row {carrier} as " +
                  (entry == null ? "nothing of Dispatch's" : $"{entry.Kind} '{entry.Name}'"));
        if (entry == null)
        {
            _abandon();
            return;
        }

        var count = Math.Min(*Count, (byte)NativeRecords);
        byte* selected = null;
        for (var i = 0; i < count; i++)
        {
            var record = RecordsAt + i * RecordBytes;
            if (IsDispatchRecord(record) && record[1] == entry.Key)
                selected = record;
            else if (!IsDispatchRecord(record) && record[1] == carrier)
                record[1] = 0xFE; // prevent a native errand with the carrier row from being recalled instead
        }
        if (selected == null)
        {
            for (var i = 0; i < count; i++)
                if (RecordsAt[i * RecordBytes + 1] == 0xFE)
                    RecordsAt[i * RecordBytes + 1] = (byte)carrier;
            _abandon();
            return;
        }

        selected[0] &= 0x7F;
        selected[1] = (byte)carrier;
        var before = *Count;
        _abandon();
        var after = Math.Min(*Count, (byte)NativeRecords);
        for (var i = 0; i < after; i++)
        {
            var record = RecordsAt + i * RecordBytes;
            if (record[1] == 0xFE)
                record[1] = (byte)carrier;
        }
        if (*Count < before)
        {
            // No refund (0xE8 LABEL 04): the Proposition open again, or the sign's contest enterable again.
            if (entry.Kind == "Proposition")
                Set(0x35F + entry.Effect, 0);
            if (entry.Kind == "Contest")
                States[ContestByte] = 0;
            _log.Info($"dispatch missions: recalled {entry.Kind} '{entry.Name}'");
        }
        else
        {
            // The native routine declined the recall. Put the selected virtual record back exactly as it was.
            for (var i = 0; i < after; i++)
            {
                var record = RecordsAt + i * RecordBytes;
                if (!IsDispatchRecord(record) && record[1] == carrier)
                {
                    record[0] |= DispatchRecord;
                    record[1] = (byte)entry.Key;
                    break;
                }
            }
        }
    }

    /// <summary>The errand picker's units (<see cref="CandidatePattern"/>): in the Dispatch view, ReMixed's.</summary>
    [UnmanagedCallersOnly]
    private static byte* OnCandidate(int slot)
    {
        try
        {
            if (_dispatchView && _roster != null)
                return DispatchRules.CanGo(_roster, slot) ? _roster + slot * UnitTables.RosterSize : null;
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: roster slot {slot} couldn't be checked for the picker ({e.Message})");
        }
        return _candidate(slot);
    }

    /// <summary>A finished errand's results (<see cref="ResultsPattern"/>): for ReMixed's group, the native ones are
    /// replaced by ReMixed's (<see cref="DispatchRules.Report"/>), which the report then shows and pays.</summary>
    [UnmanagedCallersOnly]
    private static void OnResults(int index)
    {
        DispatchEntry? entry = null;
        byte* record = null;
        var lent = false;
        try
        {
            if (index >= 0 && index < Math.Min(*Count, (byte)NativeRecords))
            {
                record = RecordsAt + index * RecordBytes;
                if (LentKeys[index] >= 0)
                    entry = Entries.GetValueOrDefault(LentKeys[index]);
                else if (IsDispatchRecord(record) && Entries.TryGetValue(record[1], out entry)
                         && Carriers.TryGetValue(entry.Key, out var carrier))
                {
                    // The native reads the record's errand row; lend it the carrier so it reads a native one.
                    LentKeys[index] = entry.Key;
                    record[1] = (byte)carrier;
                    record[0] &= 0x7F;
                    lent = true;
                }
            }
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: a finished group couldn't be read for its results ({e.Message})");
        }
        _results(index);
        if (lent)
        {
            record[1] = (byte)LentKeys[index];
            record[0] |= DispatchRecord;
            LentKeys[index] = -1;
        }
        if (entry == null)
            return;
        try
        {
            var units = Math.Min(record[5], (byte)MostPicked);
            var outcome = DispatchRules.Report(entry.Kind, entry.Effect, new ReadOnlySpan<byte>(record + 6, units),
                _roster, ReportContext(entry));
            if (DispatchRules.FoundFlag(outcome.Found, outcome.FoundId) is var flag && flag > 0
                && Nemesis.GetVariable(flag) != 0)
            {
                // Already found (by the remaster's own errands, or an earlier find): the remaster's report would show it
                // discovered again and count it toward its Adventurer and Treasure Hunter ranks, so past Master every
                // such report said "Level up!" (a player, 2026-12-09). ReMixed only sets the flag, already set.
                _log.Info($"dispatch missions: {entry.Name}'s find {outcome.Found}:{outcome.FoundId} was already found");
                outcome.Found = outcome.FoundId = 0;
            }
            WriteResults(outcome, units);
            _pendingOutcome = outcome;
            _log.Info($"dispatch missions: {entry.Kind} '{entry.Name}' results: {outcome}");
        }
        catch (Exception e)
        {
            _pendingOutcome = null;
            _log.Error($"dispatch missions: {entry.Name}'s results couldn't be worked out ({e.Message})");
        }
    }

    /// <summary>What a report reads besides its group: the missions' states, the variables, the story section, whether
    /// a Job's JP is whole (<see cref="WholeJobJp"/>) and the Enemy Level Boost's floor for the party level.</summary>
    private static DispatchRules.Context ReportContext(DispatchEntry entry) =>
        new(Get, id => Nemesis.GetVariable(id), Math.Max(0, Nemesis.GetVariable(StoryVariable)),
            entry.Kind == "Job" && entry.Effect is >= 0 and < 4 && WholeJobJp[entry.Effect],
            LevelScaling.Floor == null ? 0 : *LevelScaling.Floor, Random.Shared,
            entry.Kind == "Proposition" ? Interlocked.Exchange(ref HarnessRoll, -1) : -1);

    /// <summary>For the harness (<c>dispatch roll N</c>): the next Proposition's success roll, 0-99 (-1 none).</summary>
    internal static int HarnessRoll = -1;

    internal const int StoryVariable = 0x6F;

    /// <summary>Whether each Job pays its JP whole: two or more of its crews were home when the Dispatch view opened
    /// (0xC7's flags 0x89, 0x8D, 0x8E and 0x8F, set as the tavern opens); otherwise halved.</summary>
    private static readonly bool[] WholeJobJp = new bool[4];

    private static void CountJobCrewsHome()
    {
        Span<int> home = stackalloc int[4];
        var count = Math.Min(*Count, (byte)NativeRecords);
        for (var i = 0; i < count; i++)
        {
            var record = RecordsAt + i * RecordBytes;
            if (IsDispatchRecord(record) && (record[0] & 4) != 0 && Entries.TryGetValue(record[1], out var entry)
                && entry.Kind == "Job" && entry.Effect is >= 0 and < 4)
                home[entry.Effect]++;
        }
        for (var job = 0; job < 4; job++)
            WholeJobJp[job] = home[job] >= 2;
    }

    /// <summary>ReMixed's outcome into the native results: a success (0) or a failure (2), each unit's JP and the
    /// group's gil as the report shows them (0x370C58 passes the JP, the gil added up, the find and the date to its
    /// screen), and a treasure or wonder found. The payout pays the gil and the find; the JP goes to the job
    /// ReMixed names (<see cref="DispatchRules.Apply"/>), so <see cref="OnReport"/> keeps the payout's hands off it.</summary>
    private static void WriteResults(DispatchRules.Outcome outcome, int units)
    {
        *(int*)(Results + ResultSkipped) = 0;
        *(int*)(Results + ResultOutcome) = outcome.NativeOutcome;
        for (var k = 0; k < MostPicked; k++)
        {
            ((int*)(Results + ResultBase))[k] = 0;
            ((int*)(Results + ResultJp))[k] = k < units ? outcome.Jp[k] : 0;
            // The report adds the units' gil up (0x36FF30); ReMixed earns it as the group's, so it's the first's.
            ((int*)(Results + ResultGil))[k] = k == 0 ? outcome.Gil : 0;
        }
        *(int*)(Results + ResultFound) = outcome.Found;
        *(int*)(Results + ResultFoundId) = outcome.FoundId;
        *(int*)(Results + ResultFoundGil) = 0;
    }

    [UnmanagedCallersOnly]
    private static void OnDayChange()
    {
        Span<byte> dispatch = stackalloc byte[NativeRecords * RecordBytes];
        var dispatchCount = 0;
        var calledNative = false;
        try
        {
            MigrateLegacyRecords();
            var count = Math.Min(*Count, (byte)NativeRecords);
            var kept = 0;
            for (var i = 0; i < count; i++)
            {
                var record = RecordsAt + i * RecordBytes;
                if (IsDispatchRecord(record))
                {
                    new ReadOnlySpan<byte>(record, RecordBytes).CopyTo(dispatch[(dispatchCount * RecordBytes)..]);
                    dispatchCount++;
                }
                else
                {
                    if (kept != i)
                        new ReadOnlySpan<byte>(record, RecordBytes).CopyTo(
                            new Span<byte>(RecordsAt + kept * RecordBytes, RecordBytes));
                    kept++;
                }
            }
            new Span<byte>(RecordsAt + kept * RecordBytes, (count - kept) * RecordBytes).Clear();
            *Count = (byte)kept;
            // The day change counts the 96 bytes from States down (each one's low six bits, less 1 a day); the first
            // 48 hold ReMixed's mission states and its contest byte, which it would wear away. Put them back.
            Span<byte> states = stackalloc byte[StatesBytes];
            new ReadOnlySpan<byte>(States, StatesBytes).CopyTo(states);
            _dayChange();
            calledNative = true;
            states.CopyTo(new Span<byte>(States, StatesBytes));
            var afterNative = Math.Min(*Count, (byte)NativeRecords);
            for (var i = 0; i < dispatchCount && afterNative < NativeRecords; i++, afterNative++)
            {
                var source = dispatch[(i * RecordBytes)..((i + 1) * RecordBytes)];
                if ((source[0] & 4) == 0)
                {
                    source[2]++;
                    if (source[2] >= source[3])
                        source[0] |= 4;
                }
                source.CopyTo(new Span<byte>(RecordsAt + afterNative * RecordBytes, RecordBytes));
            }
            *Count = (byte)afterNative;
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: a dispatch group couldn't advance a day ({e.Message})");
            if (!calledNative)
                _dayChange();
        }
    }

    /// <summary>The Tavern catalog's requests (<see cref="ReportRequestPattern"/>). Its request 0xD (a finished group's
    /// report) looks for the record whose +1 is the focused row: ReMixed's groups are lent their carrier rows for it
    /// (<see cref="OnBarRequest"/>, once the request is known to be that one), and given their keys back after.</summary>
    [UnmanagedCallersOnly]
    private static void OnReportRequest(int* state)
    {
        _inReportRequest = true;
        try
        {
            _reportRequest(state);
        }
        finally
        {
            _inReportRequest = false;
            try
            {
                ReturnLentRows();
            }
            catch (Exception e)
            {
                _log.Error($"dispatch missions: a group's key couldn't be put back after its report request ({e.Message})");
            }
        }
    }

    private static void LendCarrierRows()
    {
        var count = Math.Min(*Count, (byte)NativeRecords);
        var lent = 0;
        for (var i = 0; i < count; i++)
        {
            var record = RecordsAt + i * RecordBytes;
            if (LentKeys[i] >= 0 || !IsDispatchRecord(record) || !Carriers.TryGetValue(record[1], out var carrier))
                continue;
            LentKeys[i] = record[1];
            record[1] = (byte)carrier;
            record[0] &= 0x7F;
            lent++;
        }
        _log.Info($"dispatch missions: a finished group's report asked for; {lent} group(s) lent their rows");
    }

    private static void ReturnLentRows()
    {
        for (var i = 0; i < NativeRecords; i++)
        {
            if (LentKeys[i] < 0)
                continue;
            var record = RecordsAt + i * RecordBytes;
            record[1] = (byte)LentKeys[i];
            record[0] |= DispatchRecord;
            LentKeys[i] = -1;
        }
    }

    [UnmanagedCallersOnly]
    private static void OnReport(nint screen)
    {
        DispatchEntry? entry = null;
        var carrier = -1;
        var variable = -1;
        var savedVariable = 0;
        byte savedCountdown = 0;
        Span<byte> slots = stackalloc byte[3];
        var units = 0;
        try
        {
            var index = *(int*)(screen + 0x2C);
            if ((uint)index < *Count)
            {
                var record = RecordsAt + index * RecordBytes;
                if (IsDispatchRecord(record) && Entries.TryGetValue(record[1], out entry))
                {
                    // The payout writes the record's row's variable (0x360 + row), count down and date: an entry this
                    // page doesn't list borrows row 0, whose three are put back as any carrier's are. Left with its
                    // key, the payout wrote past the native errands' 96 (variable 0x360 + 96 and on is another's).
                    if (!Carriers.TryGetValue(entry.Key, out carrier))
                        carrier = 0;
                    units = Math.Min(record[5], (byte)slots.Length);
                    new ReadOnlySpan<byte>(record + 6, units).CopyTo(slots);
                    record[0] &= 0x7F;
                    record[1] = (byte)carrier;
                    variable = FirstState + carrier;
                    savedVariable = Nemesis.GetVariable(variable);
                    savedCountdown = States[carrier];
                }
            }
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: a report couldn't read its group ({e.Message})");
        }

        // The payout writes the carrier row's date among the native errands' (9 bits a row): keep theirs.
        var dates = States - DatesBefore;
        var dateAt = carrier < 0 ? 0 : carrier * DateBits / 8;
        var savedDates = carrier < 0 ? (ushort)0 : *(ushort*)(dates + dateAt);
        // The payout adds each unit's JP to its current job; ReMixed's go where its rules say (DispatchRules.Apply).
        Span<int> shownJp = stackalloc int[MostPicked];
        var jp = (int*)(Results + ResultJp);
        if (entry != null)
            for (var k = 0; k < MostPicked; k++)
            {
                shownJp[k] = jp[k];
                jp[k] = -1;
            }
        _report(screen);
        if (entry != null)
            for (var k = 0; k < MostPicked; k++)
                jp[k] = shownJp[k];
        if (variable >= 0)
        {
            Nemesis.SetVariable(variable, savedVariable, 0);
            States[carrier] = savedCountdown;
            *(ushort*)(dates + dateAt) = savedDates;
        }
        if (entry == null)
            return;
        try
        {
            var outcome = _pendingOutcome ?? DispatchRules.Report(entry.Kind, entry.Effect, slots[..units], _roster,
                ReportContext(entry));
            _pendingOutcome = null;
            var changed = DispatchRules.Apply(outcome, slots[..units], _roster, id => Nemesis.GetVariable(id),
                (id, value) => Nemesis.SetVariable(id, value, 0), _inventory, Random.Shared);
            _log.Info($"dispatch missions: {entry.Kind} '{entry.Name}' reported for {units} unit(s): {outcome}; " +
                      $"{changed} lasting change(s)");
            if (entry.Kind == "Proposition")
                Set(0x35F + entry.Effect, outcome.Success ? 0xC : 0);
            if (outcome.Success && outcome.Reward == DispatchRules.Eureka)
            {
                // ReMixed goes on from the reports to the Treasure Wheel (0xE8 LABEL 05); here once on the world map.
                WheelPending = true;
                _log.Info("dispatch missions: Eureka's spin of the Treasure Wheel waits for the world map");
            }
        }
        catch (Exception e)
        {
            _log.Error($"dispatch missions: {entry.Name}'s result couldn't be applied ({e.Message})");
        }
    }

    private static DispatchEntry? EntryForCarrier(int carrier) =>
        carrier is >= 0 and < NativeRows && CarrierKeys[carrier] is var key && key >= 0
            && Entries.TryGetValue(key, out var entry) ? entry : null;

    private static bool IsDispatchRecord(byte* record) =>
        (record[0] & DispatchRecord) != 0 && record[1] is >= TrainingTextFirst and <= DispatchTextLast;

    private static void SaveCarrierState(Span<int> variables, Span<byte> countdowns, bool open)
    {
        for (var carrier = 0; carrier < _carrierCount; carrier++)
        {
            variables[carrier] = Nemesis.GetVariable(FirstState + carrier);
            countdowns[carrier] = States[carrier];
            Nemesis.SetVariable(FirstState + carrier, open ? variables[carrier] & ~6 : variables[carrier] | 4, 0);
            States[carrier] = 0;
        }
    }

    private static void RestoreCarrierState(ReadOnlySpan<int> variables, ReadOnlySpan<byte> countdowns)
    {
        for (var carrier = 0; carrier < _carrierCount; carrier++)
        {
            Nemesis.SetVariable(FirstState + carrier, variables[carrier], 0);
            States[carrier] = countdowns[carrier];
        }
    }

    private static void LoadCatalog()
    {
        if (_catalogLoaded)
            return;
        _catalogLoaded = true;
        var file = Path.Combine(Path.GetDirectoryName(typeof(TavernStorage).Assembly.Location) ?? "", CatalogFileName);
        if (File.Exists(file))
        {
            _catalog = JsonSerializer.Deserialize<DispatchEntry[]>(File.ReadAllText(file),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
        }
        if (_catalog.Length == 0)
        {
            _catalog = Enumerable.Range(0, 7).Select(k => new DispatchEntry(
                TrainingTextFirst + k, "Training", TrainingName(89 + k), "Special Training", 0, 0, 3, 1, k)).ToArray();
            _log.Warn($"dispatch missions: no {CatalogFileName}; only the seven fallback training rows are available");
        }
        Entries.Clear();
        foreach (var entry in _catalog)
        {
            if (entry.Key is < TrainingTextFirst or > DispatchTextLast || !Entries.TryAdd(entry.Key, entry))
                throw new InvalidDataException($"invalid or duplicate dispatch catalog key {entry.Key}");
        }
        LoadUiTexts();
        _log.Info($"dispatch missions: loaded {_catalog.Length} virtual entries from {CatalogFileName}");
    }

    /// <summary>The mod's UI texts for the Tavern (tools/build_mod.py, DISPATCH_UI_TEXT), by their keys in the
    /// options page's listing.</summary>
    private static void LoadUiTexts()
    {
        if (_uiTextsLoaded)
            return;
        _uiTextsLoaded = true;
        var options = Path.Combine(Path.GetDirectoryName(typeof(TavernStorage).Assembly.Location) ?? "",
                                   OptionsPage.FileName);
        if (!File.Exists(options))
            return;
        using var document = JsonDocument.Parse(File.ReadAllText(options));
        if (!document.RootElement.TryGetProperty("dispatch", out var dispatch))
            return;
        int Text(string name) => dispatch.TryGetProperty(name, out var value) ? value.GetInt32() : 0;
        _dispatchTitleText = Text("title");
        _dispatchPromptText = Text("prompt");
        _dispatchEmptyText = Text("empty");
        _missionsText = Text("missions");
        _missionsHelpText = Text("missions_help");
        _missionsQuestionText = Text("missions_accept");
        _missionsAcceptedText = Text("missions_accepted");
        _visitQuestionText = Text("visit_accept");
        _visitAcceptedText = Text("visit_accepted");
    }

    /// <summary>What the Missions list's prompt line says (<see cref="MissionPrompt"/>): its own help, the question
    /// whether to accept the posting under the cursor, or that one was accepted; for a visit to the Depths of Murond
    /// (<see cref="RemixedScenarios.Visits"/>) their own words.</summary>
    internal enum MissionsPrompt { Help, Question, Accepted, VisitQuestion, VisitAccepted }

    /// <summary>Puts <paramref name="prompt"/> in the Missions list's prompt line; false where it can't (no Missions
    /// list up, or no text for it).</summary>
    internal static bool ShowMissionsPrompt(MissionsPrompt prompt)
    {
        var text = prompt switch
        {
            MissionsPrompt.Question => _missionsQuestionText,
            MissionsPrompt.Accepted => _missionsAcceptedText,
            MissionsPrompt.VisitQuestion => _visitQuestionText > 0 ? _visitQuestionText : _missionsQuestionText,
            MissionsPrompt.VisitAccepted => _visitAcceptedText > 0 ? _visitAcceptedText : _missionsAcceptedText,
            _ => _missionsHelpText,
        };
        try
        {
            if (_missionsScreen == 0 || text <= 0 || _setText == null)
                return false;
            var rumors = *(nint*)(_missionsScreen + RumorsAt);
            if (rumors == 0)
                return false;
            SetPrompt(rumors, text);
            return true;
        }
        catch (Exception e)
        {
            _log.Error($"remixed scenarios: the Missions list's prompt couldn't change ({e.Message})");
            return false;
        }
    }

    private static void ApplyProfitHeading(bool dispatch)
    {
        // A node that no longer reads either heading isn't the heading any more (its screen gone): leave it be.
        var text = dispatch && _dispatchTitleText > 0 ? _dispatchTitleText : ErrandsHeadingText;
        foreach (var node in ProfitHeaderNodes)
        {
            if (node == 0 || !Harness.Readable(node, LayoutNodeBytes))
                continue;
            var now = *(int*)(node + NodeTextAt);
            if (now != ErrandsHeadingText && (now != _dispatchTitleText || _dispatchTitleText <= 0))
                continue;
            if (now == text)
                continue;
            *(int*)(node + NodeTextAt) = text;
            *(byte*)(node + NodeDirtyAt) = 1;
        }
    }

    private static void ForgetProfitHeading()
    {
        ProfitHeaderNodes.Clear();
        _profitHeaderMain = 0;
    }

    /// <summary>The description panel follows the page: a page with no rows hides it (none is focused to fill it),
    /// and the next page's focused row shows it again.</summary>
    private static void HideEmptyContents()
    {
        if (_carrierCount == 0 && _profitMain != 0 && _profitContents != null)
            _profitContents(_profitMain, 0, 1);
    }

    private static void ApplyProfitPrompt(bool dispatch)
    {
        if (_profitMain == 0 || _setText == null)
            return;
        var node = *(nint*)(_profitMain + 0x378);
        if (node == 0)
            return;
        var text = dispatch && _dispatchPromptText > 0 ? _dispatchPromptText : 0x74B;
        *(int*)(_profitMain + 0x3C8) = text;
        _setText(node, text, _profitMain + 0x3A8);
    }

    private static void BuildCarrierMap()
    {
        LoadCatalog();
        Array.Fill(CarrierKeys, -1);
        Carriers.Clear();
        var chosen = new List<DispatchEntry>();
        var story = Math.Max(0, Nemesis.GetVariable(0x6F));

        switch (_page)
        {
            case DispatchPage.Main:
                chosen.AddRange(_catalog.Where(e => e.Kind == "Menu" && e.Nav is "propositions" or "jobs" or
                    "training" or "contests" or "recall"));
                break;
            case DispatchPage.PropositionKinds:
                chosen.AddRange(_catalog.Where(e => e.Kind == "Menu" && e.Nav.StartsWith("category:",
                    StringComparison.Ordinal)));
                break;
            // ReMixed's menus (0xE5 1CA077-1CA78D): nothing can be sent with eight groups out; Propositions, Jobs and
            // Contests need a human free to go, Special Training any unit. A row whose group is out isn't listed: these
            // pages' rows are always made as rows to send (RewriteProfitRecords), so it would send a second group; its
            // group is under Recall Units, where it's recalled or reported, as in ReMixed. So one group a course and one
            // crew a Job (ReMixed's several crews a Job from section 13 aren't possible here).
            case DispatchPage.Propositions:
                if (_category != null && Sendable(needsHuman: true) && CurrentPropositionSet(_category, story) is var set
                    && set > 0)
                    chosen.AddRange(_catalog.Where(e => e.Kind == "Proposition" && e.Category == _category
                        && e.Set == set && Get(0x35F + e.Effect) == 0));
                break;
            case DispatchPage.Jobs:
                if (Sendable(needsHuman: true))
                    chosen.AddRange(_catalog.Where(e => e.Kind == "Job" && !Out(e)));
                break;
            case DispatchPage.Training:
                if (Sendable(needsHuman: false))
                    chosen.AddRange(_catalog.Where(e => e.Kind == "Training" && !Out(e)));
                break;
            case DispatchPage.Contests:
                // From section 5, the zodiac sign's contest, once a sign and one at a time (0xE5 1CA5DE-1CA763).
                if (story >= 5 && Sendable(needsHuman: true) && !_catalog.Any(e => e.Kind == "Contest" && Out(e)))
                {
                    var contest = DispatchRules.ContestOf(Nemesis.GetVariable(0x2E), Nemesis.GetVariable(0x2F));
                    if (States[ContestByte] != contest)
                    {
                        States[ContestByte] = 1; // ReMixed stores its comparison's result there, not 0
                        chosen.AddRange(_catalog.Where(e => e.Kind == "Contest"
                            && e.Effect == DispatchRules.ContestIndex(contest)));
                    }
                }
                break;
            case DispatchPage.Recall:
                var count = Math.Min(*Count, (byte)NativeRecords);
                for (var i = 0; i < count; i++)
                {
                    var record = RecordsAt + i * RecordBytes;
                    if (IsDispatchRecord(record) && Entries.TryGetValue(record[1], out var active))
                        chosen.Add(active);
                }
                break;
        }
        foreach (var entry in chosen.DistinctBy(e => e.Key))
        {
            if (Carriers.Count >= NativeRows)
                break;
            var carrier = Carriers.Count;
            CarrierKeys[carrier] = entry.Key;
            Carriers[entry.Key] = carrier;
        }
        _carrierCount = Carriers.Count;
    }

    private static void BuildCarrierPool()
    {
        LoadCatalog();
        Array.Fill(CarrierKeys, -1);
        Carriers.Clear();
        var chosen = new List<DispatchEntry>();
        var count = Math.Min(*Count, (byte)NativeRecords);
        for (var i = 0; i < count; i++)
        {
            var record = RecordsAt + i * RecordBytes;
            if (IsDispatchRecord(record) && Entries.TryGetValue(record[1], out var active))
                chosen.Add(active);
        }
        chosen.AddRange(_catalog);
        foreach (var entry in chosen.DistinctBy(e => e.Key).Take(NativeRows))
        {
            var carrier = Carriers.Count;
            CarrierKeys[carrier] = entry.Key;
            Carriers[entry.Key] = carrier;
        }
        _carrierCount = Carriers.Count;
    }

    /// <summary>The set a kind offers, 1-based (0 none): its next unfinished one while the story allows it
    /// (<see cref="DispatchRules.OfferedSet"/>).</summary>
    private static int CurrentPropositionSet(string category, int story)
    {
        var kind = Array.IndexOf(Kinds, category);
        return kind < 0 ? 0 : DispatchRules.OfferedSet(kind, story, Get) + 1;
    }

    private static readonly string[] Kinds = ["Salvaging", "Mining", "Exploration", "Combat", "Investigation", "Odd Jobs"];

    /// <summary>The byte holding nibbles 0x3BE and 0x3BF, where ReMixed keeps the contest entered this sign
    /// (0x800579A7).</summary>
    internal const int ContestByte = (0x3BE - FirstState) / 2;

    /// <summary>ReMixed's groups out (its eight records, the count byte 0x80057CE8).</summary>
    private static int GroupsOut()
    {
        var groups = 0;
        var count = Math.Min(*Count, (byte)NativeRecords);
        for (var i = 0; i < count; i++)
            if (IsDispatchRecord(RecordsAt + i * RecordBytes))
                groups++;
        return groups;
    }

    /// <summary>Whether an entry has a group out.</summary>
    private static bool Out(DispatchEntry entry)
    {
        var count = Math.Min(*Count, (byte)NativeRecords);
        for (var i = 0; i < count; i++)
        {
            var record = RecordsAt + i * RecordBytes;
            if (IsDispatchRecord(record) && record[1] == entry.Key)
                return true;
        }
        return false;
    }

    /// <summary>Whether a group can be sent at all: fewer than eight out and a unit (a human, if needed) free.</summary>
    private static bool Sendable(bool needsHuman)
    {
        if (GroupsOut() >= DispatchRules.MostGroups)
            return false;
        if (needsHuman)
            return DispatchRules.AnyHumanFree(_roster);
        for (var slot = 1; slot < OldGuests.FirstGuestSlot; slot++)
            if (DispatchRules.CanGo(_roster, slot))
                return true;
        return false;
    }

    private static DispatchPage HarnessPage() => _harnessKind switch
    {
        "Proposition" => DispatchPage.PropositionKinds,
        "Job" => DispatchPage.Jobs,
        "Training" => DispatchPage.Training,
        "Contest" => DispatchPage.Contests,
        _ => DispatchPage.Main,
    };

    private static bool Navigate(DispatchEntry entry)
    {
        switch (entry.Nav)
        {
            case "propositions": _page = DispatchPage.PropositionKinds; break;
            case "jobs": _page = DispatchPage.Jobs; break;
            case "training": _page = DispatchPage.Training; break;
            case "contests": _page = DispatchPage.Contests; break;
            case "recall": _page = DispatchPage.Recall; break;
            default:
                if (!entry.Nav.StartsWith("category:", StringComparison.Ordinal))
                    return false;
                _category = entry.Nav["category:".Length..];
                _page = DispatchPage.Propositions;
                break;
        }
        BuildCarrierMap();
        _log.Info($"dispatch missions: opened {_page}{(_category == null ? "" : $" ({_category})")}");
        return true;
    }

    private static void NavigateBack()
    {
        if (_page == DispatchPage.Propositions)
        {
            _page = DispatchPage.PropositionKinds;
            _category = null;
        }
        else
        {
            _page = DispatchPage.Main;
            _category = null;
        }
        BuildCarrierMap();
    }

    private static nint FindProfitMain(nint barScreen)
    {
        if (barScreen == 0 || ProfitMainStateAt == 0)
            return 0;
        var begin = *(nint*)(barScreen + 0x50);
        var end = *(nint*)(barScreen + 0x58);
        if (begin == 0 || end < begin || (end - begin) % 8 != 0 || end - begin > 0x100)
            return 0;
        for (var at = begin; at < end; at += 8)
        {
            var child = *(nint*)at;
            var vtable = child == 0 ? 0 : *(nint*)child;
            if (vtable != 0 && *(nint*)(vtable + 0xD0) == ProfitMainStateAt)
                return child;
        }
        return 0;
    }

    private static void ClearProfitMain()
    {
        if (_profitMain == 0)
            throw new InvalidDataException("the Tavern's Errands catalog is unavailable");
        var begin = *(nint*)(_profitMain + 0x3E8);
        var end = *(nint*)(_profitMain + 0x3F0);
        var capacity = *(nint*)(_profitMain + 0x3F8);
        if (begin == 0 && end == 0 && capacity == 0)
            return;
        if (begin == 0 || end < begin || capacity < end || (end - begin) % 0x158 != 0)
            throw new InvalidDataException("the Tavern's Errands records are invalid");
        *(nint*)(_profitMain + 0x3F0) = begin;
    }

    private static void CachePreparedRecords()
    {
        PreparedRecords.Clear();
        if (_profitMain == 0)
            return;
        var begin = *(nint*)(_profitMain + 0x3E8);
        var end = *(nint*)(_profitMain + 0x3F0);
        if (begin == 0 || end < begin || (end - begin) % 0x158 != 0)
            throw new InvalidDataException("the prepared Dispatch record pool is invalid");
        for (var record = begin; record < end; record += 0x158)
        {
            var carrier = *(int*)(record + 0x138);
            var entry = EntryForCarrier(carrier);
            if (entry == null)
                continue;
            var copy = new byte[0x158];
            new ReadOnlySpan<byte>((void*)record, copy.Length).CopyTo(copy);
            PreparedRecords[entry.Key] = copy;
        }
    }

    private static void RewriteProfitRecords()
    {
        if (_profitMain == 0 || _profitRecordInit == null)
            throw new InvalidDataException("the Tavern's Dispatch record pool is unavailable");
        var begin = *(nint*)(_profitMain + 0x3E8);
        var capacity = *(nint*)(_profitMain + 0x3F8);
        var required = (nint)(_carrierCount * 0x158L);
        if (begin == 0 || capacity < begin || capacity - begin < required)
            throw new InvalidDataException($"the Tavern's Dispatch record pool has room for fewer than {_carrierCount} rows");
        Span<ushort> numeric = stackalloc ushort[ProfitRowBytes];
        for (var carrier = 0; carrier < _carrierCount; carrier++)
        {
            var entry = EntryForCarrier(carrier) ?? throw new InvalidDataException($"missing carrier {carrier}");
            var record = begin + (nint)(carrier * 0x158L);
            if (_page == DispatchPage.Recall && PreparedRecords.TryGetValue(entry.Key, out var prepared))
            {
                prepared.CopyTo(new Span<byte>((void*)record, prepared.Length));
                *(int*)(record + 0x138) = carrier;
                continue;
            }
            _profitRecordInit(record);
            fixed (ushort* values = numeric)
            {
                _numericProfit(values, NumericTemplateRow);
                PrepareNumericEntry(values, entry);
                *(int*)(record + 0x13C) = 0;
                *(int*)(record + 0x140) = values[4] + values[5];
                *(int*)(record + 0x144) = -1;
                *(byte*)(record + 0x148) = 0;
                *(int*)(record + 0x150) = values[6];
                *(int*)(record + 0x154) = values[7];
            }
            *(int*)(record + 0x138) = carrier;
        }
        *(nint*)(_profitMain + 0x3F0) = begin + required;
    }

    private static void RefreshProfitMain(bool show = true)
    {
        if (_profitMain == 0 || _profitMainShow == null)
            throw new InvalidDataException("the Tavern's Errands catalog is unavailable");
        var begin = *(nint*)(_profitMain + 0x3E8);
        var end = *(nint*)(_profitMain + 0x3F0);
        if (begin == 0 || end < begin || (end - begin) % 0x158 != 0)
            throw new InvalidDataException("the Tavern's Errands records are invalid");
        var rows = (int)((end - begin) / 0x158);
        if (rows < _carrierCount)
            throw new InvalidDataException($"the Tavern built {rows} row(s), fewer than Dispatch needs ({_carrierCount})");
        *(nint*)(_profitMain + 0x3F0) = begin + (nint)(_carrierCount * 0x158L);
        *(int*)(_profitMain + 0xC0) = 0;
        ApplyProfitNumericText();
        if (show)
            _profitMainShow(_profitMain, _carrierCount);
        _needsRefresh = false;
    }

    private static bool IsNavigationPage() => _page is DispatchPage.Main or DispatchPage.PropositionKinds;

    private static void ApplyProfitNumericText()
    {
        if (_profitMain == 0)
            return;
        if (!_nativeNumericTextCaptured)
        {
            _nativeCostText = *(int*)(_profitMain + ProfitCostTextOffset);
            _nativeDayStartText = *(int*)(_profitMain + ProfitDayStartTextOffset);
            _nativeDayEndText = *(int*)(_profitMain + ProfitDayEndTextOffset);
            _nativeNumericTextCaptured = true;
        }
        if (IsNavigationPage())
        {
            // Categories are navigation, not errands, as in ReMixed's menus: no Days or Finder's Fee columns, their
            // heads and cells blank. Mission pages keep the native columns.
            *(int*)(_profitMain + ProfitCostTextOffset) = EmptyUiText;
            *(int*)(_profitMain + ProfitDayStartTextOffset) = EmptyUiText;
            *(int*)(_profitMain + ProfitDayEndTextOffset) = EmptyUiText;
            ApplyColumnHeads(true);
        }
        else
        {
            RestoreProfitNumericText();
            ApplyColumnHeads(false);
        }
    }

    /// <summary>The Errands screen's two column heads (<see cref="ColumnHeadAnchor"/>), or none if its layout isn't
    /// as seen: nothing is written to a node that isn't checked to be one of them.</summary>
    private static void FindColumnHeads()
    {
        ColumnHeads.Clear();
        _emptyListNode = 0;
        var first = _profitMain == 0 ? 0 : *(nint*)(_profitMain + ColumnHeadAnchor);
        if (first == 0 || !Harness.Readable(first, LayoutNodeBytes))
            return;
        var vtable = *(nint*)first;
        for (var k = 1; k < LayoutNodesScanned; k++)
        {
            var node = first + k * LayoutNodeBytes;
            if (!Harness.Readable(node, LayoutNodeBytes) || *(nint*)node != vtable)
                break;
            var text = *(int*)(node + NodeTextAt);
            if (text is DaysHeadText or FeeHeadText or NoDaysText)
                ColumnHeads.Add((node, text));
            else if (text == NoErrandsText && _dispatchEmptyText > 0)
                _emptyListNode = node;
        }
        SetEmptyListText(true);
        if (ColumnHeads.Count != 3)
        {
            _log.Info($"dispatch missions: the Errands screen's column texts weren't found ({ColumnHeads.Count} of 3); " +
                      "they stay on the category pages");
            ColumnHeads.Clear();
        }
    }

    /// <summary>The empty list's line, "No errands available.", as the Dispatch view's "No missions available."</summary>
    private static void SetEmptyListText(bool dispatch)
    {
        if (_emptyListNode == 0)
            return;
        var want = dispatch ? _dispatchEmptyText : NoErrandsText;
        if (*(int*)(_emptyListNode + NodeTextAt) != want)
        {
            *(int*)(_emptyListNode + NodeTextAt) = want;
            *(byte*)(_emptyListNode + NodeDirtyAt) = 1;
        }
        if (!dispatch)
            _emptyListNode = 0;
    }

    private static void ApplyColumnHeads(bool hide)
    {
        foreach (var (node, text) in ColumnHeads)
        {
            var want = hide ? EmptyUiText : text;
            if (*(int*)(node + NodeTextAt) == want)
                continue;
            *(int*)(node + NodeTextAt) = want;
            *(byte*)(node + NodeDirtyAt) = 1;
        }
    }

    private static void RestoreProfitNumericText()
    {
        if (_profitMain == 0 || !_nativeNumericTextCaptured)
            return;
        *(int*)(_profitMain + ProfitCostTextOffset) = _nativeCostText;
        *(int*)(_profitMain + ProfitDayStartTextOffset) = _nativeDayStartText;
        *(int*)(_profitMain + ProfitDayEndTextOffset) = _nativeDayEndText;
    }

    private static void RebuildProfitMain()
    {
        RewriteProfitRecords();
        RefreshProfitMain();
        _profitMainState(_profitMain, 4, 6);
        HideEmptyContents();
        ApplyProfitHeading(true);
        ApplyProfitPrompt(true);
    }

    private static void RefreshList(nint addon)
    {
        var source = *(nint*)(addon + 0x38);
        if (source == 0)
            throw new InvalidDataException("the native list has no backing vector");
        var begin = *(nint*)(source + 8);
        var capacity = *(nint*)(source + 0x18);
        if (begin == 0 || capacity < begin || capacity - begin < _carrierCount * 8L)
            throw new InvalidDataException("the native list's backing vector is too small");
        var write = begin;
        for (var carrier = 0; carrier < _carrierCount; carrier++)
        {
            var entry = EntryForCarrier(carrier) ?? throw new InvalidDataException($"missing carrier {carrier}");
            var text = _tableRow(ProfitTable, entry.Key);
            *(int*)write = carrier;
            *(int*)(write + 4) = text == 0 ? 0 : *(int*)(text + 0x24);
            write += 8;
        }
        *(nint*)(source + 0x10) = write;
        _listCount(addon + 0x48, _carrierCount);
        if (_carrierCount > 0)
        {
            _listSelect(addon + 0x48, 0, 0);
            _listDetail(addon, 0);
        }
        _listAddon = addon;
        _needsRefresh = false;
    }

    private static nint CurrentListAddon()
    {
        if (_listAddon != 0)
            return _listAddon;
        if (_listModel != 0)
        {
            var addon = *(nint*)(_listModel + 0x50);
            if (addon != 0)
                return addon;
        }
        var root = _uiRoot == null ? 0 : *_uiRoot;
        var context = root == 0 ? 0 : *(nint*)(root + 0x10);
        var model = context == 0 ? 0 : *(nint*)(context + 0xC8);
        return model == 0 ? 0 : *(nint*)(model + 0x50);
    }

    internal static string TrainingName(int course) => course switch
    {
        89 => "Valor", 90 => "Detection", 91 => "Theology", 92 => "Evolutionary", 93 => "Training",
        94 => "Retraining", 95 => "Transitioning", _ => $"course {course}",
    };

    internal static int MigrateLegacyRecords()
    {
        var count = Math.Min(*Count, (byte)NativeRecords);
        var kept = 0;
        var removed = 0;
        for (var i = 0; i < count; i++)
        {
            var record = RecordsAt + i * RecordBytes;
            var legacy = !IsDispatchRecord(record) && (record[1] > 95 || record[4] > 63 || record[5] > 3);
            if (!legacy)
            {
                if (kept != i)
                    new ReadOnlySpan<byte>(record, RecordBytes).CopyTo(
                        new Span<byte>(RecordsAt + kept * RecordBytes, RecordBytes));
                kept++;
                continue;
            }
            removed++;
            for (var k = 0; k < 3; k++)
            {
                var slot = record[6 + k];
                if (slot < UnitTables.RosterSlots)
                    _roster[slot * UnitTables.RosterSize + Errands.Errand] = 0;
            }
        }
        if (removed == 0)
            return 0;
        new Span<byte>(RecordsAt + kept * RecordBytes, (count - kept) * RecordBytes).Clear();
        *Count = (byte)kept;
        if (Interlocked.Increment(ref _migrations) <= 2)
            _log.Warn($"dispatch missions: recalled {removed} group(s) left by the retired event-menu screen");
        return removed;
    }

    internal static bool Holds(int id) => States != null && id is >= FirstState and <= LastState;

    internal static int Get(int id)
    {
        var at = id - FirstState;
        return States[at >> 1] >> (at & 1) * 4 & 0xF;
    }

    internal static void Set(int id, int value)
    {
        var at = id - FirstState;
        var shift = (at & 1) * 4;
        States[at >> 1] = (byte)(States[at >> 1] & ~(0xF << shift) | (value & 0xF) << shift);
    }

    internal static int Step(byte* records, int count)
    {
        var due = 0;
        for (var i = 0; i < Math.Min(count, Records); i++)
        {
            var record = records + i * RecordBytes;
            if ((record[0] & 4) != 0)
                continue;
            record[2]++;
            if (record[2] >= record[3])
            {
                record[0] |= 4;
                due++;
            }
        }
        return due;
    }
}
