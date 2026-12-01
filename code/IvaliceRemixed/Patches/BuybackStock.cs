using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace IvaliceRemixed.Patches;

/// <summary>Broken equipment in the Poachers' Den's Process list. The remaster's 96 carcass counts fill their part of
/// the save, so gear has a separate count per item, stored beside the save under the hash of its complete slot.</summary>
internal static unsafe class BuybackStock
{
    internal const int FirstGearKey = 0x100, SaveBytes = 0x9CE4;
    private const int Full = 99, RowBytes = 0x30;
    private static readonly byte[] Stock = new byte[TakenEquipment.Items];
    private static Game _game = null!;
    private static string? _directory;
    private static byte* _manualSlots, _currentSlot;
    private static delegate* unmanaged<nint, void> _build;
    private static delegate* unmanaged<nint, nint, byte*, nint> _append;
    private static delegate* unmanaged<nint, int, int, void> _store;
    private static delegate* unmanaged<nint, int, void> _saveManual;
    private static delegate* unmanaged<nint, int, nint> _saveAuto;
    private static delegate* unmanaged<nint, void> _loadManual, _loadAuto;
    private static delegate* unmanaged<void> _newGame;
    private static int _failed;

    internal static bool Available { get; private set; }

    public static void Install(Game game)
    {
        _game = game;
        var image = game.Image;
        // Check all sites before installing any hook. These offsets are from the enhanced exe documented in
        // docs/REMASTER.md; the signatures reject another build before writing to it.
        var build = Site(image, 0x1AFFC4, "48 8B C4 48 89 58 08 48 89 70 10 48 89 78 18");
        var store = Site(image, 0x0D6FB0, "40 53 48 83 EC 30 4C 63 DA 48 8D 1D");
        var saveManual = Site(image, 0x183DD4, "48 89 5C 24 08 48 89 6C 24 10 57 48 83 EC 20");
        var saveAuto = Site(image, 0x217EF8, "48 8B C4 48 89 58 08 48 89 70 10 48 89 78 18");
        var loadManual = Site(image, 0x2CF768, "48 89 5C 24 08 57 48 83 EC 30 BA 01 00 00 00");
        var loadAuto = Site(image, 0x2D03D8, "48 83 EC 28 33 D2 E8");
        var newGame = Site(image, 0x2CEEE8, "48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 40");
        var append = Site(image, 0x066164, "48 89 5C 24 18 55 56 57 41 54");
        _manualSlots = (byte*)(image.ImageStart + 0x2C8B970);
        _currentSlot = (byte*)(image.ImageStart + 0x2E80450);
        _directory = Options.Settings.FilePath is { } path
            ? Path.Combine(Path.GetDirectoryName(path)!, "Buyback") : null;
        _append = (delegate* unmanaged<nint, nint, byte*, nint>)append;
        _build = (delegate* unmanaged<nint, void>)game.Hooks.Hook(
            build, (nint)(delegate* unmanaged<nint, void>)&Build, "the Poachers' Den's list");
        _store = (delegate* unmanaged<nint, int, int, void>)game.Hooks.Hook(
            store, (nint)(delegate* unmanaged<nint, int, int, void>)&Store, "the Poachers' Den's stock");
        _saveManual = (delegate* unmanaged<nint, int, void>)game.Hooks.Hook(
            saveManual, (nint)(delegate* unmanaged<nint, int, void>)&SaveManual, "saving a slot's buyback stock");
        _saveAuto = (delegate* unmanaged<nint, int, nint>)game.Hooks.Hook(
            saveAuto, (nint)(delegate* unmanaged<nint, int, nint>)&SaveAuto, "saving an autosave's buyback stock");
        _loadManual = (delegate* unmanaged<nint, void>)game.Hooks.Hook(
            loadManual, (nint)(delegate* unmanaged<nint, void>)&LoadManual, "loading a slot's buyback stock");
        _loadAuto = (delegate* unmanaged<nint, void>)game.Hooks.Hook(
            loadAuto, (nint)(delegate* unmanaged<nint, void>)&LoadAuto, "loading an autosave's buyback stock");
        _newGame = (delegate* unmanaged<void>)game.Hooks.Hook(
            newGame, (nint)(delegate* unmanaged<void>)&NewGame, "clearing buyback stock for a new game");
        Available = true;
    }

    private static nint Site(GameImage image, int rva, string prefix)
    {
        var at = image.ImageStart + rva;
        var bytes = Convert.FromHexString(prefix.Replace(" ", ""));
        if (!new ReadOnlySpan<byte>((void*)at, bytes.Length).SequenceEqual(bytes))
            throw new InvalidDataException($"buyback: the enhanced exe's 0x{rva:X} isn't the expected code");
        return at;
    }

    internal static int Count(int item) => (uint)item < Stock.Length ? Stock[item] : 0;

    internal static int Add(int item, int amount)
    {
        if ((uint)(item - 1) >= TakenEquipment.Items - 1 || amount == 0)
            return 0;
        var before = Stock[item];
        Stock[item] = (byte)Math.Clamp(before + amount, 0, Full);
        _game?.Log.Info($"buyback: item 0x{item:X3}, stock {before} -> {Stock[item]}");
        return Stock[item] - before;
    }

    internal static void Clear() => Array.Clear(Stock);

    [UnmanagedCallersOnly]
    private static void Build(nint screen)
    {
        _build(screen);
        try
        {
            var vector = screen + 0x88;
            var row = stackalloc byte[RowBytes];
            for (var item = 1; item < Stock.Length; item++)
            {
                var count = Stock[item];
                if (count == 0)
                    continue;
                var data = _game.Routines.GetItem((uint)item);
                if (data == null)
                    continue;
                new Span<byte>(row, RowBytes).Clear();
                *(int*)(row + 0) = item;
                var begin = *(nint*)(screen + 0x90);
                var end = *(nint*)(screen + 0x98);
                *(int*)(row + 8) = checked((int)((end - begin) / RowBytes));
                var owned = TakenEquipment.Owned(item);
                *(int*)(row + 0xC) = Math.Max(owned - TakenEquipment.Inventory[item], 0);
                *(int*)(row + 0x10) = owned;
                *(int*)(row + 0x18) = FirstGearKey + item;
                *(int*)(row + 0x1C) = count;
                var price = Math.Max(1, (int)*(ushort*)(data + 8));
                *(int*)(row + 0x20) = price;
                *(int*)(row + 0x24) = price / 2;
                *(long*)(row + 0x28) = 0x100000001;
                if (end == *(nint*)(screen + 0xA0))
                    _append(vector, end, row);
                else
                {
                    new ReadOnlySpan<byte>(row, RowBytes).CopyTo(new Span<byte>((void*)end, RowBytes));
                    *(nint*)(screen + 0x98) = end + RowBytes;
                }
            }
        }
        catch (Exception e) { Failed("building the list", e); }
    }

    [UnmanagedCallersOnly]
    private static void Store(nint manager, int key, int delta)
    {
        if ((uint)(key - FirstGearKey - 1) < TakenEquipment.Items - 1)
        {
            try { Add(key - FirstGearKey, delta); }
            catch (Exception e) { Failed("changing stock", e); }
            return;
        }
        _store(manager, key, delta);
    }

    [UnmanagedCallersOnly]
    private static void SaveManual(nint screen, int phase)
    {
        _saveManual(screen, phase);
        if (phase != 0) return;
        try
        {
            var slot = *(int*)(screen + 0xE4);
            if ((uint)slot < 50)
                Save(_manualSlots + slot * SaveBytes);
        }
        catch (Exception e) { Failed("saving manual stock", e); }
    }

    [UnmanagedCallersOnly]
    private static nint SaveAuto(nint target, int kind)
    {
        var result = _saveAuto(target, kind);
        if (kind == 0)
            try { Save(_currentSlot); }
            catch (Exception e) { Failed("saving autosave stock", e); }
        return result;
    }

    [UnmanagedCallersOnly]
    private static void LoadManual(nint argument)
    {
        _loadManual(argument);
        try { Load(_currentSlot); }
        catch (Exception e) { Failed("loading manual stock", e); }
    }

    [UnmanagedCallersOnly]
    private static void LoadAuto(nint argument)
    {
        _loadAuto(argument);
        try { Load(_currentSlot); }
        catch (Exception e) { Failed("loading autosave stock", e); }
    }

    [UnmanagedCallersOnly]
    private static void NewGame()
    {
        _newGame();
        Clear();
    }

    private static string? FileFor(byte* slot)
    {
        if (_directory == null || slot[0] != 'S' || slot[1] != 'C')
            return null;
        var hash = SHA256.HashData(new ReadOnlySpan<byte>(slot, SaveBytes));
        return Path.Combine(_directory, Convert.ToHexString(hash) + ".bin");
    }

    private static void Save(byte* slot)
    {
        var file = FileFor(slot);
        if (file == null) return;
        Directory.CreateDirectory(_directory!);
        var data = new byte[4 + Stock.Length];
        "IRB1"u8.CopyTo(data);
        Stock.CopyTo(data, 4);
        var temp = file + ".tmp";
        File.WriteAllBytes(temp, data);
        File.Move(temp, file, true);
        _game.Log.Info($"buyback: saved {Stock.Sum(v => v)} item(s) for a game save");
    }

    private static void Load(byte* slot)
    {
        Clear();
        var file = FileFor(slot);
        if (file == null || !File.Exists(file)) return;
        var data = File.ReadAllBytes(file);
        if (data.Length != 4 + Stock.Length || !data.AsSpan(0, 4).SequenceEqual("IRB1"u8))
            throw new InvalidDataException("buyback stock file has an unknown format");
        data.AsSpan(4).CopyTo(Stock);
        for (var item = 0; item < Stock.Length; item++)
            Stock[item] = Math.Min(Stock[item], (byte)Full);
        _game.Log.Info($"buyback: loaded {Stock.Sum(v => v)} item(s) for a game save");
    }

    private static void Failed(string operation, Exception e)
    {
        if (Interlocked.Increment(ref _failed) <= 3)
            _game.Log.Error($"buyback: {operation} failed: {e}");
    }
}
