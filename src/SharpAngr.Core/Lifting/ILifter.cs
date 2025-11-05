namespace SharpAngr.Core.Lifting;

/// <summary>
/// Interface for lifting machine code to VEX IR
/// </summary>
public interface ILifter
{
    /// <summary>
    /// Lift a single instruction at the given address
    /// </summary>
    /// <param name="address">Address of the instruction to lift</param>
    /// <returns>Lift result containing VEX IR, or null if lifting failed</returns>
    LiftResult? LiftInstruction(ulong address);
}

/// <summary>
/// Result of lifting an instruction to VEX IR
/// </summary>
public class LiftResult
{
    /// <summary>
    /// Length of the original instruction in bytes
    /// </summary>
    public int InstructionLength { get; set; }
    
    /// <summary>
    /// VEX IR statements (simplified representation)
    /// </summary>
    public List<string> VexStatements { get; set; } = new();
    
    /// <summary>
    /// Whether the instruction is a branch/jump
    /// </summary>
    public bool IsBranch { get; set; }
    
    /// <summary>
    /// Target address for direct branches (if applicable)
    /// </summary>
    public ulong? BranchTarget { get; set; }
    
    /// <summary>
    /// Whether this instruction terminates the basic block
    /// </summary>
    public bool IsTerminator { get; set; }
}