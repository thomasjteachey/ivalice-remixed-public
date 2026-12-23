using System.Runtime.InteropServices;

namespace IvaliceRemixed.Patches;

/// <summary>
/// One battle effect at a time of the kinds that share the game's global particle list, as the code is written for.
/// <para>The battle's effects are 16 records of 0x60 bytes at 0x37A5C40 (+0 next, +1 previous, +3 the kind, +8 the
/// state; the running list's head the u16 at 0x37A62A0), started by 0x310B64(id, argument, data), the id's kind the
/// first byte of its 4 at .rdata 0x682FF0, run each frame by the kind's handler (the table at 0x682F30) and freed when
/// it returns 0. Most kinds hold their particles (the 32 objects of 0x1E8 bytes at 0x186D7B0) at the record's +0x34,
/// but kinds 0x04 (ids 2 and 4, 0x313F34), 0x11 (id 11, 0x31536C) and 0x16 (id 5, 0x316284) keep theirs in one global
/// list (0x186B0E8, 24 indices, and its counts and state from 0x186B0E0), and each running one moves and draws every
/// particle in it. Two at once draw the same particles twice a frame: a particle's primitives go into the frame's
/// ordering table again, its link closes a loop, and the frame's 2D list (walked by 0x25B1C4) fills the 2 MB command
/// buffer ([0x3C5C948]); its next quad gets a null and the game crashes writing it (0x257F8B).</para>
/// <para>Id 11 is the sparkle of a unit turning into a treasure chest (0x269DC4, a unit sprite's +0x168 &amp; 9). A
/// tester's Be A Beta (2026-12-22) crashed as the auto-played Ramza moved, and every mid-battle autosave of it
/// crashed as it loaded: three of its units were treasure chests (the chocobos Cheeto, Wasabi and Nacho), and a
/// battle continued from a save shows each unit's status again, so three sparkles started together (seen on the
/// laptop with the tester's save: three kind-0x11 records running, pool object 6 drawn twice, the list looping). Now
/// such an effect isn't started while another of those kinds runs: a sparkle the less, no crash. No caller uses the
/// starter's result (the record's index).</para>
/// </summary>
internal static unsafe class SharedEffects
{
    /// <summary>The kinds whose handlers keep their particles in the global list.</summary>
    internal static ReadOnlySpan<byte> SharedKinds => [0x04, 0x11, 0x16];

    internal const int Start = 0x310B64, Records = 0x37A5C40, RecordBytes = 0x60, Head = 0x37A62A0, Kinds = 0x682FF0;
    internal const string StartPrefix = "48 89 5C 24 08 57 48 83 EC 20 49 8B F8 44 8B D9 8B DA E8";

    private static Game _game = null!;
    private static byte* _image;
    private static delegate* unmanaged<uint, ushort, nint, ushort> _start;
    private static int _skipped;

    internal static void Install(Game game)
    {
        _game = game;
        _image = (byte*)game.Image.ImageStart;
        var at = game.Image.ImageStart + Start;
        var prefix = Convert.FromHexString(StartPrefix.Replace(" ", ""));
        if (!new ReadOnlySpan<byte>((void*)at, prefix.Length).SequenceEqual(prefix))
            throw new InvalidDataException($"0x{Start:X} isn't the expected code");
        foreach (var (id, kind) in new[] { (2, 0x04), (4, 0x04), (11, 0x11), (5, 0x16) })
            if (KindOf(_image, id) != kind)
                throw new InvalidDataException($"effect id {id} isn't kind 0x{kind:X2} (0x{KindOf(_image, id):X2})");
        _start = (delegate* unmanaged<uint, ushort, nint, ushort>)game.Hooks.Hook(
            at, (nint)(delegate* unmanaged<uint, ushort, nint, ushort>)&StartEffect, "a battle effect's start (one sharing the particle list at a time)");
    }

    internal static byte KindOf(byte* image, int id) => image[Kinds + 4 * (id & 0xFFFF)];

    /// <summary>The kind of a running effect that shares the particle list, or −1: the running list from its head.</summary>
    internal static int RunningShared(byte* image)
    {
        int k = *(ushort*)(image + Head);
        for (var steps = 0; k != 0 && steps < 16; steps++)
        {
            var record = image + Records + k * RecordBytes;
            if (SharedKinds.Contains(record[3]))
                return record[3];
            k = record[0];
        }
        return -1;
    }

    [UnmanagedCallersOnly]
    private static ushort StartEffect(uint id, ushort argument, nint data)
    {
        try
        {
            var kind = KindOf(_image, (int)id);
            if (SharedKinds.Contains(kind) && RunningShared(_image) is var running and >= 0)
            {
                if (_skipped++ < 20)
                    _game.Log.Info($"shared effects: effect {id} (kind 0x{kind:X2}) not started while a kind 0x{running:X2} "
                                   + "runs (they share one particle list; two at once loop the frame's draw list)");
                return 0;
            }
        }
        catch (Exception e)
        {
            if (_skipped++ < 20)
                _game.Log.Error($"shared effects: {e.Message}");
        }
        return _start(id, argument, data);
    }
}
