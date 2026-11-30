using System.Runtime.InteropServices;

namespace IvaliceRemixed.Patches;

/// <summary>
/// ReMixed's split formations (EVENT/ATTACK.OUT 0x801C4994, the formation screen's Start): vanilla refuses to start while
/// the current group has no unit deployed; ReMixed tests the deployed count plus the group's index, so in a battle with
/// two groups (var 0x34 = 2) the second can be left empty. Installed by <see cref="Rules"/> with "formation-split".
/// </summary>
/// <remarks>
/// The remaster's formation screen (0x2FC870) tests the deployed count (r12d) at 0x2FD230 (test r12d, r12d; jne to the
/// start, else message 0x900B). Those 9 bytes jump to a stub that ORs in the group's index (the dword the start
/// compares with var 0x34 − 1 at 0x2FD432); both are at least 0, so OR gives ReMixed's sum's zero test. It applies to the
/// remaster's own split battles too, as ReMixed's does to vanilla's.
/// <para>The remaster's own formation screen (its GenerateAttackTeamManager) asks its own question on Start (0x1EE890):
/// with two groups and none placed in the second, it refuses (messages 0x79 and 0x7C) unless every unit that can be
/// placed is in the first, so a mission wouldn't start with its second group empty (the harness placed one there,
/// TESTING.md). Its jne past that refusal (0x1EE928) becomes a jmp: the first group still has to have a unit
/// (message 0x78), as ReMixed's sum does on the first group.</para>
/// <para>Flag 0x1FF is "Ramza is required" to both (the battle events of both set it): the remaster's formation, as it
/// opens (0x1EF0D8), places the list's entry for roster slot 0 by itself, Start refuses until slot 0's unit is placed
/// (0x1EE890: 2, message 0x68) and that unit can't be taken off. ReMixed's formation asks instead for the units of
/// its preset group (BATTLE 0x801606DC, by the formation's +9) that aren't away (roster +0xD0 &amp; 0x0F): in Beowulf's
/// arc, after the camp by Lionel's answer 3, Ramza is away (+0xD0 2) and the gate's formation (0x09D) opens on
/// Beowulf and Reis alone (seen on the PS1, 2026-11-29). The remaster lists no unit on an errand (+0x11E), so with
/// Ramza away its search for slot 0 found none, it placed another unit in his place (Reis, whom the player then
/// didn't find in the list) and Start never commenced (a tester on 0.9.54; the laptop the same day). So the
/// formation's setup (0x1EE9B4, hooked) clears flag 0x1FF while roster slot 0's unit is away or the slot is empty:
/// nobody is asked for whom the player can't place.</para>
/// </remarks>
internal static unsafe class FormationStart
{
    public const int StubSize = 48;
    /// <summary>The remaster's "Ramza is required" flag, and roster slot 0's id (0xFF empty) and errand byte.</summary>
    internal const int LeaderRequired = 0x1FF, RosterId = 1, RosterErrand = 0x11E;
    /// <summary>0x1EE9B4, the formation's setup (rcx the formation): its prologue, then the event variables put aside
    /// at its +0x68.</summary>
    internal const string SetupPattern =
        "48 89 5C 24 08 48 89 74 24 10 48 89 7C 24 18 55 41 54 41 55 41 56 41 57 48 8B EC 48 83 EC 50 " +
        "BA 08 00 00 00 48 8D 41 68 4C 8B F1";
    private static delegate* unmanaged<nint, long> _setup;
    private static byte* _roster;
    private static Log? _log;
    private static int _kept;
    internal static nint SetupAt { get; private set; }

    /// <summary>Whether a formation can't place roster slot 0's unit: the slot empty, or its unit away on an
    /// errand.</summary>
    internal static bool LeaderUnavailable(byte* roster) => roster[RosterId] == 0xFF || roster[RosterErrand] != 0;

    [UnmanagedCallersOnly]
    private static long Setup(nint formation)
    {
        var restore = 0;
        try
        {
            var group = PresetGroups.Prepare(formation);
            var required = Nemesis.GetVariable != null ? Nemesis.GetVariable(LeaderRequired) : 0;
            if (_roster != null && Nemesis.SetVariable != null && LeaderUnavailable(_roster) && required != 0)
            {
                Nemesis.SetVariable(LeaderRequired, 0, 0);
                // A formation of ReMixed's naming a preset group asks for that group instead (PresetGroups): the flag
                // is cleared for the setup only (with it set and the leader unlisted, the setup's list lost its last
                // unit: Reis at Lionel's gate after the camp's answer 3, seen on the laptop 2026-11-29), and put back.
                if (group)
                    restore = required;
                _log?.Info($"formation: roster slot 0's unit is {(_roster[RosterId] == 0xFF ? "missing" : $"away (errand 0x{_roster[RosterErrand]:X2})")}, "
                           + (group ? "so the setup doesn't ask for it (flag 0x1FF cleared for the setup)"
                                    : "so it isn't asked for (flag 0x1FF cleared)"));
            }
        }
        catch (Exception e)
        {
            _log?.Error($"formation: the leader check: {e.Message}");
        }
        var result = _setup(formation);
        if (restore != 0)
        {
            try
            {
                // Live, and in the formation's copy of the variables (+0x68, which "Commence battle?" puts back), so a
                // retry's formation names the group again.
                Nemesis.SetVariable(LeaderRequired, restore, 0);
                SaveOptions.WriteIn(formation + _kept, LeaderRequired, restore);
            }
            catch (Exception e)
            {
                _log?.Error($"formation: putting flag 0x1FF back: {e.Message}");
            }
        }
        return result;
    }

    /// <summary>For the offline check: the site, the group index and the stub.</summary>
    internal static nint At { get; private set; }
    internal static int* Group { get; private set; }
    internal static nint Stub { get; private set; }

    /// <summary>The remaster's own Start check: after the second group's count (call 0x1EE830 with group 1), test eax, eax;
    /// jne to the commence (75 24, made EB 24); then the refusal unless +0x724 equals the first group's count.</summary>
    internal const string SecondGroupTest = "41 8B D7 E8 ?? ?? ?? ?? 85 C0 75 24 8B 83 24 07 00 00 3B C5 74 1A";
    internal const int SecondGroupJump = 10;
    internal static nint SecondGroupAt { get; private set; }

    public static void Install(Game game)
    {
        var test = game.Image.FindUnique(SecondGroupTest) + SecondGroupJump;
        if (*(byte*)test != 0x75)
            throw new InvalidDataException("the formation's Start check isn't laid out as this DLL expects");
        GameImage.WriteCode(test, [0xEB]);
        SecondGroupAt = test;
        // xor ebx, ebx; test r12d, r12d; jne start; mov r11, [rsp+0x20]; lea edi, [rbx+0xD]; mov eax, 0xFFFF900B.
        var site = game.Image.FindUnique("33 DB 45 85 E4 0F 85 ?? ?? ?? ?? 4C 8B 5C 24 20 8D 7B 0D B8 0B 90 FF FF") + 2;
        var start = GameImage.Rip(site + 3, 2, 6);
        // The start: eax = var 0x34; dec eax; mov [..], 0x85; cmp eax, [the group's index].
        ReadOnlySpan<byte> head = [0x8B, 0x05];
        if (!new ReadOnlySpan<byte>((void*)start, 2).SequenceEqual(head) || ((byte*)start)[6] != 0xFF
            || ((byte*)start)[18] != 0x3B || ((byte*)start)[19] != 0x05)
            throw new InvalidDataException("the formation screen's start isn't laid out as this DLL expects");
        var group = (int*)GameImage.Rip(start + 18, 2, 6);
        var stub = GameImage.AllocateCodeNear(site, StubSize);
        WriteStub(stub, group, start, site + 9);
        var jump = new byte[9];
        Array.Fill(jump, (byte)0x90);
        jump[0] = 0xE9;
        BitConverter.GetBytes(checked((int)((nint)stub - (site + 5)))).CopyTo(jump, 1);
        GameImage.WriteCode(site, jump);
        At = site;
        Group = group;
        Stub = (nint)stub;
        _log = game.Log;
        _roster = OldGuests.FindRoster(game.Image);
        SetupAt = game.Image.FindUnique(SetupPattern);
        _setup = (delegate* unmanaged<nint, long>)game.Hooks.Hook(
            SetupAt, (nint)(delegate* unmanaged<nint, long>)&Setup, "the formation's setup");
        _kept = RevealTreasures.FindKept(game.Image);
        PresetGroups.Install(game, _roster);
    }

    /// <summary>The stub: eax = the group's index | r12d (the deployed count); non-zero to <paramref name="start"/>.</summary>
    internal static void WriteStub(byte* stub, int* group, nint start, nint refuse)
    {
        var code = new List<byte> { 0x48, 0xB8 };                  // mov rax, group
        code.AddRange(BitConverter.GetBytes((long)group));
        code.AddRange([0x8B, 0x00]);                               // mov eax, [rax]
        code.AddRange([0x41, 0x0B, 0xC4]);                         // or eax, r12d
        code.AddRange([0x74, 0x0E]);                               // jz refuse
        code.AddRange([0xFF, 0x25, 0, 0, 0, 0]);                   // jmp [rip+0] → start
        code.AddRange(BitConverter.GetBytes((long)start));
        code.AddRange([0xFF, 0x25, 0, 0, 0, 0]);                   // refuse: jmp [rip+0] → back
        code.AddRange(BitConverter.GetBytes((long)refuse));
        if (code.Count > StubSize)
            throw new InvalidOperationException("the formation start stub is too big");
        code.ToArray().CopyTo(new Span<byte>(stub, code.Count));
    }
}
