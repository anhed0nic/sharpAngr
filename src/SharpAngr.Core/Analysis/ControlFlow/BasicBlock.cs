using System.Numerics;
using SharpAngr.Core.Common;

namespace SharpAngr.Core.Analysis.ControlFlow;

/// <summary>
/// Represents a basic block in the control flow graph
/// A basic block is a maximal sequence of instructions with:
/// - Exactly one entry point (no jumps into the middle)
/// - Exactly one exit point (no jumps out of the middle)
/// </summary>
public class BasicBlock
{
    /// <summary>
    /// Start address of this basic block
    /// </summary>
    public BigInteger Address { get; }
    
    /// <summary>
    /// Size of this basic block in bytes
    /// </summary>
    public int Size { get; private set; }
    
    /// <summary>
    /// End address of this basic block (exclusive)
    /// </summary>
    public BigInteger EndAddress => Address + Size;
    
    /// <summary>
    /// Instructions contained in this basic block
    /// </summary>
    public List<Instruction> Instructions { get; }
    
    /// <summary>
    /// Basic blocks that can be reached directly from this block
    /// </summary>
    public HashSet<BasicBlock> Successors { get; }
    
    /// <summary>
    /// Basic blocks that can reach this block directly
    /// </summary>
    public HashSet<BasicBlock> Predecessors { get; }
    
    /// <summary>
    /// Function that contains this basic block (if known)
    /// </summary>
    public Function? ContainingFunction { get; set; }
    
    /// <summary>
    /// Alias for ContainingFunction for compatibility
    /// </summary>
    public Function? Function => ContainingFunction;
    
    /// <summary>
    /// Whether this block ends with a call instruction
    /// </summary>
    public bool EndsWithCall { get; set; }
    
    /// <summary>
    /// Whether this block ends with a return instruction
    /// </summary>
    public bool EndsWithReturn { get; set; }
    
    /// <summary>
    /// Whether this block ends with an unconditional jump
    /// </summary>
    public bool EndsWithUnconditionalJump { get; set; }
    
    /// <summary>
    /// Whether this block ends with a conditional jump
    /// </summary>
    public bool EndsWithConditionalJump { get; set; }
    
    /// <summary>
    /// Target address for direct jumps/calls (if known and concrete)
    /// </summary>
    public BigInteger? DirectJumpTarget { get; set; }
    
    /// <summary>
    /// Target address for conditional jump taken branch (if known and concrete)
    /// </summary>
    public BigInteger? ConditionalJumpTarget { get; set; }
    
    /// <summary>
    /// Target address for fall-through (next instruction after conditional jump)
    /// </summary>
    public BigInteger? FallThroughTarget { get; set; }

    public BasicBlock(BigInteger address)
    {
        Address = address;
        Size = 0;
        Instructions = new List<Instruction>();
        Successors = new HashSet<BasicBlock>();
        Predecessors = new HashSet<BasicBlock>();
    }
    
    /// <summary>
    /// Add an instruction to this basic block
    /// </summary>
    /// <param name="instruction">Instruction to add</param>
    public void AddInstruction(Instruction instruction)
    {
        Instructions.Add(instruction);
        
        // Update size based on instruction address range
        var instructionEnd = instruction.Address + instruction.Size;
        var currentEnd = Address + Size;
        if (instructionEnd > currentEnd)
        {
            Size = (int)(instructionEnd - Address);
        }
    }
    
    /// <summary>
    /// Add a successor block
    /// </summary>
    /// <param name="successor">Block to add as successor</param>
    public void AddSuccessor(BasicBlock successor)
    {
        Successors.Add(successor);
        successor.Predecessors.Add(this);
    }
    
    /// <summary>
    /// Remove a successor block
    /// </summary>
    /// <param name="successor">Block to remove as successor</param>
    public void RemoveSuccessor(BasicBlock successor)
    {
        Successors.Remove(successor);
        successor.Predecessors.Remove(this);
    }
    
    /// <summary>
    /// Check if this block contains the given address
    /// </summary>
    /// <param name="address">Address to check</param>
    /// <returns>True if address is within this block</returns>
    public bool Contains(BigInteger address)
    {
        return address >= Address && address < EndAddress;
    }
    
    /// <summary>
    /// Get the last instruction in this block
    /// </summary>
    /// <returns>Last instruction or null if block is empty</returns>
    public Instruction? GetLastInstruction()
    {
        return Instructions.LastOrDefault();
    }
    
    /// <summary>
    /// Get the first instruction in this block
    /// </summary>
    /// <returns>First instruction or null if block is empty</returns>
    public Instruction? GetFirstInstruction()
    {
        return Instructions.FirstOrDefault();
    }
    
    public override string ToString()
    {
        return $"BasicBlock_0x{Address:X} ({Instructions.Count} instructions, {Size} bytes)";
    }
    
    public override bool Equals(object? obj)
    {
        return obj is BasicBlock other && Address == other.Address;
    }
    
    public override int GetHashCode()
    {
        return Address.GetHashCode();
    }
}

/// <summary>
/// Represents a function in the binary
/// </summary>
public class Function
{
    /// <summary>
    /// Entry point address of the function
    /// </summary>
    public BigInteger Address { get; }
    
    /// <summary>
    /// Name of the function (if known)
    /// </summary>
    public string? Name { get; set; }
    
    /// <summary>
    /// Basic blocks that make up this function
    /// </summary>
    public HashSet<BasicBlock> BasicBlocks { get; }
    
    /// <summary>
    /// Entry basic block of the function
    /// </summary>
    public BasicBlock? EntryBlock { get; set; }
    
    /// <summary>
    /// Size of the function in bytes (if known)
    /// </summary>
    public int? Size { get; set; }
    
    /// <summary>
    /// Whether this function has been fully analyzed
    /// </summary>
    public bool IsFullyAnalyzed { get; set; }

    public Function(BigInteger address, string? name = null)
    {
        Address = address;
        Name = name;
        BasicBlocks = new HashSet<BasicBlock>();
    }
    
    /// <summary>
    /// Add a basic block to this function
    /// </summary>
    /// <param name="block">Basic block to add</param>
    public void AddBasicBlock(BasicBlock block)
    {
        BasicBlocks.Add(block);
        block.ContainingFunction = this;
        
        // Set entry block if this is the first block at function address
        if (block.Address == Address)
        {
            EntryBlock = block;
        }
    }
    
    /// <summary>
    /// Get all return blocks in this function
    /// </summary>
    /// <returns>Basic blocks that end with return instructions</returns>
    public IEnumerable<BasicBlock> GetReturnBlocks()
    {
        return BasicBlocks.Where(b => b.EndsWithReturn);
    }
    
    /// <summary>
    /// Get all call sites in this function
    /// </summary>
    /// <returns>Basic blocks that end with call instructions</returns>
    public IEnumerable<BasicBlock> GetCallSites()
    {
        return BasicBlocks.Where(b => b.EndsWithCall);
    }
    
    public override string ToString()
    {
        var displayName = Name ?? $"sub_{Address:X}";
        return $"Function {displayName} @ 0x{Address:X} ({BasicBlocks.Count} blocks)";
    }
    
    public override bool Equals(object? obj)
    {
        return obj is Function other && Address == other.Address;
    }
    
    public override int GetHashCode()
    {
        return Address.GetHashCode();
    }
}