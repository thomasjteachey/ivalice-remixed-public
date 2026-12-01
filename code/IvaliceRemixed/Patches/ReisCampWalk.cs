using System.Runtime.InteropServices;
using EventInstructionUpgrade.Interfaces;

namespace IvaliceRemixed.Patches;

/// <summary>
/// During option two at Beowulf's camp, the PS1 fades Reis's standing offset over the first 80 frames of her walk.
/// The remaster's SpriteMove and WalkTo share +0x6C. Move the offset out of that vector before WalkTo and add it
/// back to the sprite position used by the renderer, including its depth calculation.
/// </summary>
internal static unsafe class ReisCampWalk
{
    private const uint BeginRoutine = 0xCE;  // ReMixed's routine address, used by the camp script's 0xCF.
    private const int CampEvent = 469, Reis = 0x0F, FadeFrames = 80, Motion = 0x6C;
    private static delegate* unmanaged<int, byte, int> _eventActor;
    private static delegate* unmanaged<ushort, byte*> _findSprite;
    private static delegate* unmanaged<short*, byte*, void> _position;
    private static uint* _frame;
    private static byte* _sprite;
    private static uint _started;
    private static short _x, _y, _z;
    private static Log _log = null!;

    public static void Install(Game game, IEventInstructions api)
    {
        var image = game.Image;
        _log = game.Log;
        var resolve = image.FindUnique(
            "0F B6 01 66 41 C1 E0 08 66 44 0B C0 41 0F BF C8 E8 ?? ?? ?? ?? 4C 63 F0 44 89 75 F7 41 81 FE D0 07 00 00");
        _eventActor = (delegate* unmanaged<int, byte, int>)GameImage.Rip(resolve + 16, 1, 5);
        _findSprite = (delegate* unmanaged<ushort, byte*>)image.FindUnique(
            "48 8B 15 ?? ?? ?? ?? EB 0C 0F B6 42 08 66 3B C1 74 0B 48 8B 12 48 85 D2");
        // The frame counter advanced immediately before the battle task scheduler.
        var tick = image.FindUnique("44 01 35 ?? ?? ?? ?? 8B D8 89 1D ?? ?? ?? ?? E8 ?? ?? ?? ?? B9 7F 01 00 00");
        _frame = (uint*)GameImage.Rip(tick, 3, 7);
        var position = image.FindUnique(
            "48 89 5C 24 08 48 89 74 24 10 48 89 7C 24 18 0F B7 72 70 0F B7 5A 60 0F B7 7A 50");
        _position = (delegate* unmanaged<short*, byte*, void>)position;
        // Only turn the calls in the sprite draw (0x26D200) and depth calculation (0x26D9C8).
        // Other position readers, including the ones that keep RDX across the native leaf, still call it directly.
        int[] renderCalls = [0x26D39C, 0x26D41B, 0x26D508, 0x26D514, 0x26D689, 0x26D7FB, 0x26D87C, 0x26DAAE];
        foreach (var rva in renderCalls)
        {
            var call = image.ImageStart + rva;
            if (*(byte*)call != 0xE8 || GameImage.Rip(call, 1, 5) != position)
                throw new InvalidDataException($"unexpected sprite position reader at 0x{rva:X}");
        }
        var detour = Stub.KeepingRegisters((nint)(delegate* unmanaged<short*, byte*, void>)&Position, near: position);
        Span<byte> patch = [0xE8, 0, 0, 0, 0];
        foreach (var rva in renderCalls)
        {
            var call = image.ImageStart + rva;
            BitConverter.TryWriteBytes(patch[1..], checked((int)(detour - (call + 5))));
            GameImage.WriteCode(call, patch);
        }
        api.AddRoutine(BeginRoutine, Begin);
    }

    private static void Begin()
    {
        _sprite = null;
        if (RemixedScenarios.RunningEvent == null || *RemixedScenarios.RunningEvent != CampEvent)
            return;
        var sprite = _findSprite((ushort)_eventActor(Reis, 0));
        if (sprite == null)
            return;

        var motion = (short*)(sprite + Motion);
        (_x, _y, _z) = (motion[0], motion[1], motion[2]);
        motion[0] = motion[1] = motion[2] = 0;
        _started = *_frame;
        _sprite = sprite;
        Tracer.Line(_log, $"Reis camp walk: fading offset ({_x}, {_y}, {_z}) over {FadeFrames} frames");
    }

    [UnmanagedCallersOnly]
    private static void Position(short* result, byte* sprite)
    {
        _position(result, sprite);
        if (sprite != _sprite || *RemixedScenarios.RunningEvent != CampEvent)
            return;
        var elapsed = unchecked(*_frame - _started);
        if (elapsed >= FadeFrames)
            return;

        var remaining = FadeFrames - (int)elapsed;
        result[0] += (short)(_x * remaining / FadeFrames);
        result[1] += (short)(_y * remaining / FadeFrames);
        result[2] += (short)(_z * remaining / FadeFrames);
    }
}
