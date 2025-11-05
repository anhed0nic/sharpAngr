using System.Numerics;

namespace SharpAngr.Core.Analysis.ControlFlow;

/// <summary>
/// Configuration options for CFG analysis
/// </summary>
public class CFGOptions
{
    /// <summary>
    /// Maximum depth for recursive analysis
    /// </summary>
    public int MaxDepth { get; set; } = 1000;
    
    /// <summary>
    /// Whether to resolve indirect calls
    /// </summary>
    public bool ResolveIndirectCalls { get; set; } = true;
    
    /// <summary>
    /// Base address to start analysis from
    /// </summary>
    public BigInteger? StartAddress { get; set; }
    
    /// <summary>
    /// Whether to normalize function calls
    /// </summary>
    public bool NormalizeCalls { get; set; } = true;
    
    /// <summary>
    /// Maximum number of instructions to analyze per basic block
    /// </summary>
    public int MaxInstructionsPerBlock { get; set; } = 1000;
    
    /// <summary>
    /// Whether to normalize function calls and jumps
    /// </summary>
    public bool Normalize { get; set; } = true;
    
    /// <summary>
    /// Whether to resolve indirect jumps through analysis
    /// </summary>
    public bool ResolveIndirectJumps { get; set; } = true;
    
    /// <summary>
    /// Whether to force a complete scan of all reachable code
    /// </summary>
    public bool ForceCompleteScan { get; set; } = false;
    
    /// <summary>
    /// End address to stop analysis at
    /// </summary>
    public BigInteger? EndAddress { get; set; }
    
    /// <summary>
    /// Specific function addresses to analyze
    /// </summary>
    public HashSet<BigInteger> FunctionAddresses { get; set; } = new();
    
    /// <summary>
    /// Whether to collect data references during analysis
    /// </summary>
    public bool DataReferences { get; set; } = true;
    
    /// <summary>
    /// Whether to collect cross references during analysis
    /// </summary>
    public bool CrossReferences { get; set; } = true;
}