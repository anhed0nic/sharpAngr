using System.Numerics;

namespace SharpAngr.Core.Common;

/// <summary>
/// Represents a single instruction in the binary
/// </summary>
public class Instruction
{
    /// <summary>
    /// Address of this instruction
    /// </summary>
    public BigInteger Address { get; }
    
    /// <summary>
    /// Size of this instruction in bytes
    /// </summary>
    public int Size { get; }
    
    /// <summary>
    /// Raw bytes of this instruction
    /// </summary>
    public byte[] Bytes { get; }
    
    /// <summary>
    /// Mnemonic of the instruction (e.g., "mov", "jmp", "call")
    /// </summary>
    public string Mnemonic { get; }
    
    /// <summary>
    /// Operands of the instruction
    /// </summary>
    public string[]? Operands { get; }
    
    /// <summary>
    /// Full disassembly string
    /// </summary>
    public string DisassemblyString { get; }
    
    /// <summary>
    /// Whether this instruction is a branch (jump/call)
    /// </summary>
    public bool IsBranch { get; }
    
    /// <summary>
    /// Whether this instruction is a call
    /// </summary>
    public bool IsCall { get; }
    
    /// <summary>
    /// Whether this instruction is a return
    /// </summary>
    public bool IsReturn { get; }
    
    /// <summary>
    /// Whether this instruction is a conditional branch
    /// </summary>
    public bool IsConditionalBranch { get; }
    
    /// <summary>
    /// Whether this instruction is an unconditional branch
    /// </summary>
    public bool IsUnconditionalBranch { get; }
    
    /// <summary>
    /// Target address for direct branches (if known and concrete)
    /// </summary>
    public BigInteger? BranchTarget { get; }
    
    /// <summary>
    /// Whether this instruction modifies the stack pointer
    /// </summary>
    public bool ModifiesStackPointer { get; }

    public Instruction(
        BigInteger address,
        int size,
        byte[] bytes,
        string mnemonic,
        string[]? operands = null,
        string? disassemblyString = null,
        bool isBranch = false,
        bool isCall = false,
        bool isReturn = false,
        bool isConditionalBranch = false,
        BigInteger? branchTarget = null,
        bool modifiesStackPointer = false)
    {
        Address = address;
        Size = size;
        Bytes = bytes;
        Mnemonic = mnemonic;
        Operands = operands;
        DisassemblyString = disassemblyString ?? $"{mnemonic} {string.Join(", ", operands ?? Array.Empty<string>())}";
        IsBranch = isBranch;
        IsCall = isCall;
        IsReturn = isReturn;
        IsConditionalBranch = isConditionalBranch;
        IsUnconditionalBranch = isBranch && !isConditionalBranch && !isCall;
        BranchTarget = branchTarget;
        ModifiesStackPointer = modifiesStackPointer;
    }
    
    /// <summary>
    /// Get the next instruction address (fall-through)
    /// </summary>
    public BigInteger NextAddress => Address + Size;
    
    /// <summary>
    /// Check if this instruction can fall through to the next instruction
    /// </summary>
    public bool CanFallThrough => !IsUnconditionalBranch && !IsReturn;
    
    public override string ToString()
    {
        return $"0x{Address:X}: {DisassemblyString}";
    }
    
    public override bool Equals(object? obj)
    {
        return obj is Instruction other && Address == other.Address;
    }
    
    public override int GetHashCode()
    {
        return Address.GetHashCode();
    }
}

/// <summary>
/// Instruction classification helpers
/// </summary>
public static class InstructionClassifier
{
    /// <summary>
    /// Common x86/x64 call mnemonics
    /// </summary>
    private static readonly HashSet<string> CallMnemonics = new(StringComparer.OrdinalIgnoreCase)
    {
        "call", "callq"
    };
    
    /// <summary>
    /// Common x86/x64 return mnemonics
    /// </summary>
    private static readonly HashSet<string> ReturnMnemonics = new(StringComparer.OrdinalIgnoreCase)
    {
        "ret", "retq", "retn", "retf", "iret", "iretq", "sysret"
    };
    
    /// <summary>
    /// Common x86/x64 unconditional jump mnemonics
    /// </summary>
    private static readonly HashSet<string> UnconditionalJumpMnemonics = new(StringComparer.OrdinalIgnoreCase)
    {
        "jmp", "jmpq"
    };
    
    /// <summary>
    /// Common x86/x64 conditional jump mnemonics
    /// </summary>
    private static readonly HashSet<string> ConditionalJumpMnemonics = new(StringComparer.OrdinalIgnoreCase)
    {
        "ja", "jae", "jb", "jbe", "jc", "je", "jg", "jge", "jl", "jle", "jna", "jnae",
        "jnb", "jnbe", "jnc", "jne", "jng", "jnge", "jnl", "jnle", "jno", "jnp",
        "jns", "jnz", "jo", "jp", "jpe", "jpo", "js", "jz", "jecxz", "jrcxz"
    };
    
    /// <summary>
    /// Stack pointer modifying mnemonics
    /// </summary>
    private static readonly HashSet<string> StackPointerMnemonics = new(StringComparer.OrdinalIgnoreCase)
    {
        "push", "pop", "call", "ret", "enter", "leave", "pushad", "popad", "pushfd", "popfd"
    };
    
    /// <summary>
    /// Classify an instruction based on its mnemonic
    /// </summary>
    public static (bool isBranch, bool isCall, bool isReturn, bool isConditional, bool modifiesStackPointer) 
        ClassifyInstruction(string mnemonic)
    {
        var isCall = CallMnemonics.Contains(mnemonic);
        var isReturn = ReturnMnemonics.Contains(mnemonic);
        var isUnconditionalJump = UnconditionalJumpMnemonics.Contains(mnemonic);
        var isConditionalJump = ConditionalJumpMnemonics.Contains(mnemonic);
        var isBranch = isCall || isReturn || isUnconditionalJump || isConditionalJump;
        var modifiesStackPointer = StackPointerMnemonics.Contains(mnemonic);
        
        return (isBranch, isCall, isReturn, isConditionalJump, modifiesStackPointer);
    }
}