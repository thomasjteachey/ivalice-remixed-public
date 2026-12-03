using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace IvaliceRemixed.Patches;

/// <summary>Broken equipment in the Poachers' Den's separate Buyback list. The remaster's 96 carcass counts fill their part of
/// the save, so gear has a separate count per item, stored beside the save under the hash of its complete slot.</summary>
/// <remarks>
/// <para>The Den (its agent: the top menu at +0x68, Process at +0x70, Sell at +0x78) runs one frame routine, 0x1AF7CC,
/// whose state the caller (0x36C874) changes at once to the `next` it returns: 0xE the top menu, 0xF Process's list,
/// 0x12 Sell's, 0x13 a sale's amount, 0xD leaving. Buyback is a third top-menu button sent into Sell's state with a
/// separate view (<see cref="_buybackView"/>). Process and Sell share one row list (+0x88), which only Sell's opening
/// and a sale or a processing rebuild; Process's opening sorts what is there. So the view is put back as Buyback's list
/// closes, and each list is rebuilt for its own view as it opens: before 2026-12-03 the view stayed on after Buyback,
/// renaming the top menu's Sell Carcasses (its label, 2086, is the one Buyback's heading borrows) and leaving Process
/// with Buyback's rows (a tester on 0.9.73).</para>
/// <para>The stock is kept for a save as the game writes the save: a manual one by the save job 0xC4420 (the game
/// serialized into 0x2C81C80, copied into its slot at 0x2C8B970 + slot × 0x9CE4) and read back by the load job
/// 0xC45A0 (the slot copied out and deserialized), an autosave from the current slot (0x2E80450, 0x217EF8 kind 0) and
/// read back by 0x2D03D8. Until 2026-12-03 the manual save was taken at the save screen's first step (0x183DD4),
/// which only fills the slot with 0xFF, and the "load" was 0x2CF768, the world map's restore from the current slot,
/// which also runs after every battle, and the "new game" that cleared the stock was 0x2CEEE8, which writes the game
/// into the current slot, also after every battle: gear a battle had just sent to the Den was cleared on the way back
/// to the world map (the tester's broken Genji Armor). A new game is now the game's own reset of its inventory and
/// the Den's counts (0x284500).</para>
/// </remarks>
internal static unsafe class BuybackStock
{
    internal const int FirstGearKey = 0x100, SaveBytes = 0x9CE4;
    private const int Full = 99, RowBytes = 0x30;
    private const int TopMenu = 0xE, ProcessList = 0xF, SellList = 0x12, Offer = 0x29, Leaving = 0xD;
    /// <summary>Layout nodes: the type (1 a group, 2 an image, 3 a text), the name, the parent, an image's texture
    /// name and size, a text's UI text key and its re-read flag.</summary>
    private const int NodeTypeAt = 0x34, NodeNameAt = 0x8, NodeParentAt = 0x18, ImageTextureAt = 0xE8,
                      ImageWidthAt = 0x40, ImageHeightAt = 0x44, NodeTextAt = 0xF8, NodeDirtyAt = 0x13C, TextNode = 3;
    private static readonly byte[] Stock = new byte[TakenEquipment.Items];
    private static Game _game = null!;
    private static string? _directory;
    private static byte* _manualSlots, _currentSlot;
    private static delegate* unmanaged<nint, void> _build;
    private static delegate* unmanaged<nint, int, int*, void> _frame;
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
    private static delegate* unmanaged<nint, int, int, void> _saveSlot;
    private static delegate* unmanaged<nint, int, void> _loadSlot;
    private static delegate* unmanaged<nint, int, nint> _saveAuto;
    private static delegate* unmanaged<nint, void> _loadAuto;
    private static delegate* unmanaged<int, void> _freshGame;
    private static delegate* unmanaged<nint, void> _resolveText;
    private static delegate* unmanaged<nint, nint, nint, nint, nint, void> _setImageTexture;
    private static int _failed;
    /// <summary>The Den's agent while its frame routine runs (0 outside the Den), and the text nodes it has shown with
    /// a key Buyback renames (<see cref="Texts"/>).</summary>
    private static nint _agent;
    private static readonly HashSet<nint> DenTexts = [], TopMenuTexts = [];
    /// <summary>A carcass icon's own texture name (null-terminated) and size, read from the first one Buyback's gear
    /// covers: 'UITextureParts://ui/ffto/shop/textureparts/ui_poachers_den_monster_icon_uitx', 108×48.</summary>
    private static byte[]? _carcassTexture;
    private static int _carcassWidth, _carcassHeight;
    /// <summary>Whether the Den's Sell state shows Buyback's gear: from the third button's pick until that list
    /// closes.</summary>
    private static bool _buybackView;
    private static int _state = -1; // the Den's last state, logged as it changes (the quick cases wait on it)
    private static readonly Dictionary<int, int> Texts = [];

    internal static bool Available { get; private set; }

    public static void Install(Game game)
    {
        _game = game;
        var image = game.Image;
        // Check all sites before installing any hook. These offsets are from the enhanced exe documented in
        // docs/REMASTER.md; the signatures reject another build before writing to it.
        var build = Site(image, 0x1AFFC4, "48 8B C4 48 89 58 08 48 89 70 10 48 89 78 18");
        var frame = Site(image, 0x1AF7CC, "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 56 48 83 EC 20 " +
                                          "49 8B F8 48 8B F1 83 FA 26");
        var notify = Site(image, 0x1AEEF0, "48 89 5C 24 10 55 56 57 41 54 41 55");
        var poachItem = Site(image, 0x3DBC74, "40 53 48 83 EC 20 8B DA 8B D1");
        var store = Site(image, 0x0D6FB0, "40 53 48 83 EC 30 4C 63 DA 48 8D 1D");
        var saveSlot = Site(image, 0x0C4420, "48 89 5C 24 18 48 89 74 24 20 57 48 81 EC 70 01 00 00");
        var loadSlot = Site(image, 0x0C45A0, "48 89 5C 24 08 57 48 83 EC 70");
        var saveAuto = Site(image, 0x217EF8, "48 8B C4 48 89 58 08 48 89 70 10 48 89 78 18");
        var loadAuto = Site(image, 0x2D03D8, "48 83 EC 28 33 D2 E8");
        var freshGame = Site(image, 0x284500, "48 89 5C 24 08 56 48 83 EC 20 8B D9 E8 C3 ED 02 00 48 8D 05 F9 37 F2 00 BA 36");
        var append = Site(image, 0x066164, "48 89 5C 24 18 55 56 57 41 54");
        var sell = Site(image, 0x1AFDE4, "48 89 5C 24 08 48 89 74 24 10");
        var uiText = Site(image, 0x3DBE88, "48 83 EC 28 8B D1 B9 13 00 00 00");
        var monsterIcon = Site(image, 0x2A4508, "4D 85 C0 0F 84 C9 00 00 00");
        var rowRender = Site(image, 0x2A4230, "48 89 5C 24 08 48 89 74 24 20");
        var poachDetail = Site(image, 0x2A29F4, "48 89 5C 24 18 57 48 83 EC 40");
        var resolveText = Site(image, 0x3F1234, "48 89 5C 24 08 57 48 83 EC 20 8B 91 2C 01 00 00 48 8B D9");
        var setImageTexture = Site(image, 0x29BC00, "48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 30 49 8B F8");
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
        _setImageTexture = (delegate* unmanaged<nint, nint, nint, nint, nint, void>)setImageTexture;
        LoadTexts();
        _uiText = (delegate* unmanaged<int, nint>)game.Hooks.Hook(
            uiText, (nint)(delegate* unmanaged<int, nint>)&UiText, "the Den's Buyback labels");
        _resolveText = (delegate* unmanaged<nint, void>)game.Hooks.Hook(
            resolveText, (nint)(delegate* unmanaged<nint, void>)&ResolveText, "the Den's texts that Buyback renames");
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
        _frame = (delegate* unmanaged<nint, int, int*, void>)game.Hooks.Hook(
            frame, (nint)(delegate* unmanaged<nint, int, int*, void>)&Frame, "the Den's Buyback button and view");
        _notify = (delegate* unmanaged<nint, nint, int, int, void>)game.Hooks.Hook(
            notify, (nint)(delegate* unmanaged<nint, nint, int, int, void>)&Notify,
            "switching the Den's carcass and gear lists");
        _build = (delegate* unmanaged<nint, void>)game.Hooks.Hook(
            build, (nint)(delegate* unmanaged<nint, void>)&Build, "the Poachers' Den's list");
        _store = (delegate* unmanaged<nint, int, int, void>)game.Hooks.Hook(
            store, (nint)(delegate* unmanaged<nint, int, int, void>)&Store, "the Poachers' Den's stock");
        _saveSlot = (delegate* unmanaged<nint, int, int, void>)game.Hooks.Hook(
            saveSlot, (nint)(delegate* unmanaged<nint, int, int, void>)&SaveSlot, "saving a slot's buyback stock");
        _saveAuto = (delegate* unmanaged<nint, int, nint>)game.Hooks.Hook(
            saveAuto, (nint)(delegate* unmanaged<nint, int, nint>)&SaveAuto, "saving an autosave's buyback stock");
        _loadSlot = (delegate* unmanaged<nint, int, void>)game.Hooks.Hook(
            loadSlot, (nint)(delegate* unmanaged<nint, int, void>)&LoadSlot, "loading a slot's buyback stock");
        _loadAuto = (delegate* unmanaged<nint, void>)game.Hooks.Hook(
            loadAuto, (nint)(delegate* unmanaged<nint, void>)&LoadAuto, "loading an autosave's buyback stock");
        _freshGame = (delegate* unmanaged<int, void>)game.Hooks.Hook(
            freshGame, (nint)(delegate* unmanaged<int, void>)&FreshGame, "clearing buyback stock for a new game");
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

    /// <summary>The layout text resolver (0x3F1234), run as a text node is first shown or marked (+0x13C): a node
    /// keeps the text it resolved, so one that shows a key Buyback renames is noted, to be marked again as the view
    /// changes (<see cref="SetView"/>). Before 2026-12-03 nothing did, and the shared list kept the last view's
    /// texts: Buyback opened after Sell was headed "Sell Carcasses", Sell after Buyback had Buyback's
    /// "Equipment" column head.</summary>
    [UnmanagedCallersOnly]
    private static void ResolveText(nint node)
    {
        _resolveText(node);
        if (_agent == 0) return;
        try
        {
            var key = *(int*)(node + NodeTextAt);
            if (!Texts.ContainsKey(key) || DenTexts.Contains(node) || TopMenuTexts.Contains(node))
                return;
            var path = NodePath(node);
            // The top menu's own Sell Carcasses (2086, at RadioButton#1/LayerRoot/Title) stays itself; Buyback's
            // heading is 2082 (TextBoard02/Title).
            var topMenu = path.StartsWith("RadioButton", StringComparison.Ordinal);
            (topMenu ? TopMenuTexts : DenTexts).Add(node);
            _game.Log.Info($"buyback: the Den shows text {key} at {path}{(topMenu ? " (the top menu's)" : "")}");
        }
        catch (Exception e) { Failed("noting the Den's texts", e); }
    }

    /// <summary>A layout node's name and its parents', root first, for the log.</summary>
    private static string NodePath(nint node)
    {
        var names = new List<string>();
        for (var depth = 0; node != 0 && depth < 12 && Harness.Readable(node, NodeDirtyAt); depth++)
        {
            var name = *(nint*)(node + NodeNameAt);
            names.Add(name != 0 && Harness.Readable(name, 1) ? Marshal.PtrToStringAnsi(name) ?? "?" : "?");
            node = *(nint*)(node + NodeParentAt);
        }
        names.Reverse();
        return string.Join("/", names);
    }

    /// <summary>Turns the Buyback view on or off, and has the Den's noted texts read their keys again.</summary>
    private static void SetView(bool on)
    {
        if (_buybackView == on) return;
        _buybackView = on;
        var marked = 0;
        foreach (var node in DenTexts)
        {
            if (!Harness.Readable(node, NodeDirtyAt + 1) || *(int*)(node + NodeTypeAt) != TextNode ||
                !Texts.ContainsKey(*(int*)(node + NodeTextAt)))
                continue;
            *(byte*)(node + NodeDirtyAt) = 1;
            marked++;
        }
        _game.Log.Info($"buyback: the Den's {(on ? "Buyback" : "carcass")} view, {marked} text(s) read again");
    }

    /// <summary>Forgets the Den's nodes as it closes or another Den opens.</summary>
    private static void ForgetNodes()
    {
        DenTexts.Clear();
        TopMenuTexts.Clear();
    }

    [UnmanagedCallersOnly]
    private static void MonsterIcon(nint gadget, nint row, nint poach)
    {
        if (!_buybackView) _monsterIcon(gadget, row, poach);
    }

    /// <summary>A list row's carcass icon: Buyback's gear draws its Outfitter icon there, giving the image node the
    /// item's texture and a square size, which the carcass icon (0x2A4508) doesn't set back, as it only picks its
    /// frame; and the list's new rows copy a drawn row's nodes. So a carcass row whose icon hasn't the carcass texture
    /// and size gets them back. Before 2026-12-03 Sell's carcasses showed the gear's icon after Buyback.</summary>
    [UnmanagedCallersOnly]
    private static void RowRender(nint gadget, nint row, nint values)
    {
        _rowRender(gadget, row, values);
        if (values == 0) return;
        try
        {
            var item = *(int*)values - FirstGearKey;
            var gear = _buybackView && (uint)(item - 1) < TakenEquipment.Items - 1;
            if (!gear && _carcassTexture == null) return;
            var image = RowIcon(row);
            if (image == 0) return;
            if (gear)
            {
                if (_carcassTexture == null)
                {
                    // No gear icon has been drawn before this one, so this node is still a carcass icon.
                    var texture = *(nint*)(image + ImageTextureAt);
                    var name = texture == 0 ? "" : Marshal.PtrToStringAnsi(texture) ?? "";
                    _carcassTexture = [.. System.Text.Encoding.ASCII.GetBytes(name), 0];
                    _carcassWidth = *(int*)(image + ImageWidthAt);
                    _carcassHeight = *(int*)(image + ImageHeightAt);
                    _game.Log.Info($"buyback: a carcass icon's texture is '{name}', {_carcassWidth}x{_carcassHeight}");
                }
                var icons = stackalloc nint[3] { image, 0, 0 };
                _equipmentIcon(gadget + 0x18, icons, item, 0);
                // The carcass atlas slot is 108×48; the Outfitter item art needs a square image frame.
                _setImageSize(image, 64, 64);
            }
            else if (!HasTexture(image, _carcassTexture!) || *(int*)(image + ImageWidthAt) != _carcassWidth ||
                     *(int*)(image + ImageHeightAt) != _carcassHeight)
            {
                if (_carcassTexture!.Length > 1)
                    fixed (byte* name = _carcassTexture)
                        _setImageTexture(gadget + 0x18, image, (nint)name, 0, 0);
                _setImageSize(image, _carcassWidth, _carcassHeight);
                _game.Log.Info($"buyback: a carcass row's icon back (key 0x{item + FirstGearKey:X})");
            }
        }
        catch (Exception e) { Failed("drawing the list gear icon", e); }
    }

    /// <summary>Whether an image node's texture name is <paramref name="texture"/> (null-terminated).</summary>
    private static bool HasTexture(nint image, byte[] texture)
    {
        var name = (byte*)*(nint*)(image + ImageTextureAt);
        if (name == null) return texture.Length == 1;
        for (var k = 0; k < texture.Length; k++)
            if (name[k] != texture[k])
                return false;
        return true;
    }

    /// <summary>A list row's carcass image node ("IconMonster"'s "Icon"), or 0.</summary>
    private static nint RowIcon(nint row)
    {
        var name = stackalloc byte[12];
        "IconMonster"u8.CopyTo(new Span<byte>(name, 11));
        name[11] = 0;
        var key = stackalloc byte[32];
        new Span<byte>(key, 32).Clear();
        _string((nint)key, (nint)name);
        var wrapper = _findWrapper(row, (nint)key);
        if (wrapper == 0) return 0;
        var normal = stackalloc byte[5];
        "Icon"u8.CopyTo(new Span<byte>(normal, 4));
        normal[4] = 0;
        var normalKey = stackalloc byte[32];
        new Span<byte>(normalKey, 32).Clear();
        _string((nint)normalKey, (nint)normal);
        var image = _findNode(wrapper + 0x110, (nint)normalKey);
        return image != 0 && *(int*)(image + NodeTypeAt) == 2 ? image : 0;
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
            if ((uint)(item - 1) >= TakenEquipment.Items - 1 || price <= 0) return;
            // The sale's step (0x36C874, state 0x4A) has already credited the sale value (0x284684) before this:
            // take it back, and charge the price, before the sale itself, which redraws the amount box's gil from
            // the variable (0x2AE9B8). Charged after it until 2026-12-03, the box showed the gil plus the price.
            var cost = (long)price * amount;
            var gil = _getVariable(0x2C) - cost;
            if (amount > Stock[item] || amount > Full - TakenEquipment.Owned(item) || gil < cost)
            {
                // Nothing bought: the credit goes back too.
                _setVariable(0x2C, (uint)Math.Max(gil, 0), 0);
                _game.Log.Info($"buyback: {amount} of item 0x{item:X3} not bought ({Stock[item]} in stock, " +
                               $"{TakenEquipment.Owned(item)} owned, {gil} gil for {cost})");
                return;
            }
            _setVariable(0x2C, (uint)(gil - cost), 0);
            _sell(agent, amount);
            TakenEquipment.Inventory[item] += (byte)amount;
            _game.Log.Info($"buyback: bought {amount} of item 0x{item:X3} for {cost} gil");
        }
        catch (Exception e) { Failed("buying back gear", e); }
    }

    [UnmanagedCallersOnly]
    private static void Frame(nint agent, int state, int* next)
    {
        _frame(agent, state, next);
        if (next == null)
            return;
        try
        {
            if (agent != _agent)
            {
                ForgetNodes();
                _agent = agent;
            }
            var previous = _state;
            if (state != _state)
            {
                _state = state;
                _game.Log.Info($"buyback: the Den in state 0x{state:X}");
            }
            if (state == Leaving)
            {
                // The Den's layouts go with it.
                ForgetNodes();
                _agent = 0;
            }
            if (_buybackView && state == SellList && previous == Offer && *next < 0)
            {
                // Back from a purchase (the offer's state straight to the list's; a cancelled offer goes through the
                // amount's first), Buyback's list ignored Escape in the hidden PC game (2026-12-03, three tries over two
                // runs, with one item left and with none), while a sale's list takes it: the Den goes back to its top
                // menu, as Back would have taken it.
                *next = TopMenu;
                _game.Log.Info("buyback: back to the Den's top menu after the purchase");
            }
            if (state == TopMenu)
            {
                // UIMenuButtonLeft row 5 has a third button. The top menu (0x1B0A7C) turns only its first two picks into
                // states and leaves the third's index; send it into Sell's state with the separate stock view.
                if (*next == 2)
                {
                    _game.Log.Info("buyback: opening the Den's Buyback view");
                    SetView(true);
                    *next = SellList;
                }
                else if (*next is ProcessList or SellList)
                    SetView(false);
            }
            else if (_buybackView && *next is TopMenu or Leaving or ProcessList)
            {
                // Buyback's list closed. The top menu redraws its labels on the way back (0x36C874 → 0x2C40BC), so the
                // view ends here, before that, and not at the next pick.
                _game.Log.Info($"buyback: the Den's Buyback view closed (state 0x{state:X} to 0x{*next:X})");
                SetView(false);
            }
        }
        catch (Exception e) { Failed("following the Den's menu", e); }
    }

    [UnmanagedCallersOnly]
    private static void Notify(nint agent, nint child, int message, int value)
    {
        string? list = null;
        if (message == 100 && child != 0)
        {
            if (child == *(nint*)(agent + 0x78))
                list = _buybackView ? "Buyback" : "Sell";
            else if (child == *(nint*)(agent + 0x70))
                list = "Process";
        }
        try
        {
            if (list == "Process")
            {
                // Process's opening only sorts the shared rows, which Buyback may have left holding gear: the
                // carcasses again, as Sell's opening has them.
                SetView(false);
                _build(agent);
            }
            else if (list != null)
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
        if (list != null)
        {
            var (carcasses, gear) = Rows(agent);
            _game.Log.Info($"buyback: the Den's {list} list opened with {carcasses + gear} row(s) " +
                           $"({carcasses} carcass, {gear} gear)");
        }
    }

    /// <summary>The shared list's carcass rows and gear rows.</summary>
    private static (int Carcasses, int Gear) Rows(nint agent)
    {
        var begin = *(nint*)(agent + 0x90);
        var count = (int)((*(nint*)(agent + 0x98) - begin) / RowBytes);
        var gear = 0;
        for (var k = 0; k < count; k++)
            if (*(int*)(begin + k * RowBytes + 0x18) > FirstGearKey)
                gear++;
        return (count - gear, gear);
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

    /// <summary>The save job (0xC4420): the game serialized into its slot, so the slot holds the save's bytes.</summary>
    [UnmanagedCallersOnly]
    private static void SaveSlot(nint manager, int slot, int kind)
    {
        _saveSlot(manager, slot, kind);
        try
        {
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

    /// <summary>The load job (0xC45A0): the slot it deserialized is unchanged, the bytes the save job hashed.</summary>
    [UnmanagedCallersOnly]
    private static void LoadSlot(nint manager, int slot)
    {
        _loadSlot(manager, slot);
        try
        {
            if ((uint)slot < 50)
                Load(_manualSlots + slot * SaveBytes);
        }
        catch (Exception e) { Failed("loading manual stock", e); }
    }

    [UnmanagedCallersOnly]
    private static void LoadAuto(nint argument)
    {
        _loadAuto(argument);
        try { Load(_currentSlot); }
        catch (Exception e) { Failed("loading autosave stock", e); }
    }

    /// <summary>The game's fresh state (0x284500, the mode: 0 a new game, 2 a New Game+), which also empties the
    /// inventory and the Den's carcass counts; a save loaded afterwards brings its own stock back.</summary>
    [UnmanagedCallersOnly]
    private static void FreshGame(int mode)
    {
        _freshGame(mode);
        if (Stock.Any(v => v != 0))
            _game.Log.Info($"buyback: a new game (mode {mode}) clears the stock");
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
        var total = Stock.Sum(v => v);
        if (total == 0)
        {
            // A save with no gear to buy back needs no file (its load finds none and clears the stock).
            if (File.Exists(file))
                File.Delete(file);
        }
        else
        {
            Directory.CreateDirectory(_directory!);
            var data = new byte[4 + Stock.Length];
            "IRB1"u8.CopyTo(data);
            Stock.CopyTo(data, 4);
            var temp = file + ".tmp";
            File.WriteAllBytes(temp, data);
            File.Move(temp, file, true);
        }
        _game.Log.Info($"buyback: saved {total} item(s) for a game save");
    }

    private static void Load(byte* slot)
    {
        Clear();
        var file = FileFor(slot);
        if (file == null || !File.Exists(file))
        {
            _game.Log.Info("buyback: loaded 0 item(s) for a game save (none kept for it)");
            return;
        }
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
