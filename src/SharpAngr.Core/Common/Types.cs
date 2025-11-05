using System.Numerics;

namespace CSEx.Core;

/// <summary>
/// Represents a processor register
/// </summary>
public readonly struct Register : IEquatable<Register>
{
    /// <summary>
    /// Offset of the register in the guest state
    /// </summary>
    public int Offset { get; }
    
    /// <summary>
    /// Size of the register in bytes
    /// </summary>
    public int Size { get; }
    
    public Register(int offset, int size)
    {
        Offset = offset;
        Size = size;
    }
    
    public bool Equals(Register other)
    {
        return Offset == other.Offset && Size == other.Size;
    }
    
    public override bool Equals(object? obj)
    {
        return obj is Register other && Equals(other);
    }
    
    public override int GetHashCode()
    {
        return HashCode.Combine(Offset, Size);
    }
    
    public static bool operator ==(Register left, Register right)
    {
        return left.Equals(right);
    }
    
    public static bool operator !=(Register left, Register right)
    {
        return !(left == right);
    }
    
    public override string ToString()
    {
        return $"Register(Offset={Offset}, Size={Size})";
    }
}

/// <summary>
/// Architecture identifiers (simplified version of VexArch)
/// </summary>
public enum ArchId
{
    Invalid,
    X86_32,
    X86_64,
    ARM_32,
    ARM_64,
    PPC_32,
    PPC_64,
    MIPS_32,
    MIPS_64,
    RISCV_64
}

/// <summary>
/// Extension methods for ArchId
/// </summary>
public static class ArchIdExtensions
{
    /// <summary>
    /// Check if architecture is 64-bit
    /// </summary>
    public static bool Is64Bit(this ArchId arch) => arch switch
    {
        ArchId.X86_64 or ArchId.ARM_64 or ArchId.PPC_64 or 
        ArchId.MIPS_64 or ArchId.RISCV_64 => true,
        _ => false
    };
    
    /// <summary>
    /// Get pointer size in bytes
    /// </summary>
    public static int GetPointerSize(this ArchId arch) => arch.Is64Bit() ? 8 : 4;
    
    /// <summary>
    /// Get pointer size in bits
    /// </summary>
    public static int GetPointerSizeBits(this ArchId arch) => arch.GetPointerSize() * 8;
    
    /// <summary>
    /// Convert to VexArch
    /// </summary>
    public static VexArch ToVexArch(this ArchId arch) => arch switch
    {
        ArchId.X86_32 => VexArch.X86,
        ArchId.X86_64 => VexArch.AMD64,
        ArchId.ARM_32 => VexArch.ARM,
        ArchId.ARM_64 => VexArch.ARM64,
        ArchId.PPC_32 => VexArch.PPC32,
        ArchId.PPC_64 => VexArch.PPC64,
        ArchId.MIPS_32 => VexArch.MIPS32,
        ArchId.MIPS_64 => VexArch.MIPS64,
        ArchId.RISCV_64 => VexArch.RISCV64,
        _ => VexArch.Invalid
    };
}