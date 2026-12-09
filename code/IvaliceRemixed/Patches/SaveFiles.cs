using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace IvaliceRemixed.Patches;

/// <summary>
/// The game's saves and loads, for data the mod keeps beside a save (<see cref="BuybackStock"/>'s gear,
/// <see cref="SideChapterCarry"/>'s units): one set of hooks that each of them listens to, as a second hook on the same
/// code would find the first one's jump instead of the code its signature checks.
/// <para>A manual save is the save job 0xC4420 (the game serialized into 0x2C81C80, copied into its slot at 0x2C8B970 +
/// slot × 0x9CE4), read back by the load job 0xC45A0 (the slot copied out and deserialized); an autosave is the current
/// slot (0x2E80450), written by 0x217EF8 (kind 0) and read back by 0x2D03D8. A new game is the game's own reset of its
/// inventory and the Den's counts, 0x284500 (the mode: 0 a new game, 2 a New Game+). The slot's bytes are the save's
/// whole: its hash names the file kept for it (<see cref="FileFor"/>).</para>
/// <para>A mid-battle save is the autosave's kind 1 (0x217EF8 with 1): the battle's whole state, 0xA31D0 bytes from
/// 0x8167A0, rather than the slot. The Continue's check (0x2D03D8) only reads a kind-1 file's header and leaves the
/// slot as it was; the battle is set up (the turn reset, <see cref="BattleEvents"/>), and then the reader 0x2181EC
/// (from 0x257354) copies the save into the battle's block and the slot from the world-map autosave (the buffer at
/// +0x3D5410), returning the kind (or −1). Before 2026-12-09 only kind 0 was kept: a mid-battle save kept none of the
/// mod's battle state (a Two Spells caster's second spell, gear broken or stolen in the battle, First Move's turn
/// counts), and the Continue's check raised a load of whatever the slot held (seen in the hidden PC game,
/// 2026-12-07: "buyback: loaded 0 item(s)" as a battle resumed, the Den's stock emptied). Now each part of the battle
/// state (<see cref="KeepInBattle"/>) goes in a file named by the hash of the battle's block, and a kind-1 read puts it
/// back. <see cref="ResumedBattle"/> tells the battle so continued, whose units are the save's.</para>
/// </summary>
internal static unsafe class SaveFiles
{
    internal const int SaveBytes = 0x9CE4, ManualSlots = 50, BattleBytes = 0xA31D0;
    /// <summary>How many mid-battle saves' files are kept: the game keeps one mid-battle save, written each turn.</summary>
    private const int BattleFilesKept = 8;

    /// <summary>A save written into this slot's bytes.</summary>
    internal static event Action<nint>? Saved;
    /// <summary>A save read from this slot's bytes.</summary>
    internal static event Action<nint>? Loaded;
    /// <summary>The game's reset for a new game (0) or a New Game+ (2).</summary>
    internal static event Action<int>? FreshGame;

    private static Game _game = null!;
    private static byte* _manualSlots, _currentSlot, _battleBlock;
    /// <summary>The game's save-file manager ([0x3CD9EE0]): +0x3D5410 the world-map autosave's bytes as read.</summary>
    private static nint* _saveFiles;
    private static delegate* unmanaged<nint, int, int> _readAuto;
    /// <summary>What the last autosave read (0x2181EC) gave: its kind, or −1.</summary>
    private static int _lastRead = -1;
    private static string? _battleDirectory;
    private static readonly List<(string Name, Func<byte[]> Save, Action<byte[]> Load)> BattleParts = [];
    /// <summary>A continued battle's parts, read with its save, until its first countdown.</summary>
    private static Dictionary<string, byte[]>? _resumedParts;
    private enum Resume { None, Loaded, Running }
    private static Resume _resume;
    private static bool _installed;
    private static int _failed;
    private static delegate* unmanaged<nint, int, int, void> _saveSlot;
    private static delegate* unmanaged<nint, int, void> _loadSlot;
    private static delegate* unmanaged<nint, int, nint> _saveAuto;
    private static delegate* unmanaged<nint, void> _loadAuto;
    private static delegate* unmanaged<int, void> _freshGame;

    /// <summary>Hooks the saves and loads once; a second call does nothing. Every site is checked before any hook.</summary>
    internal static void Install(Game game)
    {
        if (_installed)
            return;
        _game = game;
        var image = game.Image;
        var saveSlot = Site(image, 0x0C4420, "48 89 5C 24 18 48 89 74 24 20 57 48 81 EC 70 01 00 00");
        var loadSlot = Site(image, 0x0C45A0, "48 89 5C 24 08 57 48 83 EC 70");
        var saveAuto = Site(image, 0x217EF8, "48 8B C4 48 89 58 08 48 89 70 10 48 89 78 18");
        var loadAuto = Site(image, 0x2D03D8, "48 83 EC 28 33 D2 E8");
        var readAuto = Site(image, 0x2181EC, "48 89 5C 24 08 48 89 74 24 10 48 89 7C 24 18 41 57 48 81 EC A0 00 00 00");
        var freshGame = Site(image, 0x284500, "48 89 5C 24 08 56 48 83 EC 20 8B D9 E8 C3 ED 02 00 48 8D 05 F9 37 F2 00 BA 36");
        _manualSlots = (byte*)(image.ImageStart + 0x2C8B970);
        _currentSlot = (byte*)(image.ImageStart + 0x2E80450);
        _battleBlock = (byte*)(image.ImageStart + 0x8167A0);
        _saveFiles = (nint*)(image.ImageStart + 0x3CD9EE0);
        _battleDirectory = Folder("Battle");
        _saveSlot = (delegate* unmanaged<nint, int, int, void>)game.Hooks.Hook(
            saveSlot, (nint)(delegate* unmanaged<nint, int, int, void>)&SaveSlot, "saving a slot (data kept beside it)");
        _saveAuto = (delegate* unmanaged<nint, int, nint>)game.Hooks.Hook(
            saveAuto, (nint)(delegate* unmanaged<nint, int, nint>)&SaveAuto, "saving the autosave (data kept beside it)");
        _loadSlot = (delegate* unmanaged<nint, int, void>)game.Hooks.Hook(
            loadSlot, (nint)(delegate* unmanaged<nint, int, void>)&LoadSlot, "loading a slot (data kept beside it)");
        _loadAuto = (delegate* unmanaged<nint, void>)game.Hooks.Hook(
            loadAuto, (nint)(delegate* unmanaged<nint, void>)&LoadAuto, "loading the autosave (data kept beside it)");
        _readAuto = (delegate* unmanaged<nint, int, int>)game.Hooks.Hook(
            readAuto, (nint)(delegate* unmanaged<nint, int, int>)&ReadAuto, "reading an autosave (a mid-battle save's data)");
        _freshGame = (delegate* unmanaged<int, void>)game.Hooks.Hook(
            freshGame, (nint)(delegate* unmanaged<int, void>)&Fresh, "a new game's reset (data kept beside saves)");
        BattleEvents.AfterStart(game, "the mod's state kept beside a mid-battle save", BattleStarted);
        _installed = true;
    }

    /// <summary>
    /// Keeps a part of the mod's battle state beside each mid-battle save: <paramref name="save"/> gives its bytes as
    /// the game writes one, and <paramref name="load"/> takes them back as the battle is continued from it (after the
    /// battle's setup has cleared the part). A save with no file for it (made before 2026-12-09) loads nothing.
    /// </summary>
    internal static void KeepInBattle(Game game, string name, Func<byte[]> save, Action<byte[]> load)
    {
        Install(game);
        BattleParts.Add((name, save, load));
    }

    /// <summary>Whether the battle was continued from a mid-battle save: from the save's read until the next battle's
    /// setup after its first countdown. Its units are the save's, not new ones to scale.</summary>
    internal static bool ResumedBattle => _resume != Resume.None;

    /// <summary>The battle's first countdown (<see cref="TwoSpells.Tick"/>, after the level scaling's): from here on a
    /// battle setup is a new battle's.</summary>
    internal static void BattleCountdown()
    {
        if (_resume != Resume.Loaded)
            return;
        _resume = Resume.Running;
        _resumedParts = null;
    }

    private static void BattleStarted()
    {
        if (_resume == Resume.Running)
        {
            _resume = Resume.None;
            return;
        }
        // A setup after the save's read (not the order seen, 2026-12-07, but the game's Retry could do it): put the
        // parts back over the setup's clearing.
        if (_resume == Resume.Loaded && _resumedParts != null)
            Restore(_resumedParts, "the battle's setup after its read");
    }

    private static void Forget()
    {
        _resume = Resume.None;
        _resumedParts = null;
    }

    /// <summary>The battle's file in <paramref name="directory"/>: the hash of the battle's block.</summary>
    internal static string? BattleFileFor(byte* block, string? directory) =>
        directory == null ? null
            : Path.Combine(directory, Convert.ToHexString(SHA256.HashData(new ReadOnlySpan<byte>(block, BattleBytes))) + ".bin");

    /// <summary>The parts as a file's bytes: "IRM1", their count, then each one's name, length and bytes.</summary>
    internal static byte[] Pack(IEnumerable<(string Name, byte[] Data)> parts)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream))
        {
            writer.Write("IRM1"u8);
            var list = parts.ToList();
            writer.Write(list.Count);
            foreach (var (name, data) in list)
            {
                writer.Write(name);
                writer.Write(data.Length);
                writer.Write(data);
            }
        }
        return stream.ToArray();
    }

    internal static Dictionary<string, byte[]> Unpack(byte[] file)
    {
        using var reader = new BinaryReader(new MemoryStream(file));
        if (!reader.ReadBytes(4).AsSpan().SequenceEqual("IRM1"u8))
            throw new InvalidDataException("a mid-battle save's file has an unknown format");
        var parts = new Dictionary<string, byte[]>();
        for (var count = reader.ReadInt32(); count > 0; count--)
        {
            var name = reader.ReadString();
            parts[name] = reader.ReadBytes(reader.ReadInt32());
        }
        return parts;
    }

    private static void SaveBattle()
    {
        var file = BattleFileFor(_battleBlock, _battleDirectory);
        if (file == null || BattleParts.Count == 0)
            return;
        var parts = new List<(string, byte[])>();
        foreach (var (name, save, _) in BattleParts)
            try { parts.Add((name, save())); }
            catch (Exception e)
            {
                if (Interlocked.Increment(ref _failed) <= 5)
                    _game.Log.Error($"saves: a mid-battle save's {name} failed: {e}");
            }
        Directory.CreateDirectory(_battleDirectory!);
        var temp = file + ".tmp";
        File.WriteAllBytes(temp, Pack(parts));
        File.Move(temp, file, true);
        // The game keeps one mid-battle save; a few older files stay in case its own write didn't finish.
        foreach (var old in new DirectoryInfo(_battleDirectory!).GetFiles("*.bin")
                     .OrderByDescending(f => f.LastWriteTimeUtc).Skip(BattleFilesKept))
            old.Delete();
        _game.Log.Info($"saves: a mid-battle save keeps {string.Join(", ", parts.Select(p => p.Item1))} ({Path.GetFileName(file)[..8]})");
    }

    private static void LoadBattle()
    {
        var file = BattleFileFor(_battleBlock, _battleDirectory);
        Dictionary<string, byte[]> parts = [];
        if (file != null && File.Exists(file))
            parts = Unpack(File.ReadAllBytes(file));
        _resume = Resume.Loaded;
        _resumedParts = parts;
        if (parts.Count == 0)
            _game.Log.Info("saves: a battle continued from a mid-battle save with no file of the mod's (an older build's): "
                           + "its state starts empty");
        else
            Restore(parts, "its read");
    }

    private static void Restore(Dictionary<string, byte[]> parts, string when)
    {
        var restored = new List<string>();
        foreach (var (name, _, load) in BattleParts)
        {
            if (!parts.TryGetValue(name, out var data))
                continue;
            try
            {
                load(data);
                restored.Add(name);
            }
            catch (Exception e)
            {
                if (Interlocked.Increment(ref _failed) <= 5)
                    _game.Log.Error($"saves: a mid-battle save's {name} failed to load: {e}");
            }
        }
        _game.Log.Info($"saves: a battle continued from a mid-battle save gets back {string.Join(", ", restored)} (at {when})");
    }

    private static nint Site(GameImage image, int rva, string prefix)
    {
        var at = image.ImageStart + rva;
        var bytes = Convert.FromHexString(prefix.Replace(" ", ""));
        if (!new ReadOnlySpan<byte>((void*)at, bytes.Length).SequenceEqual(bytes))
            throw new InvalidDataException($"saves: the enhanced exe's 0x{rva:X} isn't the expected code");
        return at;
    }

    /// <summary>The file kept for a save in <paramref name="directory"/>: the hash of the slot's bytes, or null for a
    /// slot that holds no save.</summary>
    internal static string? FileFor(byte* slot, string? directory)
    {
        if (directory == null || slot[0] != 'S' || slot[1] != 'C')
            return null;
        var hash = SHA256.HashData(new ReadOnlySpan<byte>(slot, SaveBytes));
        return Path.Combine(directory, Convert.ToHexString(hash) + ".bin");
    }

    /// <summary>A folder beside the mod's settings for files kept beside saves, or null without one.</summary>
    internal static string? Folder(string name) =>
        Options.Settings.FilePath is { } path ? Path.Combine(Path.GetDirectoryName(path)!, name) : null;

    private static void Raise<T>(Action<T>? handlers, T value, string what)
    {
        if (handlers == null)
            return;
        foreach (var handler in handlers.GetInvocationList().Cast<Action<T>>())
            try { handler(value); }
            catch (Exception e)
            {
                if (Interlocked.Increment(ref _failed) <= 5)
                    _game.Log.Error($"saves: {what} failed: {e}");
            }
    }

    [UnmanagedCallersOnly]
    private static void SaveSlot(nint manager, int slot, int kind)
    {
        _saveSlot(manager, slot, kind);
        if ((uint)slot < ManualSlots)
            Raise(Saved, (nint)(_manualSlots + slot * SaveBytes), "a manual save's data");
    }

    [UnmanagedCallersOnly]
    private static nint SaveAuto(nint target, int kind)
    {
        var result = _saveAuto(target, kind);
        if (kind == 0)
            Raise(Saved, (nint)_currentSlot, "an autosave's data");
        else if (kind == 1)
            try { SaveBattle(); }
            catch (Exception e)
            {
                if (Interlocked.Increment(ref _failed) <= 5)
                    _game.Log.Error($"saves: a mid-battle save's data failed: {e}");
            }
        return result;
    }

    [UnmanagedCallersOnly]
    private static void LoadSlot(nint manager, int slot)
    {
        _loadSlot(manager, slot);
        if ((uint)slot < ManualSlots)
        {
            Forget();
            Raise(Loaded, (nint)(_manualSlots + slot * SaveBytes), "a manual save's data");
        }
    }

    [UnmanagedCallersOnly]
    private static void LoadAuto(nint argument)
    {
        _lastRead = -1;
        _loadAuto(argument);
        // Only a world-map autosave (kind 0) is read here, into the slot; a mid-battle one's check leaves the slot as it
        // was, and its read comes later (ReadAuto).
        if (_lastRead != 0)
            return;
        Forget();
        Raise(Loaded, (nint)_currentSlot, "an autosave's data");
    }

    [UnmanagedCallersOnly]
    private static int ReadAuto(nint argument, int which)
    {
        var kind = _readAuto(argument, which);
        _lastRead = kind;
        if (kind != 1)
            return kind;
        try
        {
            // The slot is the world-map autosave's when that buffer holds one (the read's own test).
            var manager = *_saveFiles;
            var world = manager == 0 ? null : *(int**)(manager + 0x3D5410);
            if (world != null && world[0] == 0x49544646 && world[1] == 0x7A && (uint)world[3] < 2)
                Raise(Loaded, (nint)_currentSlot, "a mid-battle save's world-map data");
            LoadBattle();
        }
        catch (Exception e)
        {
            if (Interlocked.Increment(ref _failed) <= 5)
                _game.Log.Error($"saves: a mid-battle save's data failed to load: {e}");
        }
        return kind;
    }

    [UnmanagedCallersOnly]
    private static void Fresh(int mode)
    {
        _freshGame(mode);
        Forget();
        Raise(FreshGame, mode, "a new game's reset");
    }
}
