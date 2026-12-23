namespace IvaliceRemixed;

/// <summary>
/// A test-only probe of the battle's 2D draw list: the walker 0x25B1C4 (from the frame's draw 0x257B18) takes a list of
/// primitives linked by their +0 and adds each to the frame's command buffer (2 MB at [0x3C5C948], filled to
/// [0x3C7C950]); past its end it hands a null and the game crashes writing it (0x257F8B, a quad's first word). Each
/// frame the probe walks the list first (two pointers, nothing allocated): if it loops or runs past <see cref="Limit"/>
/// nodes, it logs the list (each node's address, as an RVA when in the image, its code +0xF and count +0xA) and the
/// battle effects (<see cref="Effects"/>), and lets the game go on (and crash) as it would. Found the treasure
/// sparkles' clash (Patches/SharedEffects.cs).
/// </summary>
internal static unsafe class DrawListProbe
{
    private const int Limit = 20000;
    private static Game _game = null!;
    private static delegate* unmanaged<nint, ulong> _walk;
    private static int _reports;

    internal static void Install(Game game)
    {
        _game = game;
        var at = game.Image.ImageStart + 0x25B1C4;
        var prefix = Convert.FromHexString("48895C2418555657415441554156415748");
        if (!new ReadOnlySpan<byte>((void*)at, prefix.Length).SequenceEqual(prefix))
            throw new InvalidDataException("draw list probe: 0x25B1C4 isn't the expected code");
        _walk = (delegate* unmanaged<nint, ulong>)game.Hooks.Hook(
            at, (nint)(delegate* unmanaged<nint, ulong>)&Walk, "the draw list probe (harness)");
        game.Log.Info("draw list probe: watching the battle's 2D draw list for loops");
    }

    private static string Where(nint node)
    {
        var start = _game.Image.ImageStart;
        return node >= start && node < start + 0x4000000 ? $"exe+0x{node - start:X}" : $"0x{node:X}";
    }

    /// <summary>The effect records (16 of 0x60 at 0x37A5C40: +0 next, +1 previous, +3 kind, +0x30 objects held, +0x34
    /// their pool indices; the list's head 0x37A62A0) and the effect objects' pool (32 of 0x1E8 at 0x186D7B0: +0 next,
    /// +1 previous; the free list's head 0xD408FE, the used one's 0xD408FB), as the frame has them.</summary>
    internal static string Effects()
    {
        var image = (byte*)_game.Image.ImageStart;
        var text = new System.Text.StringBuilder();
        text.Append($"effects head {*(ushort*)(image + 0x37A62A0)}:");
        for (var k = 0; k < 16; k++)
        {
            var e = image + 0x37A5C40 + k * 0x60;
            text.Append($" [{k} n{e[0]} p{e[1]} {e[2]:X2} kind {e[3]:X2} held {*(short*)(e + 0x30)} objs {Convert.ToHexString(new ReadOnlySpan<byte>(e + 0x34, 16))}]");
        }
        text.Append($" | pool free head {image[0xD408FE]} used head {image[0xD408FB]}:");
        for (var k = 0; k < 32; k++)
        {
            var o = image + 0x186D7B0 + k * 0x1E8;
            text.Append($" {k}:n{o[0]}/p{o[1]}");
        }
        return text.ToString();
    }

    [System.Runtime.InteropServices.UnmanagedCallersOnly]
    private static ulong Walk(nint list)
    {
        try
        {
            if (_reports < 3 && Loops(list, out var count))
            {
                _reports++;
                var seen = new Dictionary<nint, int>();
                var lines = new List<string>();
                nint n = list;
                for (var k = 0; n != 0 && k < Math.Min(count, Limit); k++, n = *(nint*)n)
                {
                    if (seen.TryGetValue(n, out var first))
                    {
                        _game.Log.Error($"draw list probe: the list loops: node {k} is node {first}, {Where(n)}; from node {Math.Max(0, first - 3)}: "
                                        + string.Join(" | ", lines.Skip(Math.Max(0, first - 3))));
                        break;
                    }
                    seen[n] = k;
                    lines.Add($"{k}:{Where(n)} code {*((byte*)n + 0xF):X2} n {*(short*)((byte*)n + 0xA)}");
                }
                if (count >= Limit && n != 0 && !seen.ContainsKey(n))
                    _game.Log.Error($"draw list probe: the list runs past {Limit} nodes");
                _game.Log.Error("draw list probe: " + Effects());
            }
        }
        catch (Exception e)
        {
            if (_reports++ < 3)
                _game.Log.Error($"draw list probe failed: {e.Message}");
        }
        return _walk(list);
    }

    /// <summary>Whether the list loops or runs past <see cref="Limit"/> (Floyd's two pointers, nothing allocated), and
    /// how far it was walked.</summary>
    private static bool Loops(nint list, out int count)
    {
        nint slow = list, fast = list;
        for (count = 0; fast != 0 && *(nint*)fast != 0 && count < Limit; count++)
        {
            slow = *(nint*)slow;
            fast = *(nint*)*(nint*)fast;
            if (slow == fast)
                return true;
        }
        return count >= Limit;
    }
}
