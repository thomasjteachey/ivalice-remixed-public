using System.Runtime.InteropServices;

namespace IvaliceRemixed.Patches;

/// <summary>
/// Names an event slot's enhanced texture again as op 0x59 puts the slot's graphic in VRAM. Op 0x58 names the slot's
/// texture as it reads the graphic (0x233FE4: its kind 1, the graphic's texture, its palette map, the graphic), but the
/// slot stays free (0xFF) until op 0x59 takes it (0xFE). In between, a unit asked for an animation from the second part
/// of its sheet borrows the first free slot for that part (0x26C2E8, from the sprites' step), which with the enhanced
/// sprites names the slot's texture its own sprite's (kind 0); given back (0x26C4E8, as the unit goes back to an
/// animation of the first part), the slot is free again with the unit's texture still named. Op 0x59 then puts the
/// graphic's pixels in VRAM, which the PS1 draws from, but the enhanced sprites draw the graphic's frames from the
/// unit's texture: 1-A's last scene at Dorter (ReMixed's 0x119) loads Agrias's poses (0x21) into slot 0 a dozen
/// messages before its op 0x59, and with the battle's units around her she was a black shape in pieces (a tester,
/// 0.9.108). The remaster's own scenes put a graphic in VRAM right after reading it, ReMixed's often many lines later.
/// So the call that puts op 0x59's slot in VRAM (in the event update, 0x23A5DF) comes here, and after it the slot's
/// names are op 0x58's again, for the graphic op 0x58 named there.
/// </summary>
internal static unsafe class EventSlotTextures
{
    internal const int CallAt = 0x3B, SlotsAt = 0x1F, RectAt = 0x31, Kind = 1;

    /// <summary>For the offline check and TreasureArrows: the call replaced and the game's own upload it called.</summary>
    internal static nint CallSite { get; private set; }
    internal static nint Stub { get; private set; }
    internal static delegate* unmanaged<nint, nint, void> Upload { get; private set; }

    private static Log _log = null!;
    private static nint _slots, _rect;
    private static int* _kinds, _textureIds, _paletteIds, _graphics, _enabled, _textures;
    private static float* _version, _least;
    private static int _renamed, _failed;

    public static string Install(Game game)
    {
        _log = game.Log;
        var image = game.Image;
        var upload = image.FindUnique(TreasureArrows.UploadPattern);
        var call = upload + CallAt;
        if (*(byte*)call != 0xE8)
            throw new InvalidDataException("op 0x59's upload isn't the call this DLL expects");
        Upload = (delegate* unmanaged<nint, nint, void>)GameImage.Rip(call, 1, 5);
        _slots = image.ImageStart + *(int*)(upload + SlotsAt);
        _rect = image.ImageStart + *(int*)(upload + RectAt) - _slots;
        if (_rect <= 0 || _rect >= TreasureArrows.SlotBytes)
            throw new InvalidDataException("the event slots aren't laid out as this DLL expects");
        var texture = RemixedEventGraphics.TextureAt != 0
            ? RemixedEventGraphics.TextureAt : image.FindUnique(TreasureArrows.TexturePattern);
        _version = (float*)GameImage.Rip(texture, 4, 8);
        _least = (float*)GameImage.Rip(texture + 8, 3, 7);
        _enabled = (int*)GameImage.Rip(texture + 0x11, 2, 7);
        _textures = (int*)(image.ImageStart + *(int*)(texture + 0x4E));
        _textureIds = (int*)GameImage.Rip(texture + 0x52, 2, 6);
        _paletteIds = RemixedEventGraphics.PaletteIds != null
            ? RemixedEventGraphics.PaletteIds : (int*)GameImage.Rip(texture + 0x5D, 2, 6);
        _kinds = (int*)GameImage.Rip(texture + 0x63, 2, 10);
        _graphics = (int*)GameImage.Rip(texture + 0x6D, 2, 6);
        var stub = IvaliceCore.Stub.KeepingRegisters((nint)(delegate* unmanaged<nint, nint, void>)&OnUpload, -1, call);
        var patch = new byte[5];
        patch[0] = 0xE8;
        BitConverter.GetBytes(checked((int)(stub - (call + 5)))).CopyTo(patch, 1);
        GameImage.WriteCode(call, patch);
        (CallSite, Stub) = (call, stub);
        return "an event slot's enhanced texture named again for its graphic as op 0x59 puts it in VRAM (a unit that "
               + "borrowed the slot meanwhile leaves its own named)";
    }

    /// <summary>The texture names op 0x58 gives a slot for <paramref name="graphic"/>, as RemixedEventGraphics leaves
    /// them: (kind, texture, palette map).</summary>
    internal static (int Kind, int Texture, int Palette) NamesFor(int graphic, int texture) =>
        (Kind, texture, RemixedEventGraphics.StubGraphics.Contains(graphic)
            ? RemixedEventGraphics.NeutralPaletteTexture : texture + RemixedEventGraphics.PaletteDistance);

    [UnmanagedCallersOnly]
    private static void OnUpload(nint rect, nint pixels)
    {
        Upload(rect, pixels);
        try
        {
            var offset = rect - _rect - _slots;
            if (offset < 0 || offset % TreasureArrows.SlotBytes != 0 || offset / TreasureArrows.SlotBytes >= TreasureArrows.Slots
                || *_version < *_least || *_enabled == 0)
                return;
            var slot = (int)(offset / TreasureArrows.SlotBytes);
            var graphic = _graphics[slot];
            if (graphic < 0 || graphic >= 0x100)
                return;
            var (kind, texture, palette) = NamesFor(graphic, _textures[graphic]);
            if (_kinds[slot] == kind && _textureIds[slot] == texture && _paletteIds[slot] == palette)
                return;
            _log.Info($"event slot {slot}: graphic 0x{graphic:X}'s texture named again as it's put in VRAM (it was "
                      + $"kind {_kinds[slot]}, texture 0x{_textureIds[slot]:X}, palette 0x{_paletteIds[slot]:X})");
            (_kinds[slot], _textureIds[slot], _paletteIds[slot]) = (kind, texture, palette);
            _renamed++;
        }
        catch (Exception e)
        {
            if (_failed++ == 0)
                _log.Error($"event slot textures: {e.Message}");
        }
    }
}
