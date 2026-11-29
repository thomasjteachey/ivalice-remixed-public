using System.Runtime.InteropServices;

namespace IvaliceRemixed.Patches;

/// <summary>
/// ReMixed's Brave Story pages (tools/build_mod.py write_brave_story_pages): the remaster shows a person's page while its
/// UserSituation (NXD 0x5A) holds, a row of up to three checks, each a check type and its operands. The check
/// (0x0FFAF0: edx the type, r8d Index1's number, r9d Index2's number, then CheckValue1 and CheckValue2 on the stack)
/// has types for the remaster's own story counters (3-11) and, 12-16, a Persons state's departure, read through the
/// event variable reader (0x2332D8, ecx the variable); none for a Persons state's value, which is how ReMixed picks a
/// page (its events set Agrias's 0x3CE to 3 at 1-A's start). This adds type <see cref="StateIs"/>: the event
/// variable Index1 names equals Index2's number (the caller passes CheckValue1 only for types 3-11, so the state goes
/// in Index2). Installed by <see cref="Rules"/> with "brave-story-pages".
/// </summary>
internal static unsafe class BraveStoryPages
{
    internal const int StateIs = 0x40; // tools/build_mod.py BRAVE_STORY_STATE_CHECK

    /// <summary>The check (0x0FFAF0): sub rsp, 0x28; mov r10d, r9d; cmp edx, 9; ja; je; sub edx, 1; je.</summary>
    internal const string CheckPattern = "48 83 EC 28 45 8B D1 83 FA 09 0F 87 ?? ?? ?? ?? 0F 84 ?? ?? ?? ?? 83 EA 01 0F 84";
    /// <summary>Its type 16 (a departure of any kind): mov ecx, r8d; call the event variable reader; add eax, -0xC;
    /// cmp eax, 3.</summary>
    internal const string ReaderCallPattern = "41 8B C8 E8 ?? ?? ?? ?? 83 C0 F4 83 F8 03";

    internal static nint CheckAt { get; private set; }
    internal static nint ReaderAt { get; private set; }
    private static delegate* unmanaged<nint, int, int, int, int, int, byte> _check; // the original
    private static delegate* unmanaged<int, int> _variable;
    private static Log _log = null!;
    private static int _failed;

    public static string Install(Game game)
    {
        _log = game.Log;
        CheckAt = game.Image.FindUnique(CheckPattern);
        ReaderAt = GameImage.Rip(game.Image.FindUnique(ReaderCallPattern) + 3, 1, 5);
        _variable = (delegate* unmanaged<int, int>)ReaderAt;
        _check = (delegate* unmanaged<nint, int, int, int, int, int, byte>)game.Hooks.Hook(
            CheckAt, (nint)(delegate* unmanaged<nint, int, int, int, int, int, byte>)&Check, "a UserSituation check");
        return $"Brave Story's pages by ReMixed's Persons states (check type 0x{StateIs:X})";
    }

    /// <summary>For the offline check and the hook: a check of type <see cref="StateIs"/>.</summary>
    internal static bool StateHolds(int variable, int state) => _variable(variable) == state;

    [UnmanagedCallersOnly]
    private static byte Check(nint context, int type, int index, int index2, int value, int value2)
    {
        if (type == StateIs)
        {
            try
            {
                return StateHolds(index, index2) ? (byte)1 : (byte)0;
            }
            catch (Exception e)
            {
                if (Interlocked.Exchange(ref _failed, 1) == 0)
                    _log.Error($"brave story pages: {e.Message}");
                return 0;
            }
        }
        return _check(context, type, index, index2, value, value2);
    }
}
