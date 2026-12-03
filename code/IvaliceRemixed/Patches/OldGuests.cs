using System.Runtime.InteropServices;
using System.Text.Json;

namespace IvaliceRemixed.Patches;

/// <summary>
/// Guests saved on the sprite sets the build moved the remaster's units off (tools/build_mod.py REMASTER_OLD_GUESTS):
/// the remaster keeps a guest (Agrias in chapter 2, Rafa at Riovanes) in the roster's guest slots (50-53) and finds it
/// there by sprite set (0x2766C8, for a battle unit whose battle data loads its formation, flag 0x08). ReMixed's
/// characters took those guests' second sprite sets (Ashley on Agrias's 0x34), so the mod's battle data has the
/// guests on their first ones (Agrias 0x1E, Rafa 0x29), and a save made with an earlier build may hold one on the old
/// sprite set, which the battle data would no longer find. As a battle's units are made (0x27128C, before any is
/// looked up) a guest slot holding one of them (its old sprite set and the remaster's name id for it) moves to the new
/// sprite set, and its job with it where it's the old slot's own, while the story (var 0x6E) is before the point the
/// remaster's own event takes the guest out of the party; later records on the old sprite set are ReMixed's own
/// characters' (Ashley's, from progress 0x25, with a name id of her own) and stay as they are. Installed by
/// <see cref="Rules"/> with "old-guests".
/// <para>The same hook bridges the Argath campaign's first battle to the roster. ReMixed's opening swaps Algus into
/// roster slot 0, and its 0x006 battle loads him from that slot. The remaster interprets the same entry flag as
/// "search guest slots 50–53 by sprite set" only. For the one player-team Algus record, slot 0 is copied temporarily
/// into guest slot 50 while the game's unit maker runs; the resulting battle unit is then relinked from 50 to 0 and
/// the guest slot restored. Thus his menu, earned EXP/JP, and battle-end write-back belong to the roster leader.</para>
/// <para>ReMixed's battle data asks for a unit from the roster (flag 0x08) wherever the character may be in the party:
/// guests, its own recruits, the 1-A knights, Araguay's chocobo. The remaster's lookup for that flag searches only the
/// guest slots (0x2766C8), so anyone else came out an empty unit with Max HP 0 (Araguay's Boco ended its battle at
/// once in 0.9.7 and crashed the HP display later). In ReMixed's own scenarios, as their units are made
/// (<see cref="LoadFromRoster"/>): a character in a guest slot loads as before; a unique one (its own sprite set) in the
/// rest of the roster is copied into a free guest slot for the making and its unit linked back to its own slot, as the
/// Argath campaign's Algus is; a generic or a monster (sprite sets shared, so the guest lookup can't tell them apart)
/// or anyone not in the roster is made from its record's own data, with the flag cleared for the making, which is how
/// the remaster makes a unit that doesn't load (ReMixed's records for these are complete). The remaster's own battles
/// are left as they are.</para>
/// <para>And it brings back the guests ReMixed keeps (<see cref="LoadReturningGuests"/>): the remaster sends chapter 2's
/// guest Agrias away at Lionel and Mustadio at Goug and makes each afresh from battle data where they return (Agrias at
/// level 12), where ReMixed's battles there load its guests from the roster. The departures send nobody away now
/// (<see cref="DismissByName.GuestStays"/>), and the return's battle loads the guest instead of making one.</para>
/// Data: [[old sprite set, new sprite set, new job, name id, progress from which it's left], ...].
/// </summary>
internal static unsafe class OldGuests
{
    // The battle units' making (0x27128C, from the setup 0x30428C): mov rax, rsp; mov [rax+0x20], r9;
    // mov [rax+0x18], r8; mov [rax+0x10], rdx; mov [rax+8], rcx; push rbx, rbp, rsi, rdi, r12-r15; sub rsp, 0x88;
    // xor r15d, r15d; lea r11, [the image's start]; mov edx, r15d; mov [0xD405A3], r15b.
    internal const string MakeUnitsPattern =
        "48 8B C4 4C 89 48 20 4C 89 40 18 48 89 50 10 48 89 48 08 53 55 56 57 41 54 41 55 41 56 41 57 " +
        "48 81 EC 88 00 00 00 45 33 FF 4C 8D 1D ?? ?? ?? ?? 41 8B D7 44 88 3D";
    internal const int FirstGuestSlot = 0x32, GuestSlots = 4, RosterJob = 2, RosterErrand = 0x11E,
                       RosterName = 0x230;
    internal const int EntryUnits = 16, EntryUnitSize = 40, EntryFlags = 1, EntryTeam = 0x18;
    internal const byte Algus = 0x07, Gaffgarion = 0x17, Agrias = 0x1E, LoadsRoster = 0x08, PlayerControl = 0x08;
    internal const byte OldAgrias = 0x34, Ps1Bard = 0x38, RemasterBard = 0x5B, SideChapterParty = 0x10;
    /// <summary>0.9.22's frog scene (event 270) joined an empty Rafa as a guest: its override loads her from the
    /// formation as 0x19, which no roster unit had (hers is 0x29), so the unit was made empty ("? joined the party as a
    /// guest", level 0) and saved to a guest slot, where the next battle moved it to 0x29. Riovanes's gate (event 281)
    /// finds the guest Rafa by name and can find that one: the game closed on its screens (a tester, 2026-11-19). A
    /// guest slot holding Rafa's sprite set at level 0 (no recruit is) is emptied.</summary>
    internal const byte OldRafa = 0x19, Rafa = 0x29;
    // The remaster's own scenes load a story guest from a guest slot: Rafa in the frog scene and Yuguo Woods (entries
    // 0x1AE, 0x1AF), Mustadio in Goug's lowtown after the battle (event 170, entry 0x19C). In New Game+ the party can
    // already have that character, so RosterGuard keeps the duplicate guest out of the join before (Rafa's at Yardow,
    // Mustadio's in Goug's battle) and the entry has no guest slot to load. The unit setup then leaves the unit
    // unbuilt: a level-0 "?" in a battle, and in a scene a sprite drawn from whatever its sheet slot last held (after
    // Goug's battle, a black Mustadio who vanished as he walked; a tester on 0.9.77, 2026-12-02). Lend the party record
    // for the making, then link the unit back to its party slot and keep it out of the entry's join. The scenario
    // variable can still be zero when the remaster starts making the scene's units.
    internal const int RosterLevel = 0x1D;
    /// <summary>Araguay's chocobo: a monster (sprite set 0x82) named Boco, whose record asks for him from the roster.</summary>
    internal const byte Monster = 0x82, BocoName = 0x76;
    internal const int EntryName = 2, EntryJob = 0x0A, EntryTeamBits = 0x30;
    internal const byte Mustadio = 0x16, OldMustadio = 0x22;
    private const byte Beowulf = 0x1F;
    internal const int Lorne = 0x6A, Elias = 0x6B, Whitney = 0x6C, Lavian = 0x78, Alicia = 0x79;
    /// <summary>The roster-state bit 1-A's 0x0F3 gives Elias as he joins (PS1 +0xD0 0x80), which nothing of ReMixed's
    /// reads back and the remaster displays as an errand (Days Remaining: -1); the build leaves the write out.</summary>
    internal const byte EliasJoinBit = 0x80;
    /// <summary>Bryn and Lorne leave at 1-A's river camp (0x0F1, 0x113, 0x0F2: DismissUnit by name), before 0x0F3 sets
    /// the story progress (var 0x6E) to 7; from 1-A's start (0) they're in the roster only between 0x0ED (2) and then,
    /// and after 1-A (0xE on) never. A save made with a build whose DismissUnit missed them (before 0.9.18) still has them.
    /// </summary>
    internal const int Bryn = 0x69, PerformersGone = 7;
    internal const int Equipment = 0x0E, EquipmentSlots = 7, Items = 0x105, MaxOwned = 99;
    private static byte* _inventory;
    internal const int StoryProgress = 0x6E, ScenarioVar = 0x27, RosterSlots = 0x32;
    // The guest lookup (0x2766C8): test byte [rdx+1], 8; mov rbx, rdx; movzx ecx, byte [rdx]; je; lea eax, [r9+0x33];
    // lea r8, [the first guest slot] (roster slot 0x32). Read here rather than through UnitTables.Find, whose
    // roster walk the level scaling rewrites.
    internal const string GuestLookupPattern = "F6 42 01 08 48 8B DA 0F B6 0A 74 2A 41 8D 41 33 4C 8D 05 ?? ?? ?? ??";

    internal readonly record struct Guest(byte Old, byte Sprites, byte Job, int Name, int Until);
    /// <summary>A roster slot lent to a guest slot for one making: the entry record, the guest slot, the real slot.</summary>
    internal readonly record struct Borrowed(int Record, int Guest, int Slot, byte Sprites);

    internal static nint At;
    internal static Guest[] Guests = [];
    private static byte* _roster;
    private static byte* _units;
    private static delegate* unmanaged<int, int> _getVariable;
    private static delegate* unmanaged<nint, nint, nint, nint, long> _make;
    private static Log _log = null!;
    private static int _noted;

    public static string Install(Game game, JsonElement data)
    {
        _log = game.Log;
        Guests = data.EnumerateArray().Select(row => new Guest((byte)row[0].GetInt32(), (byte)row[1].GetInt32(),
            (byte)row[2].GetInt32(), row[3].GetInt32(), row[4].GetInt32())).ToArray();
        _roster = FindRoster(game.Image);
        _inventory = (byte*)IvaliceCore.Inventory.FindCount(game.Image).Inventory;
        RepairLoadedSideChapterRoster();
        _units = game.TurnCode.Units;
        _getVariable = (delegate* unmanaged<int, int>)EventVariables.Find(game.Image).Get;
        At = game.Image.FindUnique(MakeUnitsPattern);
        _make = (delegate* unmanaged<nint, nint, nint, nint, long>)game.Hooks.Hook(
            At, (nint)(delegate* unmanaged<nint, nint, nint, nint, long>)&Make, "the battle units' making");
        return "guests saved on the sprite sets ReMixed gave its own characters moved to the remaster's other ones ("
               + string.Join(", ", Guests.Select(g => $"0x{g.Old:X2} to 0x{g.Sprites:X2}")) + ")";
    }

    /// <summary>The roster (.data 0x11A7D10), from the guest lookup's first guest slot.</summary>
    internal static byte* FindRoster(GameImage image)
    {
        var at = image.FindUnique(GuestLookupPattern);
        return (byte*)GameImage.Rip(at + 16, 3, 7) - FirstGuestSlot * UnitTables.RosterSize;
    }

    [UnmanagedCallersOnly]
    private static long Make(nint records, nint a, nint b, nint c)
    {
        Span<byte> savedGuest = stackalloc byte[UnitTables.RosterSize];
        Span<byte> madeFromData = stackalloc byte[EntryUnits];
        Span<byte> savedGuests = stackalloc byte[GuestSlots * UnitTables.RosterSize];
        Span<byte> returned = stackalloc byte[EntryUnits];
        madeFromData.Clear();
        returned.Clear();
        var borrowed = new List<Borrowed>(GuestSlots);
        var guestCopied = false;
        Borrowed[] partyLent = [];
        var leader = LeaderRecord((byte*)records) >= 0 && _roster[0] == Algus && _roster[1] != 0xFF;
        try
        {
            // A save can go straight from an affected build into a battle before the world-map frame hook has had a
            // chance to repair it. In particular, remove 0.9.22's level-0 Rafa before Riovanes's gate setup; event
            // 281 now skips its Guest Departure pages when that repair leaves no record to display.
            RepairLoadedSideChapterRoster();
            var progress = _getVariable(StoryProgress);
            foreach (var (slot, guest) in Move(_roster, progress, Guests))
                if (_noted++ < 8)
                    _log.Info($"old guests: roster slot {slot} (name id 0x{guest.Name:X}) moved from sprite set "
                              + $"0x{guest.Old:X2} to 0x{guest.Sprites:X2} at story progress 0x{progress:X}");
            var scenario = _getVariable(ScenarioVar);
            GuestDeployment.Prepare(scenario, (byte*)records, _roster);
            if (leader)
            {
                var guest = _roster + FirstGuestSlot * UnitTables.RosterSize;
                new Span<byte>(guest, UnitTables.RosterSize).CopyTo(savedGuest);
                new Span<byte>(_roster, UnitTables.RosterSize).CopyTo(new Span<byte>(guest, UnitTables.RosterSize));
                guestCopied = true;
            }
            if (RemixedScenarios.Presets.ContainsKey(scenario))
            {
                var fromData = LoadFromRoster((byte*)records, _roster, madeFromData, borrowed, savedGuests);
                if ((fromData != 0 || borrowed.Count != 0) && _noted++ < 8)
                    _log.Info($"old guests: scenario 0x{scenario:X}: "
                              + string.Join(", ", borrowed.Select(x => $"roster slot {x.Slot} through guest slot {x.Guest}"))
                              + (borrowed.Count != 0 && fromData != 0 ? "; " : "")
                              + (fromData != 0 ? $"{fromData} unit(s) made from their battle data" : ""));
            }
            else
            {
                if (scenario is 0x1D7 or 0x1DA or 0x1DD or 0x1E2)
                {
                    // The stock colliery entries expect the tavern's guest. New Game+ can have Beowulf in the party
                    // instead, because the tavern suppresses a duplicate join. A missing record uses the entry's build.
                    var fromData = LoadFromRoster((byte*)records, _roster, madeFromData, borrowed, savedGuests, Beowulf);
                    if (borrowed.Count != 0)
                        _log.Info($"old guests: scenario 0x{scenario:X}: Beowulf loaded from party slot {borrowed[0].Slot}");
                    else if (fromData != 0)
                        _log.Info($"old guests: scenario 0x{scenario:X}: Beowulf loaded from battle data");
                }
                else
                {
                    LoadFromRoster((byte*)records, _roster, madeFromData, borrowed, savedGuests, lendOnly: true);
                    partyLent = borrowed.ToArray();
                    foreach (var lent in partyLent)
                        _log.Info($"old guests: scenario 0x{scenario:X}: battle unit record {lent.Record} (sprite set "
                                  + $"0x{lent.Sprites:X2}) has no guest; the party's in slot {lent.Slot} lent for the load");
                }
                foreach (var (k, slot, revived) in LoadReturningGuests((byte*)records, _roster, progress, returned,
                                                                      _inventory))
                {
                    var guest = _roster + slot * UnitTables.RosterSize;
                    _log.Info($"old guests: battle unit record {k} (name id 0x{*(int*)(guest + RosterName):X}) loaded from "
                              + $"guest slot {slot}, level {guest[RosterLevel]}, where the remaster would make her afresh, "
                              + "as ReMixed brings its guest back"
                              + (revived ? " (her record, which an earlier build's departure had freed, taken up again)" : ""));
                }
            }
        }
        catch (Exception e)
        {
            if (_noted++ < 8)
                _log.Error($"old guests: {e.Message}");
        }
        long result;
        try
        {
            result = _make(records, a, b, c);
        }
        finally
        {
            RestoreLoads((byte*)records, madeFromData);
            RestoreFlags((byte*)records, returned);
            ReturnBorrowed(_roster, _units, borrowed, savedGuests);
            SuppressLentJoins(_units, partyLent);
            if (guestCopied)
                savedGuest.CopyTo(new Span<byte>(_roster + FirstGuestSlot * UnitTables.RosterSize, UnitTables.RosterSize));
        }
        if (leader && RelinkLeader(_units, FirstGuestSlot) && _noted++ < 8)
            _log.Info("old guests: the Argath campaign's Algus loaded from roster slot 0 as its player leader");
        return result;
    }

    /// <summary>
    /// The entry <paramref name="records"/> that load a unit from the roster, readied for the remaster's guest-slot lookup
    /// (see the class's remarks): a unique character outside the guest slots is copied into a free one
    /// (<paramref name="borrowed"/>, the slot's bytes kept in <paramref name="saved"/>), a generic, a monster or anyone not
    /// in the roster has the flag cleared (<paramref name="changed"/>). How many are made from data. With
    /// <paramref name="lendOnly"/> (the remaster's own scenes) only the lending is done and every other record is left
    /// as it is.
    /// </summary>
    internal static int LoadFromRoster(byte* records, byte* roster, Span<byte> changed, List<Borrowed> borrowed,
                                       Span<byte> saved, byte onlySprites = 0, bool lendOnly = false)
    {
        changed.Clear();
        borrowed.Clear();
        if (records == null || roster == null || changed.Length < EntryUnits
            || saved.Length < GuestSlots * UnitTables.RosterSize)
            return 0;
        var fromData = 0;
        for (var k = 0; k < EntryUnits; k++)
        {
            var record = records + k * EntryUnitSize;
            if (record[0] == 0 || (onlySprites != 0 && record[0] != onlySprites)
                || (record[EntryFlags] & LoadsRoster) == 0 || InGuestSlot(roster, record[0]))
                continue;
            var slot = record[0] is >= 0x80 and <= Monster ? -1 : UniqueSlot(roster, record[0]);
            var guest = slot >= 0 ? FreeGuestSlot(roster, borrowed) : -1;
            if (guest >= 0)
            {
                var into = roster + guest * UnitTables.RosterSize;
                var at = (guest - FirstGuestSlot) * UnitTables.RosterSize;
                new Span<byte>(into, UnitTables.RosterSize).CopyTo(saved[at..]);
                new Span<byte>(roster + slot * UnitTables.RosterSize, UnitTables.RosterSize)
                    .CopyTo(new Span<byte>(into, UnitTables.RosterSize));
                borrowed.Add(new Borrowed(k, guest, slot, record[0]));
                continue;
            }
            if (lendOnly)
                continue;
            record[EntryFlags] &= unchecked((byte)~LoadsRoster);
            changed[k] = 1;
            fromData++;
        }
        return fromData;
    }

    /// <summary>A guest ReMixed keeps where the remaster sends her away and makes her afresh on her return: her party
    /// sprite set and name id (the return's battle data has both), the name id the remaster gives her as a guest, and
    /// the story progress from her departure until her return is past.</summary>
    internal readonly record struct Returning(byte Sprites, int Name, int GuestName, int From, int Until);

    /// <summary>The story progress from which Agrias has rejoined at Bariaus Valley (its end, event 179, has her join
    /// and then sets it; its battle is at 0x1B, from event 174).</summary>
    internal const int AgriasRejoined = 0x1C;

    /// <summary>Agrias leaves at Lionel (event 158 sets 0x16) and returns at Bariaus Valley (entry 0x19D, level 12, at
    /// 0x1B; event 179 sets 0x1C after her join); Mustadio leaves at Goug (event 165 sets 0x18) and is made a guest again in its battle (entry
    /// 0x19B, on his party sprite set 0x16), who joins for good at 0x19C (event 170 sets 0x19). Rafa isn't one: Riovanes
    /// Castle Gate still sends her away (<see cref="DismissByName.GuestOnly"/>).</summary>
    internal static readonly Returning[] ReturningGuests =
    [
        new(Agrias, Agrias, OldAgrias, GuestAgriasUntil, AgriasRejoined),
        new(Mustadio, Mustadio, OldMustadio, 0x18, 0x19),
    ];

    /// <summary>
    /// The entry <paramref name="records"/> of a returning guest's battle (<see cref="ReturningGuests"/>, in her window of
    /// story progress), made to load her from her guest slot instead of afresh from data: a unit of the player's team
    /// made from data that joins after the event (+1 &amp; 0x10, not 0x08) on her party sprite set and name id, while a
    /// guest slot holds her (under either name id) and the party hasn't her. Her record takes the data's sprite set (and
    /// its job, where hers is her old sprite set's own) and her party name id; the record gets the load flag, and a
    /// joiner that saves its formation (she'll be a guest again: Mustadio at 0x19B) loses its join flag, as she's in a
    /// guest slot already. The remaster's own guest load (0x2766C8) then makes the unit from her record, and its battle
    /// end writes her back to her guest slot or, joining, moves her into the party and drops the guest record (as
    /// Beowulf at the Gollund colliery's end, entry 0x1D3). <paramref name="saved"/> keeps each changed record's flags
    /// for <see cref="RestoreFlags"/>.
    /// <para>A save an earlier build made past the departure has no guest: its DismissUnit freed her place (+1 0xFF), which
    /// leaves the rest of her record as it was until another unit takes the place (a player's save between Goug and
    /// Bariaus Valley, 2026-11-30: her level-20 record intact in guest place 52). With no guest and no party copy of her,
    /// a freed guest place still holding her (<see cref="Leftover"/>) is taken up again, the highest level first; the
    /// gear DismissUnit put in the inventory goes back on her (one each, where the inventory still has it), and any the
    /// inventory hasn't any more comes off. Otherwise she's made from data as before.</para>
    /// Returns each: the record, the guest slot, whether a freed record was taken up.
    /// </summary>
    internal static List<(int Record, int Slot, bool Revived)> LoadReturningGuests(byte* records, byte* roster,
                                                                                  int progress, Span<byte> saved,
                                                                                  byte* inventory = null)
    {
        var loaded = new List<(int, int, bool)>();
        saved.Clear();
        if (records == null || roster == null || saved.Length < EntryUnits)
            return loaded;
        for (var k = 0; k < EntryUnits; k++)
        {
            var record = records + k * EntryUnitSize;
            var flags = record[EntryFlags];
            if (record[0] == 0 || (flags & LoadsRoster) != 0 || (flags & RosterGuard.JoinsFlag) == 0
                || (record[EntryTeam] & EntryTeamBits) != 0)
                continue;
            int sprites = record[0], name = record[EntryName];
            var match = Array.FindIndex(ReturningGuests, g => g.Name == name && g.Sprites == sprites
                                                              && progress >= g.From && progress < g.Until);
            if (match < 0)
                continue;
            var returning = ReturningGuests[match];
            int guest = -1, party = -1;
            for (var slot = 0; slot < FirstGuestSlot + GuestSlots; slot++)
            {
                var unit = roster + slot * UnitTables.RosterSize;
                var its = *(int*)(unit + RosterName);
                if (unit[1] == 0xFF || (its != returning.Name && its != returning.GuestName))
                    continue;
                if (slot < FirstGuestSlot)
                    party = party < 0 ? slot : party;
                else
                    guest = guest < 0 ? slot : guest;
            }
            var revived = false;
            if (guest < 0 && party < 0)
            {
                for (var slot = FirstGuestSlot; slot < FirstGuestSlot + GuestSlots; slot++)
                {
                    var unit = roster + slot * UnitTables.RosterSize;
                    if (Leftover(unit, returning)
                        && (guest < 0 || unit[RosterLevel] > roster[guest * UnitTables.RosterSize + RosterLevel]))
                        guest = slot;
                }
                if (guest >= 0)
                {
                    Revive(roster + guest * UnitTables.RosterSize, guest, inventory);
                    revived = true;
                }
            }
            if (guest < 0 || party >= 0)
                continue;
            var her = roster + guest * UnitTables.RosterSize;
            if (her[0] != record[0])
            {
                if (her[RosterJob] == her[0])
                    her[RosterJob] = record[EntryJob];
                her[0] = record[0];
            }
            *(int*)(her + RosterName) = returning.Name;
            saved[k] = flags;
            record[EntryFlags] = (byte)(flags | LoadsRoster);
            if ((flags & RosterGuard.SavesFormation) != 0)
                record[EntryFlags] &= unchecked((byte)~RosterGuard.JoinsFlag);
            loaded.Add((k, guest, revived));
        }
        return loaded;
    }

    /// <summary>Whether a freed roster place still holds the returning guest's record as her departure left it: her name
    /// id (party or guest), her sprite set or her old one, a job of hers, and a level a unit can have.</summary>
    internal static bool Leftover(byte* unit, Returning returning)
    {
        if (unit[1] != 0xFF)
            return false;
        var name = *(int*)(unit + RosterName);
        var mine = (int sprites) => sprites == returning.Sprites || sprites == returning.GuestName;
        return (name == returning.Name || name == returning.GuestName) && mine(unit[0]) && mine(unit[RosterJob])
               && unit[RosterLevel] is >= 1 and <= 99;
    }

    /// <summary>A freed record taken up again in roster place <paramref name="slot"/>: in use, and each piece of its gear
    /// taken back out of the inventory, where its dismissal put it, or off her where the inventory has none.</summary>
    internal static void Revive(byte* unit, int slot, byte* inventory)
    {
        unit[1] = (byte)slot;
        for (var k = 0; k < EquipmentSlots; k++)
        {
            var at = (ushort*)(unit + Equipment + 2 * k);
            var item = *at;
            if (item is 0 or 0xFF)
                continue;
            if (inventory != null && item < Items && inventory[item] > 0)
                inventory[item]--;
            else
                *at = 0xFF;
        }
    }

    /// <summary>Put back the entry flags <see cref="LoadReturningGuests"/> changed (0 in <paramref name="saved"/>: not
    /// changed; a joiner's flags never are).</summary>
    internal static void RestoreFlags(byte* records, ReadOnlySpan<byte> saved)
    {
        if (records == null)
            return;
        for (var k = 0; k < Math.Min(EntryUnits, saved.Length); k++)
            if (saved[k] != 0)
                records[k * EntryUnitSize + EntryFlags] = saved[k];
    }

    /// <summary>Whether a guest slot holds a unit of sprite set <paramref name="sprites"/> (what the lookup finds).</summary>
    internal static bool InGuestSlot(byte* roster, byte sprites)
    {
        for (var slot = FirstGuestSlot; slot < FirstGuestSlot + GuestSlots; slot++)
        {
            var guest = roster + slot * UnitTables.RosterSize;
            if (guest[1] != 0xFF && guest[0] == sprites)
                return true;
        }
        return false;
    }

    /// <summary>The party's roster slot (under the guest slots) of the unique character of sprite set
    /// <paramref name="sprites"/>, or -1.</summary>
    internal static int UniqueSlot(byte* roster, byte sprites)
    {
        for (var slot = 0; slot < RosterSlots; slot++)
        {
            var unit = roster + slot * UnitTables.RosterSize;
            if (unit[1] != 0xFF && unit[0] == sprites)
                return slot;
        }
        return -1;
    }

    /// <summary>An empty guest slot not yet lent, or -1.</summary>
    internal static int FreeGuestSlot(byte* roster, List<Borrowed> borrowed)
    {
        for (var slot = FirstGuestSlot; slot < FirstGuestSlot + GuestSlots; slot++)
            if (roster[slot * UnitTables.RosterSize + 1] == 0xFF && borrowed.All(b => b.Guest != slot))
                return slot;
        return -1;
    }

    /// <summary>After the making: each unit made from a lent guest slot written back to its own roster slot (+2), and
    /// the guest slots as they were.</summary>
    internal static void ReturnBorrowed(byte* roster, byte* units, List<Borrowed> borrowed, ReadOnlySpan<byte> saved)
    {
        foreach (var lent in borrowed)
        {
            for (var k = 0; units != null && k < Battle.UnitCount; k++)
            {
                var unit = units + k * Battle.UnitSize;
                if (unit[0] == lent.Sprites && unit[2] == lent.Guest)
                    unit[2] = (byte)lent.Slot;
            }
            saved.Slice((lent.Guest - FirstGuestSlot) * UnitTables.RosterSize, UnitTables.RosterSize)
                .CopyTo(new Span<byte>(roster + lent.Guest * UnitTables.RosterSize, UnitTables.RosterSize));
        }
        borrowed.Clear();
    }

    /// <summary>A party member loaded in place of a missing guest (<paramref name="lent"/>, already linked back to
    /// the party slot) belongs to the roster already. The entry's join and save flags (the frog scene's guest join,
    /// event 170's join for good) must not write a second copy of the character there.</summary>
    internal static void SuppressLentJoins(byte* units, ReadOnlySpan<Borrowed> lent)
    {
        for (var k = 0; units != null && k < Battle.UnitCount; k++)
        {
            var unit = units + k * Battle.UnitSize;
            foreach (var one in lent)
                if (unit[0] == one.Sprites && unit[2] == one.Slot)
                    unit[6] &= unchecked((byte)~(RosterGuard.JoinsFlag | RosterGuard.SavesFormation));
        }
    }

    /// <summary>Put back entry load bits temporarily cleared by <see cref="LoadFromRoster"/>.</summary>
    internal static void RestoreLoads(byte* records, ReadOnlySpan<byte> changed)
    {
        if (records == null)
            return;
        for (var k = 0; k < Math.Min(EntryUnits, changed.Length); k++)
            if (changed[k] != 0)
                records[k * EntryUnitSize + EntryFlags] |= LoadsRoster;
    }

    /// <summary>The index of the one entry record that asks for player-team Algus from the roster; -1 otherwise.</summary>
    internal static int LeaderRecord(byte* records)
    {
        if (records == null)
            return -1;
        for (var k = 0; k < EntryUnits; k++)
        {
            var record = records + k * EntryUnitSize;
            if (record[0] == Algus && (record[EntryFlags] & LoadsRoster) != 0
                                    && (record[EntryTeam] & PlayerControl) != 0)
                return k;
        }
        return -1;
    }

    /// <summary>The made player Algus linked through the temporary guest slot is linked to roster slot 0 instead.</summary>
    internal static bool RelinkLeader(byte* units, int temporarySlot)
    {
        if (units == null)
            return false;
        for (var k = 0; k < Battle.UnitCount; k++)
        {
            var unit = units + k * Battle.UnitSize;
            if (unit[1] == 0xFF || unit[0] != Algus || unit[2] != temporarySlot
                                || (unit[Battle.UnitTeam] & 0x38) != PlayerControl)
                continue;
            unit[2] = 0;
            return true;
        }
        return false;
    }

    /// <summary>Repair records already saved by builds before 0.9.5: Lorne's PS1 Bard job, the three Lionsguard
    /// recruits' 1-A party-state bit (which the remaster displays as an errand), and Agrias on the sprite set now used
    /// by Ashley. Ashley's distinct name id (0x42) keeps her record out of the Agrias conversion. And by builds before
    /// 0.9.18: Elias's join bit (<see cref="EliasJoinBit"/>), shown as an errand too. And by 0.9.22: the empty Rafa
    /// its frog scene joined (<see cref="OldRafa"/>).</summary>
    internal static int RepairSideChapterRoster(byte* roster)
    {
        if (roster == null)
            return 0;
        var repaired = 0;
        for (var slot = 0; slot < UnitTables.RosterSlots; slot++)
        {
            var record = roster + slot * UnitTables.RosterSize;
            if (record[1] == 0xFF)
                continue;
            var name = *(int*)(record + RosterName);
            var changed = false;
            if (name == Lorne && record[RosterJob] == Ps1Bard)
            {
                record[RosterJob] = RemasterBard;
                changed = true;
            }
            if (name is Lavian or Alicia or Whitney && (record[RosterErrand] & SideChapterParty) != 0)
            {
                record[RosterErrand] &= unchecked((byte)~SideChapterParty);
                changed = true;
            }
            if (name == Elias && (record[RosterErrand] & EliasJoinBit) != 0)
            {
                record[RosterErrand] &= unchecked((byte)~EliasJoinBit);
                changed = true;
            }
            if (slot >= FirstGuestSlot && slot < FirstGuestSlot + GuestSlots && record[0] is OldRafa or Rafa
                && record[RosterLevel] == 0)
            {
                record[1] = 0xFF;
                repaired++;
                continue;
            }
            if (record[0] == OldAgrias && name is Agrias or OldAgrias)
            {
                record[0] = Agrias;
                if (record[RosterJob] == OldAgrias)
                    record[RosterJob] = Agrias;
                changed = true;
            }
            repaired += changed ? 1 : 0;
        }
        return repaired;
    }

    /// <summary>Repair the roster after a save has actually reached the world map. At install time the roster still
    /// belongs to the title screen, so doing this only from <see cref="Install"/> misses every loaded save.</summary>
    internal static void RepairLoadedSideChapterRoster()
    {
        var repaired = RepairSideChapterRoster(_roster);
        if (repaired != 0)
            _log.Info($"old guests: repaired {repaired} roster record(s) from an earlier build");
        if (_getVariable == null)
            return; // at install: the title screen's roster, no save's variables yet
        var progress = _getVariable(StoryProgress);
        var gone = DismissDepartedPerformers(_roster, _inventory, progress);
        if (gone != 0)
            _log.Info($"old guests: dismissed {gone} of Bryn and Lorne, who left at 1-A's river camp (an earlier build missed them)");
        if (GuestSideChapterAgrias(_roster, progress) is >= 0 and var slot)
            _log.Info($"old guests: 1-A's Agrias made chapter 2's guest in place of the second Agrias an earlier build "
                      + $"made (roster slot {slot} to guest slot)");
        foreach (var (from, to, guest) in RepairLeftoverGuests(_roster, _inventory, progress, Guests))
            _log.Info(to >= 0
                ? $"old guests: the guest (name id 0x{guest.Name:X}) an earlier build left in guest slot {from} past her "
                  + $"departure (story progress 0x{guest.Until:X}) moved into party slot {to}, as her rejoin would have"
                : $"old guests: the guest (name id 0x{guest.Name:X}) an earlier build left in guest slot {from} past her "
                  + "departure dismissed: the party has her already");
        if (RepairWhitneyAsRamza(_roster, _inventory, progress, _getVariable(SideChapterFlag) != 0) is { Whitney: >= 0 } whitneyFix)
            _log.Info($"old guests: Whitney, left in the party after 1-A by an earlier build, dismissed from roster slot "
                      + $"{whitneyFix.Whitney}" + (whitneyFix.Ramza > 0 ? $"; Ramza back in slot 0 from slot {whitneyFix.Ramza}" : ""));
    }

    /// <summary>Side chapter 1-A running (the mod's mark, ReMixed's flag 0x2EC), and chapter 2's first story progress.</summary>
    internal const int SideChapterFlag = 0x2EC, ChapterTwoOpening = 0xF;

    /// <summary>
    /// A save past 1-A's end (chapter 2's opening on, 1-A not running) that still has Whitney: an earlier build's, with a
    /// New Game+ party (a tester on 0.9.45: "Whitney is stuck as the substitute Ramza"). 1-A's start left that party's
    /// Agrias aside, so Whitney joined into Ramza's empty slot 0 (<see cref="SideChapterRoster"/>); 1-A's end (0x0FC)
    /// then swapped Ramza back with Agrias instead, and its dismissal of Whitney, as the remaster's DismissUnit looks from
    /// slot 1, left her in slot 0. Whitney never stays past 0x0FC, so she goes now as DismissUnit would (her equipment to
    /// the inventory), Ramza (sprite set 1-3) back into slot 0 first if she's there, not away. Returns her slot (−1:
    /// none) and the slot Ramza came from (0: not moved).
    /// </summary>
    internal static (int Whitney, int Ramza) RepairWhitneyAsRamza(byte* roster, byte* inventory, int progress, bool sideChapter)
    {
        if (roster == null || sideChapter || progress < ChapterTwoOpening)
            return (-1, 0);
        var whitney = -1;
        for (var slot = 0; slot < UnitTables.RosterSlots && whitney < 0; slot++)
        {
            var record = roster + slot * UnitTables.RosterSize;
            if (record[1] != 0xFF && *(int*)(record + RosterName) == Whitney)
                whitney = slot;
        }
        if (whitney < 0)
            return (-1, 0);
        var ramza = 0;
        if (whitney == 0)
        {
            for (var slot = 1; slot < UnitTables.RosterSlots && ramza == 0; slot++)
            {
                var record = roster + slot * UnitTables.RosterSize;
                if (record[1] != 0xFF && record[0] is >= 1 and <= 3)
                    ramza = slot;
            }
            if (ramza == 0)
                return (-1, 0); // no Ramza to put back: leave it
            var first = roster;
            var other = roster + ramza * UnitTables.RosterSize;
            for (var k = 0; k < UnitTables.RosterSize; k++)
                if (k != 1)
                    (first[k], other[k]) = (other[k], first[k]);
            first[RosterErrand] &= unchecked((byte)~SideChapterRoster.Away);
            whitney = ramza;
        }
        var her = roster + whitney * UnitTables.RosterSize;
        for (var k = 0; k < EquipmentSlots && inventory != null; k++)
        {
            var item = *(ushort*)(her + Equipment + 2 * k);
            if (item is not 0 and not 0xFF && item < Items && inventory[item] < MaxOwned)
                inventory[item]++;
        }
        her[1] = 0xFF;
        return (whitney, ramza);
    }

    /// <summary>Chapter 2's guest Agrias, from its opening (progress 0xF, event 117) until Lionel's event 158 (progress
    /// 0x16), which in the builds that left two Agrias took one of them out (it sends nobody away now: she stays a guest
    /// until <see cref="AgriasRejoined"/>).</summary>
    internal const int GuestAgriasFrom = 0xF, GuestAgriasUntil = 0x16;

    /// <summary>
    /// A save made with a build before 0.9.43 after side chapter 1-A has two Agrias in chapter 2: 1-A's (name id 0x1E)
    /// in a party slot, where 0x11A put her (ReMixed's guest slot 18 was the remaster's party slot 18), and the guest
    /// the remaster's opening made (name id 0x34, its guest Agrias's) in a guest slot. ReMixed has 1-A's as the guest
    /// (tools/build_mod.py SIDE_CHAPTER_A_GUEST), so she takes the guest's slot, her levels and gear with her, and her
    /// party slot is emptied; the opening's guest and the gear it came with go. Only while Agrias is a guest. Returns
    /// the party slot she came from, or -1.
    /// </summary>
    internal static int GuestSideChapterAgrias(byte* roster, int progress)
    {
        if (roster == null || progress is < GuestAgriasFrom or >= GuestAgriasUntil)
            return -1;
        int guest = -1, party = -1;
        for (var slot = 1; slot < FirstGuestSlot + GuestSlots; slot++)
        {
            var record = roster + slot * UnitTables.RosterSize;
            if (record[1] == 0xFF || record[0] != Agrias)
                continue;
            var name = *(int*)(record + RosterName);
            if (slot >= FirstGuestSlot && name == OldAgrias && guest < 0)
                guest = slot;
            else if (slot < FirstGuestSlot && name == Agrias && party < 0)
                party = slot;
        }
        if (guest < 0 || party < 0)
            return -1;
        var into = roster + guest * UnitTables.RosterSize;
        var from = roster + party * UnitTables.RosterSize;
        var number = into[1];
        new Span<byte>(from, UnitTables.RosterSize).CopyTo(new Span<byte>(into, UnitTables.RosterSize));
        into[1] = number;
        from[1] = 0xFF;
        return party;
    }

    /// <summary>
    /// A guest still in a guest slot past the story point where the remaster's event sends her away (a guest of
    /// <paramref name="guests"/>, on its new sprite set with the guest's own name id: Agrias's 0x34 past Lionel, progress
    /// 0x16; Rafa's 0x19 past 0x29), which builds before 0.9.56 could leave: their DismissUnit there took the first unit
    /// of the sprite set from slot 1, a party member before the guest (<see cref="DismissByName.GuestOnly"/>), and the
    /// rejoin after (refused while any slot has the sprite set) then kept the guest. A player on an earlier build's save
    /// after side chapter 1-A (2026-11-29): Lionel took 1-A's levelled Agrias, and the guest stayed one for good after
    /// Bariaus Valley. She joins the party as the rejoin would have had her (the first free slot from 1, under her
    /// party name id, 0x1E or 0x29), her levels and gear with her; if the party has her already, the guest goes as
    /// DismissUnit would (her equipment to the inventory). The remaster's own scenarios that lend a party member to a
    /// guest slot (0x21F-0x241) lend one under her party name, which this leaves alone. Returns each: the guest slot, the
    /// party slot (−1: dismissed), the guest.
    /// </summary>
    internal static List<(int From, int To, Guest Guest)> RepairLeftoverGuests(byte* roster, byte* inventory, int progress,
                                                                                Guest[] guests)
    {
        var repaired = new List<(int, int, Guest)>();
        if (roster == null)
            return repaired;
        for (var slot = FirstGuestSlot; slot < FirstGuestSlot + GuestSlots; slot++)
        {
            var record = roster + slot * UnitTables.RosterSize;
            if (record[1] == 0xFF)
                continue;
            var name = *(int*)(record + RosterName);
            var match = Array.FindIndex(guests, g => record[0] == g.Sprites && name == g.Name && progress >= g.Until);
            if (match < 0)
                continue;
            var guest = guests[match];
            var party = RosterGuard.Character(name);
            int free = -1, has = -1;
            for (var other = 0; other < FirstGuestSlot; other++)
            {
                var unit = roster + other * UnitTables.RosterSize;
                if (unit[1] == 0xFF)
                    free = free < 0 && other > 0 ? other : free;
                else if (RosterGuard.Character(*(int*)(unit + RosterName)) == party && has < 0)
                    has = other;
            }
            if (has >= 0)
            {
                for (var k = 0; k < EquipmentSlots && inventory != null; k++)
                {
                    var item = *(ushort*)(record + Equipment + 2 * k);
                    if (item is not 0 and not 0xFF && item < Items && inventory[item] < MaxOwned)
                        inventory[item]++;
                }
                record[1] = 0xFF;
                repaired.Add((slot, -1, guest));
                continue;
            }
            if (free < 0)
                continue; // a full party: she stays where she is
            var into = roster + free * UnitTables.RosterSize;
            new Span<byte>(record, UnitTables.RosterSize).CopyTo(new Span<byte>(into, UnitTables.RosterSize));
            into[1] = (byte)free;
            *(int*)(into + RosterName) = party;
            record[1] = 0xFF;
            repaired.Add((slot, free, guest));
        }
        return repaired;
    }

    /// <summary>
    /// Bryn and Lorne still in the roster past 1-A's river camp (<see cref="PerformersGone"/>) dismissed as DismissUnit
    /// does (the remaster's, in its event runner from 0x23D579): their equipment back to the inventory (an item under
    /// 0x105, up to 99 owned) and the slot emptied. Returns how many.
    /// </summary>
    internal static int DismissDepartedPerformers(byte* roster, byte* inventory, int progress)
    {
        if (roster == null || progress < PerformersGone)
            return 0;
        var gone = 0;
        for (var slot = 1; slot < UnitTables.RosterSlots; slot++)
        {
            var record = roster + slot * UnitTables.RosterSize;
            if (record[1] == 0xFF || *(int*)(record + RosterName) is not (Bryn or Lorne))
                continue;
            for (var k = 0; k < EquipmentSlots && inventory != null; k++)
            {
                var item = *(ushort*)(record + Equipment + 2 * k);
                if (item is not 0 and not 0xFF && item < Items && inventory[item] < MaxOwned)
                    inventory[item]++;
            }
            record[1] = 0xFF;
            gone++;
        }
        return gone;
    }

    /// <summary>The guest slots of <paramref name="roster"/> that hold one of <paramref name="guests"/> on its old
    /// sprite set while the story is before its point, moved (sprite set, and job where it's the old slot's own).
    /// Returns the slots moved.</summary>
    internal static List<(int Slot, Guest Guest)> Move(byte* roster, int progress, Guest[] guests)
    {
        var moved = new List<(int, Guest)>();
        for (var slot = FirstGuestSlot; slot < FirstGuestSlot + GuestSlots; slot++)
        {
            var record = roster + slot * UnitTables.RosterSize;
            if (record[1] == 0xFF)
                continue;
            foreach (var guest in guests)
            {
                if (record[0] != guest.Old || *(int*)(record + RosterName) != guest.Name || progress >= guest.Until)
                    continue;
                record[0] = guest.Sprites;
                if (record[RosterJob] == guest.Old)
                    record[RosterJob] = guest.Job;
                moved.Add((slot, guest));
                break;
            }
        }
        return moved;
    }
}
