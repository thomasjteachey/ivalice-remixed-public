namespace IvaliceRemixed;

/// <summary>
/// A hook stub that keeps every scratch register a caller might keep across the hooked function: r8, r9, r10, r11
/// and xmm0–5. <see cref="Stub.KeepingRegisters"/> keeps r10, r11 and xmm0–5 only, which is enough when the hooked
/// function takes r8 and r9 as arguments and its callers expect them gone; a leaf function that takes fewer arguments
/// and doesn't touch r8 or r9 can have callers that keep loop state in them across the call (the errand picker's
/// units, 0x2EE37C: one caller counts in r8 and r9, another indexes in r8). Check a hook with ExeTool's liveregs.
/// </summary>
internal static unsafe class ScratchStub
{
    /// <summary>
    /// A stub that calls <paramref name="managed"/> with rcx, rdx, r8 and r9 as they came, returns its rax, and keeps
    /// r8–r11 and xmm0–5. For functions of up to four register arguments. Placed within a rel32 call of
    /// <paramref name="near"/> (the hooked function).
    /// </summary>
    public static nint Keeping(nint managed, nint near)
    {
        var code = new List<byte>
        {
            0x41, 0x50, 0x41, 0x51, 0x41, 0x52, 0x41, 0x53, // push r8, r9, r10, r11
            0x48, 0x81, 0xEC, 0x88, 0x00, 0x00, 0x00,       // sub rsp, 0x88: shadow space, xmm0–5, alignment
        };
        Stub.SaveXmm(code, 0x20);
        code.AddRange([0x48, 0xB8]); // mov rax, managed
        code.AddRange(BitConverter.GetBytes((ulong)managed));
        code.AddRange([0xFF, 0xD0]); // call rax
        Stub.RestoreXmm(code, 0x20);
        code.AddRange(
        [
            0x48, 0x81, 0xC4, 0x88, 0x00, 0x00, 0x00,       // add rsp, 0x88
            0x41, 0x5B, 0x41, 0x5A, 0x41, 0x59, 0x41, 0x58, // pop r11, r10, r9, r8
            0xC3,                                           // ret, with the C# function's result in rax
        ]);
        var stub = GameImage.AllocateCodeNear(near, code.Count);
        code.ToArray().CopyTo(new Span<byte>(stub, code.Count));
        return (nint)stub;
    }
}
