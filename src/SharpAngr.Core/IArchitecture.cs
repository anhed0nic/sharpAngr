using Microsoft.Extensions.Logging;
using CSEx.Core;

namespace SharpAngr.Core;

/// <summary>
/// Architecture definition interface providing register definitions, calling conventions,
/// and other architecture-specific information.
/// </summary>
public interface IArchitecture
{
    /// <summary>
    /// Architecture name (e.g., "AMD64", "ARM", "x86")
    /// </summary>
    string Name { get; }
    
    /// <summary>
    /// Bits per pointer/address
    /// </summary>
    int Bits { get; }
    
    /// <summary>
    /// Default endianness (true for big endian, false for little endian)
    /// </summary>
    bool BigEndian { get; }
    
    /// <summary>
    /// Size of an instruction in bytes (minimum)
    /// </summary>
    int InstructionAlignment { get; }
    
    /// <summary>
    /// Program counter register name
    /// </summary>
    string ProgramCounterName { get; }
    
    /// <summary>
    /// Stack pointer register name
    /// </summary>
    string StackPointerName { get; }
    
    /// <summary>
    /// Base pointer register name (if applicable)
    /// </summary>
    string? BasePointerName { get; }
    
    /// <summary>
    /// Stack alignment requirement in bytes
    /// </summary>
    int StackAlignment { get; }
    
    /// <summary>
    /// Pointer size in bytes
    /// </summary>
    int PointerSize => Bits / 8;
    
    /// <summary>
    /// Get all register names for this architecture
    /// </summary>
    IReadOnlyList<string> RegisterNames { get; }
    
    /// <summary>
    /// Get register size in bytes
    /// </summary>
    int GetRegisterSize(string registerName);
    
    /// <summary>
    /// Check if this is a valid register name
    /// </summary>
    bool IsValidRegister(string registerName);
}

/// <summary>
/// Extension methods for IArchitecture
/// </summary>
public static class ArchitectureExtensions
{
    /// <summary>
    /// Convert IArchitecture to ArchId for CSEx compatibility
    /// </summary>
    public static ArchId ToArchId(this IArchitecture architecture)
    {
        return architecture.Name.ToLowerInvariant() switch
        {
            "x86" or "i386" => ArchId.X86_32,
            "amd64" or "x86_64" or "x64" => ArchId.X86_64,
            "arm" or "arm32" => ArchId.ARM_32,
            "arm64" or "aarch64" => ArchId.ARM_64,
            "ppc" or "ppc32" => ArchId.PPC_32,
            "ppc64" => ArchId.PPC_64,
            "mips" or "mips32" => ArchId.MIPS_32,
            "mips64" => ArchId.MIPS_64,
            "riscv64" => ArchId.RISCV_64,
            _ => ArchId.Invalid
        };
    }
}
