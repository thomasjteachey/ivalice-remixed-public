using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace IvaliceRemixed.Patches;

/// <summary>Broken equipment in the Poachers' Den's separate Buyback list. The remaster's 96 carcass counts fill their part of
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
    private static delegate* unmanaged<nint, int, int*, void> _topFrame;
    private static delegate* unmanaged<nint, nint, int, int, void> _notify;
    private static delegate* unmanaged<nint, int, void> _sell;
    private static delegate* unmanaged<int, nint> _uiText;
    private static delegate* unmanaged<nint, nint, nint, void> _monsterIcon;
    private static delegate* unmanaged<nint, nint, nint, void> _rowRender;
    private static delegate* unmanaged<nint, nint, void> _poachDetail;
    private static delegate* unmanaged<nint, nint, void> _equipDetail;
    private static delegate* unmanaged<nint, nint*, int, byte, void> _equipmentIcon;
    private static delegate* unmanaged<nint, nint, void> _string;
    private static delegate* unmanaged<nint, nint, nint> _findWrapper;
    private static delegate* unmanaged<nint, nint, nint> _findNode;
    private static delegate* unmanaged<nint, int, int, void> _setImageSize;
    private static delegate* unmanaged<int, int> _getVariable;
    private static delegate* unmanaged<int, uint, byte, void> _setVariable;
    private static delegate* unmanaged<int, int, nint> _poachItem;
    private static delegate* unmanaged<nint, nint, byte*, nint> _append;
    private static delegate* unmanaged<nint, int, int, void> _store;
    private static delegate* unmanaged<nint, int, void> _saveManual;
    private static delegate* unmanaged<nint, int, nint> _saveAuto;
    private static delegate* unmanaged<nint, void> _loadManual, _loadAuto;
    private static delegate* unmanaged<void> _newGame;
    private static int _failed;
    private static bool _buybackView;
    private static readonly Dictionary<int, int> Texts = [];

    internal static bool Available { get; private set; }

    public static void Install(Game game)
    {
        _game = game;
        var image = game.Image;
        // Check all sites before installing any hook. These offsets are from the enhanced exe documented in
        // docs/REMASTER.md; the signatures reject another build before writing to it.
        var build = Site(image, 0x1AFFC4, "48 8B C4 48 89 58 08 48 89 70 10 48 89 78 18");
        var topFrame = Site(image, 0x1B0A7C, "48 89 5C 24 10 55 56 57 48 83 EC 50");
        var notify = Site(image, 0x1AEEF0, "48 89 5C 24 10 55 56 57 41 54 41 55");
        var poachItem = Site(image, 0x3DBC74, "40 53 48 83 EC 20 8B DA 8B D1");
        var store = Site(image, 0x0D6FB0, "40 53 48 83 EC 30 4C 63 DA 48 8D 1D");
        var saveManual = Site(image, 0x183DD4, "48 89 5C 24 08 48 89 6C 24 10 57 48 83 EC 20");
        var saveAuto = Site(image, 0x217EF8, "48 8B C4 48 89 58 08 48 89 70 10 48 89 78 18");
        var loadManual = Site(image, 0x2CF768, "48 89 5C 24 08 57 48 83 EC 30 BA 01 00 00 00");
        var loadAuto = Site(image, 0x2D03D8, "48 83 EC 28 33 D2 E8");
        var newGame = Site(image, 0x2CEEE8, "48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 40");
        var append = Site(image, 0x066164, "48 89 5C 24 18 55 56 57 41 54");
        var sell = Site(image, 0x1AFDE4, "48 89 5C 24 08 48 89 74 24 10");
        var uiText = Site(image, 0x3DBE88, "48 83 EC 28 8B D1 B9 13 00 00 00");
        var monsterIcon = Site(image, 0x2A4508, "4D 85 C0 0F 84 C9 00 00 00");
        var rowRender = Site(image, 0x2A4230, "48 89 5C 24 08 48 89 74 24 20");
        var poachDetail = Site(image, 0x2A29F4, "48 89 5C 24 18 57 48 83 EC 40");
        _manualSlots = (byte*)(image.ImageStart + 0x2C8B970);
        _currentSlot = (byte*)(image.ImageStart + 0x2E80450);
        _directory = Options.Settings.FilePath is { } path
            ? Path.Combine(Path.GetDirectoryName(path)!, "Buyback") : null;
        _append = (delegate* unmanaged<nint, nint, byte*, nint>)append;
        _poachItem = (delegate* unmanaged<int, int, nint>)poachItem;
        _getVariable = (delegate* unmanaged<int, int>)(image.ImageStart + 0x2332D8);
        _setVariable = (delegate* unmanaged<int, uint, byte, void>)(image.ImageStart + 0x233368);
        _string = (delegate* unmanaged<nint, nint, void>)(image.ImageStart + 0x3D87BC);
        _findWrapper = (delegate* unmanaged<nint, nint, nint>)(image.ImageStart + 0x4091AC);
        _findNode = (delegate* unmanaged<nint, nint, nint>)(image.ImageStart + 0x3F0794);
        _setImageSize = (delegate* unmanaged<nint, int, int, void>)(image.ImageStart + 0x3EF6B4);
        _equipmentIcon = (delegate* unmanaged<nint, nint*, int, byte, void>)(image.ImageStart + 0x29ADE4);
        _equipDetail = (delegate* unmanaged<nint, nint, void>)(image.ImageStart + 0x29F950);
        LoadTexts();
        _uiText = (delegate* unmanaged<int, nint>)game.Hooks.Hook(
            uiText, (nint)(delegate* unmanaged<int, nint>)&UiText, "the Den's Buyback labels");
        _monsterIcon = (delegate* unmanaged<nint, nint, nint, void>)game.Hooks.Hook(
            monsterIcon, (nint)(delegate* unmanaged<nint, nint, nint, void>)&MonsterIcon, "the Den's carcass icon");
        _rowRender = (delegate* unmanaged<nint, nint, nint, void>)game.Hooks.Hook(
            rowRender, (nint)(delegate* unmanaged<nint, nint, nint, void>)&RowRender,
            "the Den's equipment row icon");
        _poachDetail = (delegate* unmanaged<nint, nint, void>)game.Hooks.Hook(
            poachDetail, (nint)(delegate* unmanaged<nint, nint, void>)&PoachDetail,
            "the Den's selected equipment detail");
        _sell = (delegate* unmanaged<nint, int, void>)game.Hooks.Hook(
            sell, (nint)(delegate* unmanaged<nint, int, void>)&Sell, "buying back broken equipment");
        _topFrame = (delegate* unmanaged<nint, int, int*, void>)game.Hooks.Hook(
            topFrame, (nint)(delegate* unmanaged<nint, int, int*, void>)&TopFrame, "the Den's Buyback button");
        _notify = (delegate* unmanaged<nint, nint, int, int, void>)game.Hooks.Hook(
            notify, (nint)(delegate* unmanaged<nint, nint, int, int, void>)&Notify,
            "switching the Den's carcass and gear lists");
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

    private static void LoadTexts()
    {
        var options = Path.Combine(Path.GetDirectoryName(typeof(BuybackStock).Assembly.Location) ?? "",
                                   OptionsPage.FileName);
        if (!File.Exists(options)) return;
        using var document = JsonDocument.Parse(File.ReadAllText(options));
        if (!document.RootElement.TryGetProperty("dispatch", out var dispatch)) return;
        int Text(string key) => dispatch.TryGetProperty(key, out var value) ? value.GetInt32() : 0;
        foreach (var (original, replacement) in new (int, string)[]
        {
            (2082, "buyback"), (2086, "buyback"),
            (2090, "buyback_items"), (2091, "buyback_items"),
            (2102, "buyback_items"), (2103, "buyback_items"), (2104, "buyback_available"),
            (2105, "buyback_price"), (2110, "buyback_empty"), (2117, "buyback_price"),
            (2127, "buyback_price"), (2131, "buyback_confirm"),
            (2142, "buyback_help"), (2143, "buyback_amount"), (2148, "buyback_confirm"),
            (2152, "buyback_price"), (2153, "buyback_price")
        })
            if (Text(replacement) is var translated and > 0)
                Texts[original] = translated;
    }

    [UnmanagedCallersOnly]
    private static nint UiText(int key) => _uiText(_buybackView && Texts.TryGetValue(key, out var translated)
                                                   ? translated : key);

    [UnmanagedCallersOnly]
    private static void MonsterIcon(nint gadget, nint row, nint poach)
    {
        if (!_buybackView) _monsterIcon(gadget, row, poach);
    }

    [UnmanagedCallersOnly]
    private static void RowRender(nint gadget, nint row, nint values)
    {
        _rowRender(gadget, row, values);
        if (!_buybackView || values == 0) return;
        try
        {
            var item = *(int*)values - FirstGearKey;
            if ((uint)(item - 1) >= TakenEquipment.Items - 1) return;
            var name = stackalloc byte[12];
            "IconMonster"u8.CopyTo(new Span<byte>(name, 11));
            name[11] = 0;
            var key = stackalloc byte[32];
            new Span<byte>(key, 32).Clear();
            _string((nint)key, (nint)name);
            var wrapper = _findWrapper(row, (nint)key);
            if (wrapper == 0) return;
            var normal = stackalloc byte[5];
            "Icon"u8.CopyTo(new Span<byte>(normal, 4));
            normal[4] = 0;
            var normalKey = stackalloc byte[32];
            new Span<byte>(normalKey, 32).Clear();
            _string((nint)normalKey, (nint)normal);
            var image = _findNode(wrapper + 0x110, (nint)normalKey);
            if (image == 0 || *(int*)(image + 0x34) != 2)
            {
                return;
            }
            var icons = stackalloc nint[3] { image, 0, 0 };
            _equipmentIcon(gadget + 0x18, icons, item, 0);
            // The carcass atlas slot is 108×48; the Outfitter item art needs a square image frame.
            _setImageSize(image, 64, 64);
        }
        catch (Exception e) { Failed("drawing the list gear icon", e); }
    }

    [UnmanagedCallersOnly]
    private static void PoachDetail(nint detail, nint values)
    {
        if (!_buybackView || values == 0)
        {
            _poachDetail(detail, values);
            return;
        }
        try
        {
            var item = *(int*)values - FirstGearKey;
            if ((uint)(item - 1) >= TakenEquipment.Items - 1)
            {
                _poachDetail(detail, values);
                return;
            }
            var equipment = stackalloc int[4] { item, 0, 0, 0 };
            _equipDetail(detail, (nint)equipment);
            _game.Log.Info($"buyback: outfitter detail for item 0x{item:X3}");
        }
        catch (Exception e) { Failed("drawing the equipment detail", e); }
    }

    [UnmanagedCallersOnly]
    private static void Sell(nint agent, int amount)
    {
        if (!_buybackView) { _sell(agent, amount); return; }
        try
        {
            var child = *(nint*)(agent + 0x78);
            var index = child == 0 ? -1 : *(int*)(child + 0xD8);
            var begin = *(nint*)(agent + 0x90);
            var count = (int)((*(nint*)(agent + 0x98) - begin) / RowBytes);
            if ((uint)index >= count || amount <= 0) return;
            var row = begin + index * RowBytes;
            var item = *(int*)(row + 0x18) - FirstGearKey;
            var price = *(int*)(row + 0x24);
            var gil = _getVariable(0x2C);
            if ((uint)(item - 1) >= TakenEquipment.Items - 1 || amount > Stock[item] ||
                amount > Full - TakenEquipment.Owned(item) || price <= 0 || gil < (long)price * amount)
                return;
            _sell(agent, amount);
            TakenEquipment.Inventory[item] += (byte)amount;
            // The native Sell confirmation has already credited the displayed sale value. Reverse that credit,
            // then charge the same amount as the equipment's buyback price.
            _setVariable(0x2C, (uint)(gil - 2L * price * amount), 0);
            _game.Log.Info($"buyback: bought {amount} of item 0x{item:X3} for {price * amount} gil");
        }
        catch (Exception e) { Failed("buying back gear", e); }
    }

    [UnmanagedCallersOnly]
    private static void TopFrame(nint screen, int state, int* next)
    {
        _topFrame(screen, state, next);
        if (state != 0xE || next == null)
            return;
        // UIMenuButtonLeft row 5 has a third button. The original top screen understands only its first two
        // selections; send the third through the native single-list transition with a separate stock view.
        if (*next == 2)
        {
            _buybackView = true;
            *next = 0x12;
            _game.Log.Info("buyback: opening the Den's Buyback view");
        }
        else if (*next is 0xF or 0x12)
        {
            _buybackView = false;
        }
    }

    [UnmanagedCallersOnly]
    private static void Notify(nint agent, nint child, int message, int value)
    {
        try
        {
            if (message == 100 && child == *(nint*)(agent + 0x78))
            {
                // The Sell add-on is constructed and its stock list built before the top menu is shown.
                // Rebuild when it is opened so the two buttons never share rows.
                _build(agent);
                if (_buybackView)
                    AppendGearRows(agent);
            }
        }
        catch (Exception e) { Failed("switching the list", e); }
        _notify(agent, child, message, value);
    }

    [UnmanagedCallersOnly]
    private static void Build(nint screen)
    {
        _build(screen);
        if (!_buybackView) return;
        try
        {
            AppendGearRows(screen);
        }
        catch (Exception e) { Failed("building the list", e); }
    }

    private static void AppendGearRows(nint screen)
    {
        // The carcass screens and Buyback have independent lists.
        *(nint*)(screen + 0x98) = *(nint*)(screen + 0x90);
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
                var poach = _poachItem(0xEC, FirstGearKey + item);
                if (data == null || poach == 0)
                    continue;
                new Span<byte>(row, RowBytes).Clear();
                *(int*)(row + 0) = *(int*)(poach + 0x2C);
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
                *(int*)(row + 0x24) = price;
                row[0x28] = 1;
                if (end == *(nint*)(screen + 0xA0))
                    _append(vector, end, row);
                else
                {
                    new ReadOnlySpan<byte>(row, RowBytes).CopyTo(new Span<byte>((void*)end, RowBytes));
                    *(nint*)(screen + 0x98) = end + RowBytes;
                }
            }
            _game.Log.Info($"buyback: built {(int)((*(nint*)(screen + 0x98) - *(nint*)(screen + 0x90)) / RowBytes)} gear row(s)");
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
