namespace IvaliceRemixed.Patches;

/// <summary>
/// Side chapter 1-A's own units carried into a New Game+ as the last game left them, as any other story character is
/// (the user, 2026-12-04: "these 'disposable' characters should be treated like any other special character and sync
/// up between playthroughs ... retain their job progression and levels"). ReMixed has them join afresh: Alicia, Lavian
/// and Whitney at 1-A's start (0x0EC, Lv 1), Bryn and Lorne in Lesalia (0x0ED, Lv 1), Valmafra and Elias at 0x0F3
/// (Lv 5 and 4), and its own New Game+ has none of them join. Most of them leave the roster before a game ends (Bryn
/// and Lorne at the river camp, Elias at 0x118, Whitney at 1-A's end; Valmafra is a guest, whose slots a New Game+
/// doesn't copy), so the remaster's New Game+, which copies the roster's 50 party slots, had none of them to give back.
/// <para>The last record seen of each (<see cref="Kept"/>) is taken as each of ReMixed's events loads, which is before
/// any of theirs dismisses one, and as the game saves; it's kept in a file beside the save (<see cref="SaveFiles"/>),
/// read back with the save, and kept through a New Game+'s reset (a new game's clears it). After each of 1-A's joins
/// (the build's SIDE_CHAPTER_A_CARRY, routine <see cref="SideChapterRoster.CarryRoutine"/>), in a New Game+ only, a
/// joined unit behind the kept record (level, then EXP) takes it: levels, jobs, JP, abilities, stats, Brave and Faith.
/// It keeps its own slot, errand byte and the equipment it joined with (what the last game's unit wore went to the
/// inventory as it left, and the inventory carries). A unit the party already has from the last game (Alicia and
/// Lavian stay in it after 1-A) is ahead of or level with what was kept of it, and stays as it is.</para>
/// </summary>
internal static unsafe class SideChapterCarry
{
    internal const int Valmafra = 0x21;
    /// <summary>1-A's own units, by roster name id, and their names for the log.</summary>
    internal static readonly (int Id, string Name)[] Units =
    [
        (OldGuests.Alicia, "Alicia"), (OldGuests.Lavian, "Lavian"), (OldGuests.Whitney, "Whitney"),
        (OldGuests.Bryn, "Bryn"), (OldGuests.Lorne, "Lorne"), (Valmafra, "Valmafra"), (OldGuests.Elias, "Elias"),
    ];
    private const int Size = UnitTables.RosterSize;
    private static ReadOnlySpan<byte> Magic => "IR1A"u8;
    /// <summary>The game's pointer to the save buffer the title's New Game+ starts from (NewGamePlusCarry's 0xD407A0).</summary>
    private const int TitleBuffer = 0xD407A0;

    /// <summary>The last record seen of each of <see cref="Units"/>, by name id.</summary>
    internal static readonly Dictionary<int, byte[]> Kept = [];

    private static Game _game = null!;
    private static byte* _roster;
    private static nint _titleBuffer;
    private static string? _directory;

    internal static void Install(Game game, byte* roster)
    {
        _game = game;
        _roster = roster;
        _titleBuffer = game.Image.ImageStart + TitleBuffer;
        _directory = SaveFiles.Folder("SideChapterUnits");
        SaveFiles.Install(game);
        SaveFiles.Saved += slot =>
        {
            Take(_roster);
            Save((byte*)slot);
        };
        SaveFiles.Loaded += slot => Load((byte*)slot, "a save");
        SaveFiles.FreshGame += Fresh;
    }

    internal static string NameOf(int id) => Units.FirstOrDefault(u => u.Id == id).Name ?? $"0x{id:X}";
    private static bool IsUnit(int id) => Units.Any(u => u.Id == id);
    private static bool Away(byte* record) => (record[OldGuests.RosterErrand] & SideChapterRoster.Away) != 0;

    /// <summary>As one of ReMixed's events loads: the roster's 1-A units taken (<see cref="Take"/>).</summary>
    internal static void Snapshot(int number)
    {
        if (_roster == null)
            return;
        try
        {
            if (Take(_roster) > 0)
                _game.Log.Info($"1-A carry: kept as event {number} loads: {Summary()}");
        }
        catch (Exception e) { _game.Log.Error($"1-A carry: taking the units failed: {e.Message}"); }
    }

    /// <summary>Each of 1-A's units the roster has (one not set aside first) kept as it is now. Returns how many
    /// changed.</summary>
    internal static int Take(byte* roster)
    {
        var changed = 0;
        foreach (var (id, _) in Units)
        {
            byte* found = null;
            for (var slot = 0; slot < UnitTables.RosterSlots; slot++)
            {
                var record = roster + slot * Size;
                if (record[1] == 0xFF || *(int*)(record + OldGuests.RosterName) != id)
                    continue;
                if (found == null || Away(found) && !Away(record))
                    found = record;
            }
            if (found == null)
                continue;
            var now = new ReadOnlySpan<byte>(found, Size);
            if (Kept.TryGetValue(id, out var kept) && now.SequenceEqual(kept))
                continue;
            Kept[id] = now.ToArray();
            changed++;
        }
        return changed;
    }

    /// <summary>After a join in a New Game+: each of 1-A's units in the roster (not set aside) behind what was kept of
    /// it takes the kept record, but for its slot, errand byte and equipment. Returns each one: slot, name, the level
    /// it joined at and the kept one.</summary>
    internal static List<(int Slot, string Name, int From, int To)> Restore(byte* roster)
    {
        var restored = new List<(int, string, int, int)>();
        if (roster == null)
            return restored;
        for (var slot = 0; slot < UnitTables.RosterSlots; slot++)
        {
            var record = roster + slot * Size;
            if (record[1] == 0xFF || Away(record))
                continue;
            var id = *(int*)(record + OldGuests.RosterName);
            if (!IsUnit(id) || !Kept.TryGetValue(id, out var kept) || !Behind(record, kept))
                continue;
            int from = record[OldGuests.RosterLevel];
            var own = new byte[Size];
            new ReadOnlySpan<byte>(record, Size).CopyTo(own);
            kept.CopyTo(new Span<byte>(record, Size));
            record[1] = own[1];
            record[OldGuests.RosterErrand] = own[OldGuests.RosterErrand];
            own.AsSpan(OldGuests.Equipment, OldGuests.EquipmentSlots * 2)
               .CopyTo(new Span<byte>(record + OldGuests.Equipment, OldGuests.EquipmentSlots * 2));
            restored.Add((slot, NameOf(id), from, record[OldGuests.RosterLevel]));
        }
        return restored;
    }

    /// <summary>Whether a roster record is behind a kept one: a lower level, or the same with less EXP.</summary>
    internal static bool Behind(byte* record, byte[] kept) =>
        (record[OldGuests.RosterLevel], record[SideChapterRoster.RosterExp])
            .CompareTo((kept[OldGuests.RosterLevel], kept[SideChapterRoster.RosterExp])) < 0;

    /// <summary>The kept records as a file's bytes: "IR1A", a count, then each name id (4 bytes) and record.</summary>
    internal static byte[] Serialize()
    {
        var data = new byte[Magic.Length + 4 + Kept.Count * (4 + Size)];
        Magic.CopyTo(data);
        BitConverter.TryWriteBytes(data.AsSpan(Magic.Length), Kept.Count);
        var at = Magic.Length + 4;
        foreach (var (id, record) in Kept.OrderBy(k => k.Key))
        {
            BitConverter.TryWriteBytes(data.AsSpan(at), id);
            record.CopyTo(data, at + 4);
            at += 4 + Size;
        }
        return data;
    }

    /// <summary>A file's bytes back into <see cref="Kept"/> (cleared first); false for a file of another form.</summary>
    internal static bool Deserialize(byte[] data)
    {
        Kept.Clear();
        if (data.Length < Magic.Length + 4 || !data.AsSpan(0, Magic.Length).SequenceEqual(Magic))
            return false;
        var count = BitConverter.ToInt32(data, Magic.Length);
        if (count < 0 || data.Length != Magic.Length + 4 + count * (4 + Size))
            return false;
        for (var k = 0; k < count; k++)
        {
            var at = Magic.Length + 4 + k * (4 + Size);
            var id = BitConverter.ToInt32(data, at);
            if (IsUnit(id))
                Kept[id] = data.AsSpan(at + 4, Size).ToArray();
        }
        return true;
    }

    private static string Summary() =>
        Kept.Count == 0 ? "none" : string.Join(", ", Kept.OrderBy(k => k.Key).Select(k => $"{NameOf(k.Key)} Lv {k.Value[OldGuests.RosterLevel]}"));

    private static void Save(byte* slot)
    {
        var file = SaveFiles.FileFor(slot, _directory);
        if (file == null)
            return;
        if (Kept.Count == 0)
        {
            if (File.Exists(file))
                File.Delete(file);
        }
        else
        {
            Directory.CreateDirectory(_directory!);
            var temp = file + ".tmp";
            File.WriteAllBytes(temp, Serialize());
            File.Move(temp, file, true);
        }
        _game.Log.Info($"1-A carry: kept for a game save: {Summary()}");
    }

    /// <summary>The units kept for a save, or none; false when the save has no file.</summary>
    private static bool Load(byte* slot, string what)
    {
        var file = SaveFiles.FileFor(slot, _directory);
        if (file == null || !File.Exists(file))
        {
            Kept.Clear();
            _game.Log.Info($"1-A carry: none kept for {what}");
            return false;
        }
        if (!Deserialize(File.ReadAllBytes(file)))
            _game.Log.Error($"1-A carry: {file} has an unknown form; nothing kept");
        _game.Log.Info($"1-A carry: kept for {what}: {Summary()}");
        return true;
    }

    /// <summary>A new game (0) starts with none kept; a New Game+ (2) keeps them: those of the cleared save it starts
    /// from, read from the title's save buffer when it holds one, else those the game had.</summary>
    private static void Fresh(int mode)
    {
        if (mode != 2)
        {
            if (Kept.Count != 0)
                _game.Log.Info($"1-A carry: a new game (mode {mode}) keeps none of {Summary()}");
            Kept.Clear();
            return;
        }
        var buffer = *(byte**)_titleBuffer;
        if (buffer != null && SaveFiles.FileFor(buffer, _directory) is { } file && File.Exists(file))
        {
            Load(buffer, "the New Game+'s cleared save");
            return;
        }
        _game.Log.Info($"1-A carry: a New Game+ keeps the game's: {Summary()}");
    }
}
