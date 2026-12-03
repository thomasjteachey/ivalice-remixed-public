using System.Diagnostics;
using System.Runtime.InteropServices;
using EventInstructionUpgrade.Interfaces;

namespace IvaliceRemixed.Patches;

/// <summary>
/// ReMixed's waits on its text, counted as the PS1 counts them. Its events time a gesture or the next speaker to a line
/// with vanilla's 0x7E on variable 0x57 (ZERO it, MESSAGE, then wait for a value): on the PS1 that variable counts the
/// characters the boxes have typed, spaces left out, and stands still while no box types (seen in the PS1 emulator, Grogh
/// Heights' second scene: 21 for the knight's "You cannot truly expect—", 0x30 just as his "…to hinder ou" typed). The
/// remaster's 0x7E (0x242A08) reads a frame count instead: its wait state's +0x10, which its main loop (0x210AF0) adds
/// 1 to each frame while +0x14 is clear, the event's ZERO of variable 0x57 sets to 0, and a box clears +0x14 once it
/// has opened (0x22284C). Its boxes type a character a frame or slower, spaces too, so ReMixed's waits ended early by a
/// different amount on each line and at each Dialogue Display Speed; a line the next MESSAGE replaces in the same box
/// (the remaster has no boxes over each other, as the PS1 has) was cut off before its last words (a tester:
/// Grogh Heights' knight).
/// <para>Here, while a line of ReMixed's types (a box opened by one of its events' MESSAGEs: <see cref="Observe"/>),
/// the wait state's count is the characters typed since the event's last ZERO, as the PS1's, and frames don't add to
/// it; once the line is typed in full it is <see cref="Done"/>, past any count, and frames count again. The build waits
/// for that (0x7E 57 0x8000, its LINE_DONE_WAIT) before a MESSAGE that would replace a line still typing in its box, so
/// the line shows whole and the next one comes in right after it, as on the PS1.</para>
/// </summary>
/// <remarks>
/// The hook is on the remaster's step of a box's typing (0x2F0E68, rcx the window's record): its line is at +0x208,
/// the bytes typed so far at +0x618 (a tag at a time with what follows it), and the line's length at +0x620. A box's
/// first step names a new line (its offset is not where the last step left it); the line is ReMixed's when one of
/// ReMixed's MESSAGEs (or a swap of a line into a box, 0x51) ran in the last <see cref="PendingMs"/> and no other line
/// took it. Other boxes (the remaster's own events, a battle's) keep the frame count.
/// </remarks>
internal static unsafe class TextProgress
{
    // 0x2F0E68: mov [rsp+0x10], rbx; push rdi; sub rsp, 0x20; movsxd r8, [rcx+0x618]; lea rbx, [rcx+0x208];
    // add rbx, r8; mov rdi, rcx; cmp byte [rbx], '<'; jne.
    internal const string StepPattern =
        "48 89 5C 24 10 57 48 83 EC 20 4C 63 81 18 06 00 00 48 8D 99 08 02 00 00 49 03 D8 48 8B F9 80 3B 3C 75";
    // In 0x7E's wait (0x242A08 + 0x14): movzx eax, [rcx+1]; xor ebp, ebp; mov rbx, [the wait state]; ... cmp edi, 0x57;
    // jne; mov [rbx+0x15], bpl.
    internal const string WaitPattern =
        "0F B6 41 01 33 ED 48 8B 1D ?? ?? ?? ?? 66 C1 E0 08 0F BF F8 0F B6 01 0B F8 0F B6 41 03 66 C1 E0 08 0F BF F0 " +
        "0F B6 41 02 0B F0 83 FF 57 75 ?? 40 88 6B 15";

    internal const int Line = 0x208, Typed = 0x618, Length = 0x620, LineBytes = 0x207;
    internal const int Count = 0x10, Held = 0x14;
    internal const int TextVariable = 0x57;
    /// <summary>The count once a line is typed in full: past any a line reaches, and 0x7FFF frames short of carrying
    /// round (frames count on from it), so the build's 0x7E 57 0x8000 (0xFFFF8000, sign-extended) waits for it.</summary>
    internal const uint Done = 0xFFFF8000;
    /// <summary>How long after one of ReMixed's MESSAGEs a box's new line is taken for its line.</summary>
    internal const int PendingMs = 3000;
    /// <summary>A line not stepped for this long has stopped typing (closed or replaced before its end).</summary>
    internal const int StalledMs = 200;

    private const byte Message = 0x10, Swap = 0x51, Zero = 0xBE, Wait = 0x7E;
    /// <summary>The build's wait for a whole line (LINE_DONE_WAIT: 0x7E 57 00 00 80).</summary>
    internal const int LineDone = 0x8000;

    private struct Box
    {
        public nint Record;
        public int After, Glyphs;
        public bool Remixed, Typing;
        public long Started, Stepped, StartFrame;
    }

    private static Log _log = null!;
    private static delegate* unmanaged<nint, void> _step;
    private static nint* _state;
    private static readonly Box[] Boxes = new Box[8];
    private static int _pending, _sinceZero;
    private static long _pendingAt, _lastDone, _lastDoneFrame;
    private static bool _failed;

    /// <summary>Where the typing step and the wait state's pointer are, for the offline check.</summary>
    internal static nint StepAt, StateAt;

    public static void Install(Game game, IEventInstructions api)
    {
        _log = game.Log;
        StateAt = GameImage.Rip(game.Image.FindUnique(WaitPattern) + 6, 3, 7);
        _state = (nint*)StateAt;
        StepAt = game.Image.FindUnique(StepPattern);
        _step = (delegate* unmanaged<nint, void>)game.Hooks.Hook(
            StepAt, (nint)(delegate* unmanaged<nint, void>)&OnStep, "a box's typing step");
        api.AddStepObserver(at => Observe((byte*)at));
        _log.Info("text progress: ReMixed's waits on its text count its typed characters, as the PS1's do");
    }

    /// <summary>One of ReMixed's instructions, before it runs: a MESSAGE or a swap into a box makes the next new line
    /// ReMixed's (while its box opens, frames don't count: the remaster's box holds them, as the PS1's count stands still
    /// then); a ZERO of variable 0x57 starts the count again, and with no line of ReMixed's typing or about to, frames
    /// count as the remaster has them (nothing the event waits for would type); the build's wait for a whole line ends at
    /// once with none typing.</summary>
    internal static void Observe(byte* at)
    {
        var now = Stopwatch.GetTimestamp();
        var state = _state == null ? 0 : *_state;
        switch (at[0])
        {
            case Message:
            case Swap when (at[2] | at[3] << 8) != 0xFFFF:
                if (!Pending(now))
                    _pending = 0;
                _pending++;
                _pendingAt = now;
                break;
            case Zero when at[1] == TextVariable && at[2] == 0:
                _sinceZero = 0;
                if (state != 0 && !AnyTyping(-1, now) && !Pending(now))
                    *(byte*)(state + Held) = 0;
                break;
            case Wait when at[1] == TextVariable && at[2] == 0 && (at[3] | at[4] << 8) == LineDone:
                if (state != 0 && !AnyTyping(-1, now) && !Pending(now))
                    *(uint*)(state + Count) = Done; // the line it waits for is typed already
                break;
        }
    }

    private static bool Pending(long now) => _pending > 0 && Elapsed(_pendingAt, now) <= PendingMs;

    [UnmanagedCallersOnly]
    private static void OnStep(nint record)
    {
        var before = *(int*)(record + Typed);
        _step(record);
        if (_failed)
            return;
        try
        {
            Stepped(record, before);
        }
        catch (Exception e)
        {
            _failed = true;
            _log.Error($"text progress: stopped counting ({e.Message})");
        }
    }

    private static void Stepped(nint record, int before)
    {
        var now = Stopwatch.GetTimestamp();
        var slot = Slot(record);
        ref var box = ref Boxes[slot];
        var after = *(int*)(record + Typed);
        var length = (long)*(ulong*)(record + Length);
        var line = (byte*)(record + Line);
        if (box.Record != record || before != box.After)
        {
            var remixed = Pending(now);
            if (remixed)
                _pending--;
            var frame = FastForwardToggle.Frames;
            box = new Box { Record = record, Remixed = remixed, Typing = true, Started = now, StartFrame = frame };
            if (remixed)
                _log.Info($"text progress: \"{Shown(line, (int)Math.Min(length, LineBytes), 32, false)}\" starts typing, " +
                          (_lastDone == 0 ? "the first line" : $"{Elapsed(_lastDone, now)} ms ({frame - _lastDoneFrame} frames) " +
                                                                "after the last line was typed in full"));
        }
        box.After = after;
        box.Stepped = now;
        if (!box.Remixed || !box.Typing)
            return;
        var state = *_state;
        if (state == 0)
            return;
        var glyphs = Glyphs(line, Math.Min(after, LineBytes));
        if (glyphs > box.Glyphs)
            _sinceZero += glyphs - box.Glyphs;
        box.Glyphs = glyphs;
        *(byte*)(state + Held) = 1;
        *(uint*)(state + Count) = (uint)_sinceZero;
        if (after < length)
            return;
        box.Typing = false;
        _lastDone = now;
        _lastDoneFrame = FastForwardToggle.Frames;
        _log.Info($"text progress: \"{Shown(line, (int)Math.Min(length, LineBytes), 32, true)}\" typed in full, " +
                  $"{glyphs} characters in {Elapsed(box.Started, now)} ms ({_lastDoneFrame - box.StartFrame} frames)");
        if (AnyTyping(slot, now))
            return;
        *(uint*)(state + Count) = Done;
        *(byte*)(state + Held) = 0;
    }

    private static int Slot(nint record)
    {
        var free = -1;
        for (var i = 0; i < Boxes.Length; i++)
        {
            if (Boxes[i].Record == record)
                return i;
            if (free < 0 && Boxes[i].Record == 0)
                free = i;
        }
        if (free >= 0)
            return free;
        var oldest = 0;
        for (var i = 1; i < Boxes.Length; i++)
            if (Boxes[i].Stepped < Boxes[oldest].Stepped)
                oldest = i;
        Boxes[oldest] = default;
        return oldest;
    }

    private static bool AnyTyping(int except, long now)
    {
        for (var i = 0; i < Boxes.Length; i++)
            if (i != except && Boxes[i].Remixed && Boxes[i].Typing && Elapsed(Boxes[i].Stepped, now) < StalledMs)
                return true;
        return false;
    }

    /// <summary>The characters in the first <paramref name="count"/> bytes of a line, as the PS1 counts them: its tags
    /// (&lt;…&gt;) and spaces left out, a character a UTF-8 sequence.</summary>
    internal static int Glyphs(byte* line, int count)
    {
        var glyphs = 0;
        for (var i = 0; i < count && line[i] != 0; i++)
        {
            var b = line[i];
            if (b == (byte)'<' && TagEnd(line, i, count) is var end and > 0)
            {
                i = end;
                continue;
            }
            if (b is (byte)' ' or (byte)'\n' or (byte)'\r' or (byte)'\t' || (b & 0xC0) == 0x80)
                continue;
            glyphs++;
        }
        return glyphs;
    }

    private static int TagEnd(byte* line, int at, int count)
    {
        for (var i = at + 1; i < count && i < at + 64; i++)
        {
            var b = line[i];
            if (b == (byte)'>')
                return i > at + 1 ? i : -1;
            if (b is 0 or (byte)'<' or (byte)' ' or (byte)'\n')
                return -1;
        }
        return -1;
    }

    /// <summary>A line's first (or last) <paramref name="most"/> characters, its tags left out, for the log.</summary>
    private static string Shown(byte* line, int count, int most, bool last)
    {
        var text = new List<byte>(count);
        for (var i = 0; i < count && line[i] != 0; i++)
        {
            if (line[i] == (byte)'<' && TagEnd(line, i, count) is var end and > 0)
            {
                i = end;
                continue;
            }
            text.Add(line[i]);
        }
        var s = System.Text.Encoding.UTF8.GetString(text.ToArray()).Replace('\n', ' ');
        if (s.Length <= most)
            return s;
        return last ? "…" + s[^most..] : s[..most] + "…";
    }

    private static long Elapsed(long from, long to) => (to - from) * 1000 / Stopwatch.Frequency;
}
