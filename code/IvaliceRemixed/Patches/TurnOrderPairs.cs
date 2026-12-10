using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace IvaliceRemixed.Patches;

/// <summary>
/// The turn order shows both actions of a pair (<see cref="TwoSpells"/>: Two Spells, Two Shots): the second, which waits
/// in the mod's slot, gets a row of its own, and while the second is chosen its preview shows the first as well.
/// Installed with <see cref="JumpPreview"/>, whose hook on the turn order's list (0x2333E8) calls
/// <see cref="BeginBuild"/> and <see cref="EndBuild"/>.
/// </summary>
/// <remarks>
/// <para>The list (0x30FFC4, 0x28 entries of 4 bytes, sorted by the key at +2) has a charge entry for each unit with a
/// pending action: +0 the unit's index | 0x40, with 0x20 for Jump or 0x80 for an ability from 0x100, +1 the ability's low
/// byte, the key its CT × 0x100 plus any wait (0x310490, which puts an entry after those with the same key or less).
/// The game knows one charge a unit; a slot's charge lands max(slot CT − charge CT, 1) ticks after the unit's own
/// (<see cref="TwoSpells.Tick"/> takes the slot over at the countdown after the first fires), so its entry goes there,
/// as the game would put it.</para>
/// <para>A preview (an ability list's, or <see cref="JumpPreview"/>'s) runs 0x30FE60, which queues the action while
/// simulating, builds the list and finds the previewed row (0x30E2F0 at 0x30FF36, which <see cref="Row"/> takes over:
/// the list is built, the unit holds the simulated action, and the row it returns is the one highlighted). Between a
/// pair's two actions the simulated second replaces the first in the list; here the first (its record taken before the
/// build) goes back in, and when the second keeps the record (it finishes earlier or with the first, as
/// <see cref="TwoSpells.AfterQueue"/> sorts them) the second's row moves to its own tick. A simulated unit's slot is
/// left out: a new action empties it.</para>
/// </remarks>
internal static unsafe class TurnOrderPairs
{
    internal const int Entries = 0x28, EntrySize = 4, Charge = 0x40, JumpFlag = 0x20, High = 0x80, IndexMask = 0x1F;
    private const int RecordSize = 20, UnitRecord = 0x1A0, UnitCharge = 0x18D, Empty = 0xFF, Tick = 0x100;

    private static Game _game = null!;
    private static delegate* unmanaged<uint, int, byte*, int, ulong> _row; // 0x30E2F0
    private static bool _building, _done;
    private static int _acting = -1;            // the acting unit at the build, in a pair
    private static readonly byte[] First = new byte[RecordSize];
    private static int _firstCt = Empty;
    private static int _failed;

    internal static nint RowCallAt { get; private set; }

    /// <summary>Takes over the preview's row (the call at <paramref name="simulate"/> + 0xD6, 0x30FE60's to 0x30E2F0).</summary>
    public static void Install(Game game, nint simulate)
    {
        _game = game;
        // mov r8, rbp; call 0x30E2F0; movzx ebx, al
        var call = simulate + 0xD6;
        if (!new ReadOnlySpan<byte>((void*)(call - 3), 4).SequenceEqual(new byte[] { 0x4C, 0x8B, 0xC5, 0xE8 })
            || !new ReadOnlySpan<byte>((void*)(call + 5), 3).SequenceEqual(new byte[] { 0x0F, 0xB6, 0xD8 }))
            throw new InvalidDataException("the turn order's preview row isn't the code this DLL expects");
        _row = (delegate* unmanaged<uint, int, byte*, int, ulong>)GameImage.Rip(call, 1, 5);
        var stub = GameImage.AllocateCodeNear(call, 32);
        var code = new List<byte>();
        TwoSpells.AbsoluteJump(code, (nint)(delegate* unmanaged<uint, int, byte*, int, ulong>)&Row);
        code.ToArray().CopyTo(new Span<byte>(stub, 32));
        TwoSpells.WriteCall(call, (nint)stub);
        RowCallAt = call;
    }

    /// <summary>The turn order's list is about to be built: a pair's first action taken from the acting unit.</summary>
    internal static void BeginBuild(int acting, byte* units)
    {
        _building = true;
        _done = false;
        _acting = -1;
        _firstCt = Empty;
        if (!TwoSpells.Turns || (uint)acting >= Battle.UnitCount || TwoSpells.PairOf(acting) == 0)
            return;
        var unit = units + acting * Battle.UnitSize;
        _acting = acting;
        _firstCt = unit[UnitCharge];
        new ReadOnlySpan<byte>(unit + UnitRecord, RecordSize).CopyTo(First);
    }

    /// <summary>The list is built: the slots' rows, unless a preview's row (<see cref="Row"/>) already put them in.</summary>
    internal static void EndBuild(byte* list, byte* units)
    {
        try
        {
            if (_building && !_done && TwoSpells.Turns)
                AddSlots(list, units, -1);
        }
        catch (Exception e)
        {
            Failed("the second actions' rows", e);
        }
        _building = false;
        _done = false;
    }

    [UnmanagedCallersOnly]
    private static ulong Row(uint unit, int ct, byte* list, int flag)
    {
        try
        {
            if (_building && !_done && TwoSpells.Turns)
            {
                _done = true;
                var units = _game.TurnCode.Units;
                AddSlots(list, units, (int)unit);
                ct = AddFirst(list, units, (int)unit, ct);
            }
        }
        catch (Exception e)
        {
            Failed("the preview's rows", e);
        }
        return _row(unit, ct, list, flag);
    }

    /// <summary>
    /// A row for each unit's slot, after its own charge's; <paramref name="skip"/>'s is left out (a simulated action
    /// empties it). Once the first has fired (+0x18D is 0xFF, no row of its own) the slot waits for the next countdown
    /// to take the charge over (<see cref="TwoSpells.Tick"/>), which lands it as a charge of the slot's CT would: its
    /// row goes there, unless the unit isn't Charging any more (the countdown empties the slot then).
    /// </summary>
    internal static void AddSlots(byte* list, byte* units, int skip)
    {
        for (var index = 0; index < Battle.UnitCount; index++)
        {
            var slotCt = TwoSpells.SlotCtOf(index);
            if (index == skip || slotCt == Empty)
                continue;
            var unit = units + index * Battle.UnitSize;
            if (unit[1] == Empty)
                continue;
            int ct = unit[UnitCharge], key;
            if (ct == Empty)
            {
                if ((unit[Battle.UnitStatuses] & TwoSpells.Charging) == 0)
                    continue;
                key = Math.Max(slotCt, 1) * Tick;
            }
            else
            {
                var at = Find(list, index);
                if (at < 0)
                    continue;
                key = KeyAt(list, at) + Math.Max(slotCt - ct, 1) * Tick;
            }
            fixed (byte* slot = TwoSpells.SlotRecordOf(index))
                Insert(list, index, slot, key);
        }
    }

    /// <summary>
    /// A preview of a pair's second: the first back in (its CT <c>a</c>, the second's <paramref name="ct"/> <c>b</c>),
    /// and the second's row moved when it keeps the record. Returns the CT to find the second's row by.
    /// </summary>
    internal static int AddFirst(byte* list, byte* units, int index, int ct)
    {
        if (index != _acting || _firstCt is 0 or >= Empty || (uint)index >= Battle.UnitCount)
            return ct;
        var unit = units + index * Battle.UnitSize;
        if (!TwoSpells.OpensPair(unit, *(ushort*)(unit + UnitRecord + 2), First[2] | First[3] << 8))
            return ct;
        var at = Find(list, index);
        if (at < 0)
            return ct;
        var key = KeyAt(list, at);
        int a = _firstCt, b = ct;
        if (b == a)
        {
            // Both on the same tick: the first keeps the record and the second lands a tick later.
            var entry = *(uint*)(list + at * EntrySize);
            Remove(list, at);
            InsertRaw(list, (entry & 0xFFFF) | (uint)Math.Min(key + Tick, 0xFFFF) << 16);
        }
        fixed (byte* record = First)
            Insert(list, index, record, key + (a - b) * Tick);
        return b == a ? ct + 1 : ct;
    }

    /// <summary>The row of unit <paramref name="index"/>'s first charge, or -1.</summary>
    internal static int Find(byte* list, int index)
    {
        for (var at = 0; at < Entries; at++)
        {
            var flags = list[at * EntrySize];
            if (flags != 0xFF && (flags & Charge) != 0 && (flags & IndexMask) == index)
                return at;
        }
        return -1;
    }

    internal static int KeyAt(byte* list, int at) => *(ushort*)(list + at * EntrySize + 2);

    /// <summary>The entry 0x310490 would make for <paramref name="record"/> (+1 the skillset, +2 the ability) of unit <paramref name="index"/>.</summary>
    internal static uint EntryFor(int index, byte* record, int key)
    {
        int flags = index | Charge, low = 0;
        var ability = *(ushort*)(record + 2);
        if (record[1] == JumpPreview.Skillset)
            flags |= JumpFlag;
        else
        {
            low = ability & 0xFF;
            if (ability > 0xFF)
                flags |= High;
        }
        return (uint)(flags | low << 8 | Math.Clamp(key, 0, 0xFFFF) << 16);
    }

    internal static void Insert(byte* list, int index, byte* record, int key) => InsertRaw(list, EntryFor(index, record, key));

    /// <summary>As 0x310490: after every entry with the same key or less; the last falls off a full list.</summary>
    internal static void InsertRaw(byte* list, uint entry)
    {
        var key = (ushort)(entry >> 16);
        var at = 0;
        while (at < Entries && KeyAt(list, at) <= key)
            at++;
        if (at >= Entries)
            return;
        var entries = (uint*)list;
        for (var k = Entries - 1; k > at; k--)
            entries[k] = entries[k - 1];
        entries[at] = entry;
    }

    internal static void Remove(byte* list, int at)
    {
        var entries = (uint*)list;
        for (var k = at; k < Entries - 1; k++)
            entries[k] = entries[k + 1];
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Failed(string what, Exception e)
    {
        if (Interlocked.Increment(ref _failed) <= 3)
            _game.Log.Error($"turn order pairs: {what} failed: {e}");
    }
}
