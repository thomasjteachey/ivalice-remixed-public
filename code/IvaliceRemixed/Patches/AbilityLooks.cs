using System.Runtime.InteropServices;
using System.Text.Json;

namespace IvaliceRemixed.Patches;

/// <summary>
/// ReMixed's ability animations by the acting unit's kind (BATTLE.BIN 0x80159D00): an ability can carry variants
/// [mask, charge effect, animation] ahead of its default, and the first whose mask has bit (1 &lt;&lt; the shape type of
/// the actor's graphic) is used: 2 is a chocobo's set of animations, 3 a monster's. So a Chocobo's Choco Attack keeps
/// vanilla's peck while a person who has the skill swings, and a Bull Demon's A Save plays a monster's pose where a
/// person plays the reaction pose. Installed by <see cref="Rules"/> with "ability-looks"; data from tools/build_mod.py:
/// [ability, mask, charge effect, animation] per variant that differs from the ability's default, and the default
/// itself as mask 0.
/// </summary>
/// <remarks>
/// The remaster reads an ability's charge effect and animation from one static table of 3 bytes an ability
/// (exe+0x672DA0, the mod loader's AbilityTypeData, which holds ReMixed's defaults), in several places, each by the
/// ability on the sprite. The graphic's shape type is its +1 in a table of 4 bytes a graphic (exe+0x673300), as on the
/// PS1 (0x80094748); the animation start (0x269988) reads both. Every action, reactions too, passes through the
/// action's setup (0x282234: the strike count, then the unit's skillset) with its unit and the ability in the unit's
/// action record (+0x1A2), before any of its animations: there the row of a listed ability gets the acting unit's
/// variant, or its default back. Only one action plays at a time.
/// </remarks>
internal static unsafe class AbilityLooks
{
    /// <summary>The animation start: the graphic's shape type (movzx ecx, [rdx + rax*4 + table+1]), the three special
    /// types, then the ability's animation (movzx eax, [rcx + rdx + table+1]); rdx the image base.</summary>
    internal const string AnimationStartPattern =
        "0F B6 8C 82 ?? ?? ?? ?? 83 E9 05 0F 84 ?? ?? ?? ?? 83 E9 01 0F 84 ?? ?? ?? ?? 83 F9 01 0F 84 ?? ?? ?? ?? " +
        "0F B7 83 42 01 00 00 48 8D 0C 40 0F B6 84 11";
    /// <summary>The action's setup, as <see cref="TwoSpells"/> finds it.</summary>
    internal const string SetupPattern =
        "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 41 56 41 57 48 83 EC 20 33 F6 66 C7 05 ?? ?? ?? ?? 01 00 39 35";
    internal const int Abilities = 0x1C6, RowSize = 3, Graphics = 0x100, ShapeSize = 4;
    private const int UnitGraphic = 0x18F, UnitAbility = 0x1A2; // UnitLooks.GraphicAt; the action record's ability

    private static Game _game = null!;
    private static delegate* unmanaged<byte*, void> _setup; // the original
    private static readonly Dictionary<int, (byte Mask, byte Charge, byte Animation)[]> Variants = [];
    private static readonly Dictionary<int, (byte Charge, byte Animation)> Defaults = [];
    private static int _failed;

    // For the offline check.
    internal static byte* Table { get; private set; }
    internal static byte* Shapes { get; private set; }
    internal static nint SetupAt { get; private set; }
    internal static int Listed => Variants.Count;

    /// <summary>Finds the tables and hooks the action's setup. Returns what it enabled.</summary>
    public static string Install(Game game, JsonElement data)
    {
        _game = game;
        var image = game.Image;
        var start = image.FindUnique(AnimationStartPattern);
        var shapes = *(int*)(start + 4) - 1;
        var table = *(int*)(start + AnimationStartPattern.Split(' ').Length) - 1;
        Shapes = (byte*)(image.ImageStart + shapes);
        Table = (byte*)(image.ImageStart + table);
        // The mod loader writes ReMixed's defaults into the table after this runs, so they come with the data (mask 0).
        foreach (var group in data.EnumerateArray().Select(e => e.EnumerateArray().Select(v => v.GetInt32()).ToArray())
                                  .Where(r => r.Length == 4 && (uint)r[0] < Abilities).GroupBy(r => r[0]))
        {
            var rows = group.ToArray();
            if (rows.FirstOrDefault(r => r[1] == 0) is not { } fallback || rows.Length < 2)
                continue;
            Variants[group.Key] = rows.Where(r => r[1] != 0).Select(r => ((byte)r[1], (byte)r[2], (byte)r[3])).ToArray();
            Defaults[group.Key] = ((byte)fallback[2], (byte)fallback[3]);
        }
        GameImage.MakeWritable((nint)Table, Abilities * RowSize);
        // Two Spells hooks the same function first (supports go before rules), which rewrites the start the pattern reads.
        SetupAt = TwoSpells.SetupAt != 0 ? TwoSpells.SetupAt : image.FindUnique(SetupPattern);
        _setup = (delegate* unmanaged<byte*, void>)game.Hooks.Hook(
            SetupAt, (nint)(delegate* unmanaged<byte*, void>)&Setup, "the action's setup (ability looks)");
        return $"ReMixed's ability animations by the unit's kind ({Variants.Count} abilities)";
    }

    /// <summary>The variant (or the default) of <paramref name="ability"/> for a unit drawn with
    /// <paramref name="graphic"/>; null for an ability with none listed.</summary>
    internal static (byte Charge, byte Animation)? LookFor(int ability, int graphic)
    {
        if (!Variants.TryGetValue(ability, out var variants))
            return null;
        var shape = (uint)graphic < Graphics ? Shapes[graphic * ShapeSize + 1] : 0;
        var bit = shape < 8 ? 1 << shape : 0;
        foreach (var (mask, charge, animation) in variants)
            if ((mask & bit) != 0)
                return (charge, animation);
        return Defaults[ability];
    }

    /// <summary>Puts the acting unit's look of its ability into the table's row; true when the row changed.</summary>
    internal static bool Apply(byte* unit)
    {
        var ability = *(ushort*)(unit + UnitAbility);
        if (LookFor(ability, unit[UnitGraphic]) is not { } look)
            return false;
        var row = Table + ability * RowSize;
        if (row[0] == look.Charge && row[1] == look.Animation)
            return false;
        row[0] = look.Charge;
        row[1] = look.Animation;
        return true;
    }

    [UnmanagedCallersOnly]
    private static void Setup(byte* unit)
    {
        try
        {
            if (unit != null && Apply(unit))
                Tracer.Line(_game.Log, $"ability looks: 0x{*(ushort*)(unit + UnitAbility):X3} for graphic " +
                                       $"0x{unit[UnitGraphic]:X2} (shape {Shapes[unit[UnitGraphic] * ShapeSize + 1]}): " +
                                       $"charge 0x{Table[*(ushort*)(unit + UnitAbility) * RowSize]:X2}, " +
                                       $"animation 0x{Table[*(ushort*)(unit + UnitAbility) * RowSize + 1]:X2}");
        }
        catch (Exception e)
        {
            if (_failed++ < 3)
                _game.Log.Error($"ability looks: {e.Message}");
        }
        _setup(unit);
    }
}
