namespace IvaliceRemixed.Patches;

/// <summary>
/// A unit sprite drawn larger, as ReMixed draws its Big Chocobo at Mandalia (Koco, battle id 0x86, in Luso's scene and
/// battle). Installed with <see cref="RemixedScenarios"/>.
/// </summary>
/// <remarks>
/// <para>The PS1: each unit sprite's frame is a header and its pieces (7 bytes each: x, y, w, h, u, v, flags), the
/// header's +8 and +10 a width and a height scale in 4.12 fixed point (0x1000 for 1). ReMixed's event 0x0EA walks the
/// sprite list (0x80098A54) for unit 0x86's sprite and writes the high bytes of its header (sprite +0x31C) as 0x14 and
/// 0x18: 1.25 wide, 1.5 tall (seen in the PS1's RAM in that battle, 2026-11-28: every other sprite 0x1000 and 0x1000).
/// In the port that walk finds nothing (those PS1 addresses read 0).</para>
/// <para>The remaster: the same header is the sprite's +0x420 (0x420 + 8 the scales, still 0x1000), but its draw setup
/// (0x260CF0, which lays each piece's corners out from the sprite's anchor and puts them through the 3D transform)
/// never reads them, so nothing was drawn larger (setting them live changed nothing; a read watch saw none). Here the
/// draw setup's four piece loads (0x260F9C: x and y into eax and edx, w and h into r8d and ecx; r9 the header) jump to
/// a stub that, for a header inside the 16 unit sprites, scales x and w by the width scale and y and h by the height
/// scale, as the PS1 does. The scale is the header's own, or the one <see cref="Table"/> gives the unit's battle id
/// (+0x191 of the battle unit at the sprite's +0x148) in the running scenario. The texture coordinates are read from
/// the piece again further on, so only the size changes.</para>
/// <para>The sprite's +0x148 isn't always one of the battle units: at Mandalia's battle start a sprite's held something
/// else, and reading its battle id through it crashed the game (2026-11-28). So the stub reads it only when it is a
/// battle unit (as <see cref="UnitPresets"/> checks), and counts and keeps any other value for the harness.</para>
/// </remarks>
internal static unsafe class SpriteScale
{
    /// <summary>The draw setup's piece loads (movsx eax, [r11]; movsx edx, [r11+1]; movzx r8d, [r11+2]; movzx ecx,
    /// [r11+3]), then test si, si.</summary>
    internal const string PieceLoadsPattern = "41 0F BE 03 41 0F BE 53 01 45 0F B6 43 02 41 0F B6 4B 03 66 85 F6";
    internal const int PieceLoadsSize = 19, Entries = 4, EntrySize = 8, StubSize = 512, TableAt = StubSize - Entries * EntrySize,
        CountersAt = TableAt - 32, UnitsAt = CountersAt - 8;
    internal const int Sprites = 16, SpriteSize = 0x548, HeaderAt = 0x420, UnitAt = 0x148, BattleIdAt = 0x191;
    private const ushort None = 0xFFFF;

    /// <summary>ReMixed's sized units: the port's scenarios (build_mod.py LUSO_AT_MANDALIA's 0x7B for 0x0EA's scene,
    /// BATTLE_SPLITS' 0x34D for its battle), the battle id, and the width and height scales (4.12).</summary>
    internal static readonly (int[] Scenarios, int BattleId, ushort Width, ushort Height)[] Sized =
    [
        ([0x7B, 0x34D], 0x86, 0x1400, 0x1800),
    ];

    /// <summary>For the offline check: the site, the stub and its table.</summary>
    internal static nint At { get; private set; }
    internal static nint Stub { get; private set; }
    /// <summary>The first unit sprite, as the stub's range check has it (the sprite maker's lea).</summary>
    internal static nint SpritesStart { get; private set; }
    private static ushort* _table;

    public static string Install(Game game)
    {
        var site = game.Image.FindUnique(PieceLoadsPattern);
        var pool = game.Image.FindUnique(Autopilot.SpritePoolPattern);
        var sprites = game.Image.ImageStart + *(int*)(pool + Autopilot.SpritePoolAt);
        SpritesStart = sprites;
        var stub = GameImage.AllocateCodeNear(site, StubSize);
        WriteStub(stub, site + PieceLoadsSize, sprites, (nint)game.TurnCode.Units);
        var jump = new byte[PieceLoadsSize];
        Array.Fill(jump, (byte)0x90);
        jump[0] = 0xE9;
        BitConverter.GetBytes(checked((int)((nint)stub - (site + 5)))).CopyTo(jump, 1);
        GameImage.WriteCode(site, jump);
        (At, Stub) = (site, (nint)stub);
        _table = (ushort*)(stub + TableAt);
        return $"unit sprites drawn at their frames' scale ({Sized.Length} of ReMixed's sized units)";
    }

    /// <summary>For the harness: how many pieces the stub has seen of unit sprites, of sized units, and of sprites whose
    /// +0x148 was set but not a battle unit (with the last such value).</summary>
    internal static (long Sprites, long Sized, long Odd, long LastOdd) Counts =>
        Stub == 0 ? (0, 0, 0, 0) : (*(long*)(Stub + CountersAt), *(long*)(Stub + CountersAt + 8),
            *(long*)(Stub + CountersAt + 16), *(long*)(Stub + CountersAt + 24));

    /// <summary>For the harness: <paramref name="scale"/> for both axes of the running scenario's sized units.</summary>
    internal static void Force(int scenario, ushort scale)
    {
        if (_table == null)
            return;
        var k = 0;
        foreach (var (scenarios, id, _, _) in Sized)
            if (k < Entries && Array.IndexOf(scenarios, scenario) >= 0)
                SetEntry(_table, k++, (ushort)id, scale, scale);
    }

    /// <summary>At each scenario's setup: the sized units of <paramref name="scenario"/> into the table.</summary>
    internal static void ForScenario(int scenario)
    {
        if (_table == null)
            return;
        var k = 0;
        foreach (var (scenarios, id, width, height) in Sized)
        {
            if (k == Entries || Array.IndexOf(scenarios, scenario) < 0)
                continue;
            SetEntry(_table, k++, (ushort)id, width, height);
        }
        for (; k < Entries; k++)
            SetEntry(_table, k, None, 0x1000, 0x1000);
    }

    internal static void SetEntry(ushort* table, int k, ushort id, ushort width, ushort height)
    {
        table[k * 4] = id;
        table[k * 4 + 1] = width;
        table[k * 4 + 2] = height;
        table[k * 4 + 3] = 0;
    }

    /// <summary>The stub at <paramref name="stub"/> (its table at <see cref="TableAt"/>, all entries empty), going on
    /// at <paramref name="back"/>; <paramref name="sprites"/> the first unit sprite, <paramref name="units"/> the first
    /// battle unit.</summary>
    internal static void WriteStub(byte* stub, nint back, nint sprites, nint units)
    {
        if ((Battle.UnitSize & (Battle.UnitSize - 1)) != 0)
            throw new InvalidOperationException("the sprite scale stub's unit check needs a power-of-two unit size");
        var c = new List<byte>();
        void Rip(int place) // the rel32 of an instruction whose disp32 is the last 4 bytes written: to stub + place
        {
            var end = c.Count;
            BitConverter.GetBytes(checked(place - end)).CopyTo(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(c)[(end - 4)..]);
        }
        c.AddRange([0x41, 0x0F, 0xBE, 0x03]);                       // movsx eax, byte [r11] (x)
        c.AddRange([0x41, 0x0F, 0xBE, 0x53, 0x01]);                 // movsx edx, byte [r11+1] (y)
        c.AddRange([0x45, 0x0F, 0xB6, 0x43, 0x02]);                 // movzx r8d, byte [r11+2] (w)
        c.AddRange([0x41, 0x0F, 0xB6, 0x4B, 0x03]);                 // movzx ecx, byte [r11+3] (h)
        c.AddRange([0x41, 0x52, 0x41, 0x54, 0x41, 0x55]);           // push r10; push r12; push r13
        // A unit sprite's header? r9 in [sprites + HeaderAt, sprites + Sprites * SpriteSize).
        c.AddRange([0x49, 0xBD]); c.AddRange(BitConverter.GetBytes((long)(sprites + HeaderAt)));                // mov r13, low
        c.AddRange([0x4D, 0x39, 0xE9]);                             // cmp r9, r13
        c.AddRange([0x0F, 0x82, 0, 0, 0, 0]); var outLow = c.Count; // jb done
        c.AddRange([0x49, 0xBD]); c.AddRange(BitConverter.GetBytes((long)(sprites + Sprites * SpriteSize)));     // mov r13, high
        c.AddRange([0x4D, 0x39, 0xE9]);                             // cmp r9, r13
        c.AddRange([0x0F, 0x83, 0, 0, 0, 0]); var outHigh = c.Count; // jae done
        c.AddRange([0xF0, 0x48, 0xFF, 0x05, 0, 0, 0, 0]); Rip(CountersAt);      // lock inc qword [unit sprites seen]
        c.AddRange([0x45, 0x0F, 0xB7, 0x51, 0x08]);                 // movzx r10d, word [r9+8] (the header's width scale)
        c.AddRange([0x45, 0x0F, 0xB7, 0x61, 0x0A]);                 // movzx r12d, word [r9+10] (its height scale)
        c.AddRange([0x4D, 0x8B, 0xA9]); c.AddRange(BitConverter.GetBytes(UnitAt - HeaderAt)); // mov r13, [r9 - 0x2D8] (the unit)
        c.AddRange([0x4D, 0x85, 0xED]);                             // test r13, r13
        c.AddRange([0x0F, 0x84, 0, 0, 0, 0]); var noUnit = c.Count; // jz apply
        // One of the battle units? (r13 - units) below UnitCount * UnitSize and a multiple of UnitSize.
        c.AddRange([0x4C, 0x2B, 0x2D, 0, 0, 0, 0]); Rip(UnitsAt);    // sub r13, [units]
        c.AddRange([0x49, 0x81, 0xFD]); c.AddRange(BitConverter.GetBytes(Battle.UnitCount * Battle.UnitSize)); // cmp r13, size
        c.AddRange([0x0F, 0x83, 0, 0, 0, 0]); var oddHigh = c.Count; // jae odd
        c.AddRange([0x41, 0xF7, 0xC5]); c.AddRange(BitConverter.GetBytes(Battle.UnitSize - 1)); // test r13d, UnitSize - 1
        c.AddRange([0x0F, 0x85, 0, 0, 0, 0]); var oddAlign = c.Count; // jnz odd
        c.AddRange([0x4C, 0x03, 0x2D, 0, 0, 0, 0]); Rip(UnitsAt);    // add r13, [units]
        c.AddRange([0x45, 0x0F, 0xB6, 0xAD]); c.AddRange(BitConverter.GetBytes(BattleIdAt)); // movzx r13d, byte [r13+0x191] (the battle id)
        var found = new List<int>();
        for (var k = 0; k < Entries; k++)
        {
            var entry = TableAt + k * EntrySize;
            c.AddRange([0x66, 0x44, 0x3B, 0x2D, 0, 0, 0, 0]); Rip(entry);         // cmp r13w, [entry]
            c.AddRange([0x75, 0x1A]);                                           // jne next (8 + 8 + 8 + 2 bytes on)
            c.AddRange([0xF0, 0x48, 0xFF, 0x05, 0, 0, 0, 0]); Rip(CountersAt + 8); // lock inc qword [sized units seen]
            c.AddRange([0x44, 0x0F, 0xB7, 0x15, 0, 0, 0, 0]); Rip(entry + 2);     // movzx r10d, word [entry+2]
            c.AddRange([0x44, 0x0F, 0xB7, 0x25, 0, 0, 0, 0]); Rip(entry + 4);     // movzx r12d, word [entry+4]
            c.AddRange([0xEB, 0]); found.Add(c.Count);                          // jmp apply
        }
        var apply = c.Count;
        c.AddRange([0x41, 0x81, 0xFA, 0x00, 0x10, 0, 0]);           // cmp r10d, 0x1000
        c.AddRange([0x74, 0x14]);                                   // je height (3 + 2 + 4 + 3 + 4 + 4 bytes on)
        c.AddRange([0x45, 0x85, 0xD2]);                             // test r10d, r10d
        c.AddRange([0x74, 0x0F]);                                   // jz height (4 + 3 + 4 + 4)
        c.AddRange([0x41, 0x0F, 0xAF, 0xC2]);                       // imul eax, r10d
        c.AddRange([0xC1, 0xF8, 0x0C]);                             // sar eax, 12
        c.AddRange([0x45, 0x0F, 0xAF, 0xC2]);                       // imul r8d, r10d
        c.AddRange([0x41, 0xC1, 0xF8, 0x0C]);                       // sar r8d, 12
        c.AddRange([0x41, 0x81, 0xFC, 0x00, 0x10, 0, 0]);           // height: cmp r12d, 0x1000
        c.AddRange([0x74, 0x13]);                                   // je done (3 + 2 + 4 + 3 + 4 + 3 bytes on)
        c.AddRange([0x45, 0x85, 0xE4]);                             // test r12d, r12d
        c.AddRange([0x74, 0x0E]);                                   // jz done (4 + 3 + 4 + 3)
        c.AddRange([0x41, 0x0F, 0xAF, 0xD4]);                       // imul edx, r12d
        c.AddRange([0xC1, 0xFA, 0x0C]);                             // sar edx, 12
        c.AddRange([0x41, 0x0F, 0xAF, 0xCC]);                       // imul ecx, r12d
        c.AddRange([0xC1, 0xF9, 0x0C]);                             // sar ecx, 12
        var done = c.Count;
        c.AddRange([0x41, 0x5D, 0x41, 0x5C, 0x41, 0x5A]);           // pop r13; pop r12; pop r10
        c.AddRange([0xFF, 0x25, 0, 0, 0, 0]);                       // jmp [rip+0] → back
        c.AddRange(BitConverter.GetBytes((long)back));
        var odd = c.Count; // not a battle unit: kept and counted, then the header's own scale
        c.AddRange([0x4C, 0x03, 0x2D, 0, 0, 0, 0]); Rip(UnitsAt);    // add r13, [units] (the value again)
        c.AddRange([0x4C, 0x89, 0x2D, 0, 0, 0, 0]); Rip(CountersAt + 24); // mov [last odd], r13
        c.AddRange([0xF0, 0x48, 0xFF, 0x05, 0, 0, 0, 0]); Rip(CountersAt + 16); // lock inc qword [odd]
        c.AddRange([0xE9, 0, 0, 0, 0]); var oddBack = c.Count;      // jmp apply
        var span = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(c);
        BitConverter.GetBytes(odd - oddHigh).CopyTo(span[(oddHigh - 4)..]);
        BitConverter.GetBytes(odd - oddAlign).CopyTo(span[(oddAlign - 4)..]);
        BitConverter.GetBytes(apply - oddBack).CopyTo(span[(oddBack - 4)..]);
        BitConverter.GetBytes(done - outLow).CopyTo(span[(outLow - 4)..]);
        BitConverter.GetBytes(done - outHigh).CopyTo(span[(outHigh - 4)..]);
        BitConverter.GetBytes(apply - noUnit).CopyTo(span[(noUnit - 4)..]);
        foreach (var at in found)
            c[at - 1] = unchecked((byte)checked((sbyte)(apply - at)));
        if (c.Count > UnitsAt)
            throw new InvalidOperationException("the sprite scale stub is too big");
        c.ToArray().CopyTo(new Span<byte>(stub, c.Count));
        *(long*)(stub + UnitsAt) = units;
        new Span<byte>(stub + CountersAt, 32).Clear();
        for (var k = 0; k < Entries; k++)
            SetEntry((ushort*)(stub + TableAt), k, None, 0x1000, 0x1000);
    }
}
