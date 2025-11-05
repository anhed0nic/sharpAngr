namespace SharpAngr.Core.Lifting;

/// <summary>
/// Interface for instruction lifting (disassembly and analysis)
/// </summary>
public interface IInstructionLifter
{
    /// <summary>
    /// Lift (disassemble and analyze) an instruction from raw bytes
    /// </summary>
    /// <param name="address">Address of the instruction</param>
    /// <param name="bytes">Raw instruction bytes</param>
    /// <returns>Lifted instruction result or null if lifting failed</returns>
    InstructionLiftResult? LiftInstruction(ulong address, byte[] bytes);
}

/// <summary>
/// Result of instruction lifting operation
/// </summary>
public class InstructionLiftResult
{
    /// <summary>
    /// Address of the instruction
    /// </summary>
    public ulong Address { get; set; }
    
    /// <summary>
    /// Size of the instruction in bytes
    /// </summary>
    public int Size { get; set; }
    
    /// <summary>
    /// Instruction mnemonic (e.g., "mov", "jmp", "call")
    /// </summary>
    public string? Mnemonic { get; set; }
    
    /// <summary>
    /// Instruction operands
    /// </summary>
    public IEnumerable<string>? Operands { get; set; }
    
    /// <summary>
    /// Full disassembly string
    /// </summary>
    public string? DisassemblyString { get; set; }
    
    /// <summary>
    /// Branch target address (for jumps and calls)
    /// </summary>
    public ulong? BranchTarget { get; set; }
    
    /// <summary>
    /// Whether this instruction reads memory
    /// </summary>
    public bool ReadsMemory { get; set; }
    
    /// <summary>
    /// Whether this instruction writes memory
    /// </summary>
    public bool WritesMemory { get; set; }
    
    /// <summary>
    /// Registers read by this instruction
    /// </summary>
    public IEnumerable<string>? RegistersRead { get; set; }
    
    /// <summary>
    /// Registers written by this instruction
    /// </summary>
    public IEnumerable<string>? RegistersWritten { get; set; }
}