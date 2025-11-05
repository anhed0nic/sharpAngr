using Microsoft.Extensions.Logging;

namespace SharpAngr.Core.Architecture;

/// <summary>
/// AMD64 (x86-64) architecture implementation
/// </summary>
public class Amd64Architecture : IArchitecture
{
    public string Name => "AMD64";
    public int Bits => 64;
    public bool BigEndian => false;
    public int InstructionAlignment => 1;
    public string ProgramCounterName => "rip";
    public string StackPointerName => "rsp";
    public string? BasePointerName => "rbp";
    public int StackAlignment => 16; // AMD64 requires 16-byte stack alignment

    private static readonly string[] _registerNames = new[]
    {
        // General purpose registers (64-bit)
        "rax", "rbx", "rcx", "rdx", "rsi", "rdi", "rsp", "rbp",
        "r8", "r9", "r10", "r11", "r12", "r13", "r14", "r15",
        
        // 32-bit variants
        "eax", "ebx", "ecx", "edx", "esi", "edi", "esp", "ebp",
        "r8d", "r9d", "r10d", "r11d", "r12d", "r13d", "r14d", "r15d",
        
        // 16-bit variants
        "ax", "bx", "cx", "dx", "si", "di", "sp", "bp",
        "r8w", "r9w", "r10w", "r11w", "r12w", "r13w", "r14w", "r15w",
        
        // 8-bit variants
        "al", "bl", "cl", "dl", "sil", "dil", "spl", "bpl",
        "ah", "bh", "ch", "dh",
        "r8b", "r9b", "r10b", "r11b", "r12b", "r13b", "r14b", "r15b",
        
        // Instruction pointer
        "rip", "eip", "ip",
        
        // Flags register
        "rflags", "eflags", "flags",
        
        // Segment registers
        "cs", "ds", "es", "fs", "gs", "ss",
        
        // XMM registers (SSE)
        "xmm0", "xmm1", "xmm2", "xmm3", "xmm4", "xmm5", "xmm6", "xmm7",
        "xmm8", "xmm9", "xmm10", "xmm11", "xmm12", "xmm13", "xmm14", "xmm15",
        
        // YMM registers (AVX)
        "ymm0", "ymm1", "ymm2", "ymm3", "ymm4", "ymm5", "ymm6", "ymm7",
        "ymm8", "ymm9", "ymm10", "ymm11", "ymm12", "ymm13", "ymm14", "ymm15"
    };

    private static readonly Dictionary<string, int> _registerSizes = new()
    {
        // 64-bit registers
        ["rax"] = 8, ["rbx"] = 8, ["rcx"] = 8, ["rdx"] = 8, ["rsi"] = 8, ["rdi"] = 8, ["rsp"] = 8, ["rbp"] = 8,
        ["r8"] = 8, ["r9"] = 8, ["r10"] = 8, ["r11"] = 8, ["r12"] = 8, ["r13"] = 8, ["r14"] = 8, ["r15"] = 8,
        ["rip"] = 8, ["rflags"] = 8,
        
        // 32-bit registers
        ["eax"] = 4, ["ebx"] = 4, ["ecx"] = 4, ["edx"] = 4, ["esi"] = 4, ["edi"] = 4, ["esp"] = 4, ["ebp"] = 4,
        ["r8d"] = 4, ["r9d"] = 4, ["r10d"] = 4, ["r11d"] = 4, ["r12d"] = 4, ["r13d"] = 4, ["r14d"] = 4, ["r15d"] = 4,
        ["eip"] = 4, ["eflags"] = 4,
        
        // 16-bit registers
        ["ax"] = 2, ["bx"] = 2, ["cx"] = 2, ["dx"] = 2, ["si"] = 2, ["di"] = 2, ["sp"] = 2, ["bp"] = 2,
        ["r8w"] = 2, ["r9w"] = 2, ["r10w"] = 2, ["r11w"] = 2, ["r12w"] = 2, ["r13w"] = 2, ["r14w"] = 2, ["r15w"] = 2,
        ["ip"] = 2, ["flags"] = 2,
        
        // 8-bit registers
        ["al"] = 1, ["bl"] = 1, ["cl"] = 1, ["dl"] = 1, ["sil"] = 1, ["dil"] = 1, ["spl"] = 1, ["bpl"] = 1,
        ["ah"] = 1, ["bh"] = 1, ["ch"] = 1, ["dh"] = 1,
        ["r8b"] = 1, ["r9b"] = 1, ["r10b"] = 1, ["r11b"] = 1, ["r12b"] = 1, ["r13b"] = 1, ["r14b"] = 1, ["r15b"] = 1,
        
        // Segment registers
        ["cs"] = 2, ["ds"] = 2, ["es"] = 2, ["fs"] = 2, ["gs"] = 2, ["ss"] = 2,
        
        // XMM registers
        ["xmm0"] = 16, ["xmm1"] = 16, ["xmm2"] = 16, ["xmm3"] = 16, ["xmm4"] = 16, ["xmm5"] = 16, ["xmm6"] = 16, ["xmm7"] = 16,
        ["xmm8"] = 16, ["xmm9"] = 16, ["xmm10"] = 16, ["xmm11"] = 16, ["xmm12"] = 16, ["xmm13"] = 16, ["xmm14"] = 16, ["xmm15"] = 16,
        
        // YMM registers
        ["ymm0"] = 32, ["ymm1"] = 32, ["ymm2"] = 32, ["ymm3"] = 32, ["ymm4"] = 32, ["ymm5"] = 32, ["ymm6"] = 32, ["ymm7"] = 32,
        ["ymm8"] = 32, ["ymm9"] = 32, ["ymm10"] = 32, ["ymm11"] = 32, ["ymm12"] = 32, ["ymm13"] = 32, ["ymm14"] = 32, ["ymm15"] = 32
    };

    public IReadOnlyList<string> RegisterNames => _registerNames;

    public int GetRegisterSize(string registerName)
    {
        if (_registerSizes.TryGetValue(registerName.ToLowerInvariant(), out int size))
        {
            return size;
        }
        throw new ArgumentException($"Unknown register: {registerName}");
    }

    public bool IsValidRegister(string registerName)
    {
        return _registerSizes.ContainsKey(registerName.ToLowerInvariant());
    }
}