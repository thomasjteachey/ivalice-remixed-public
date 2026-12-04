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
/// </summary>
internal static unsafe class SaveFiles
{
    internal const int SaveBytes = 0x9CE4, ManualSlots = 50;

    /// <summary>A save written into this slot's bytes.</summary>
    internal static event Action<nint>? Saved;
    /// <summary>A save read from this slot's bytes.</summary>
    internal static event Action<nint>? Loaded;
    /// <summary>The game's reset for a new game (0) or a New Game+ (2).</summary>
    internal static event Action<int>? FreshGame;

    private static Game _game = null!;
    private static byte* _manualSlots, _currentSlot;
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
        var freshGame = Site(image, 0x284500, "48 89 5C 24 08 56 48 83 EC 20 8B D9 E8 C3 ED 02 00 48 8D 05 F9 37 F2 00 BA 36");
        _manualSlots = (byte*)(image.ImageStart + 0x2C8B970);
        _currentSlot = (byte*)(image.ImageStart + 0x2E80450);
        _saveSlot = (delegate* unmanaged<nint, int, int, void>)game.Hooks.Hook(
            saveSlot, (nint)(delegate* unmanaged<nint, int, int, void>)&SaveSlot, "saving a slot (data kept beside it)");
        _saveAuto = (delegate* unmanaged<nint, int, nint>)game.Hooks.Hook(
            saveAuto, (nint)(delegate* unmanaged<nint, int, nint>)&SaveAuto, "saving the autosave (data kept beside it)");
        _loadSlot = (delegate* unmanaged<nint, int, void>)game.Hooks.Hook(
            loadSlot, (nint)(delegate* unmanaged<nint, int, void>)&LoadSlot, "loading a slot (data kept beside it)");
        _loadAuto = (delegate* unmanaged<nint, void>)game.Hooks.Hook(
            loadAuto, (nint)(delegate* unmanaged<nint, void>)&LoadAuto, "loading the autosave (data kept beside it)");
        _freshGame = (delegate* unmanaged<int, void>)game.Hooks.Hook(
            freshGame, (nint)(delegate* unmanaged<int, void>)&Fresh, "a new game's reset (data kept beside saves)");
        _installed = true;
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
        return result;
    }

    [UnmanagedCallersOnly]
    private static void LoadSlot(nint manager, int slot)
    {
        _loadSlot(manager, slot);
        if ((uint)slot < ManualSlots)
            Raise(Loaded, (nint)(_manualSlots + slot * SaveBytes), "a manual save's data");
    }

    [UnmanagedCallersOnly]
    private static void LoadAuto(nint argument)
    {
        _loadAuto(argument);
        Raise(Loaded, (nint)_currentSlot, "an autosave's data");
    }

    [UnmanagedCallersOnly]
    private static void Fresh(int mode)
    {
        _freshGame(mode);
        Raise(FreshGame, mode, "a new game's reset");
    }
}
