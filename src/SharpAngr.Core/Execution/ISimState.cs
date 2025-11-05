using SharpAngr.Core.Memory;
using SharpAngr.Core.Symbolic;
using SharpAngr.Core.Solver;
using CSEx.Core;
using System.Numerics;
using SharpAngr.Core;

namespace SharpAngr.Core.Execution;

/// <summary>
/// Interface for symbolic execution state management
/// </summary>
public interface ISimState
{
    /// <summary>
    /// Current instruction pointer
    /// </summary>
    ISymbolicValue InstructionPointer { get; set; }
    
    /// <summary>
    /// Current address (concrete value of instruction pointer)
    /// </summary>
    ulong Address => InstructionPointer.GetConcrete() ?? 0;
    
    /// <summary>
    /// Current stack pointer
    /// </summary>
    ISymbolicValue StackPointer { get; set; }
    
    /// <summary>
    /// Symbolic memory state
    /// </summary>
    ISymbolicMemory Memory { get; }
    
    /// <summary>
    /// Register state
    /// </summary>
    IRegisterState Registers { get; }
    
    /// <summary>
    /// Constraint solver for this state
    /// </summary>
    IConstraintSolver Solver { get; }
    
    /// <summary>
    /// Current path constraints
    /// </summary>
    IReadOnlyList<ISymbolicValue> PathConstraints { get; }
    
    /// <summary>
    /// Architecture information
    /// </summary>
    ArchId Architecture { get; }
    
    /// <summary>
    /// State metadata and options
    /// </summary>
    SimStateOptions Options { get; }
    
    /// <summary>
    /// Current execution status
    /// </summary>
    SimStateStatus Status { get; set; }
    
    /// <summary>
    /// Number of execution steps taken
    /// </summary>
    int StepCount { get; set; }
    
    /// <summary>
    /// Constraint collection (alias for PathConstraints for compatibility)
    /// </summary>
    IReadOnlyList<ISymbolicValue> Constraints => PathConstraints;
    
    /// <summary>
    /// Execution history of basic blocks and instructions
    /// </summary>
    IReadOnlyList<ulong> History { get; }
    
    /// <summary>
    /// Add a constraint to the current path
    /// </summary>
    /// <param name="constraint">Constraint to add</param>
    /// <returns>True if constraint is satisfiable, false if it makes the state unsatisfiable</returns>
    bool AddConstraint(ISymbolicValue constraint);
    
    /// <summary>
    /// Check if the current state is satisfiable
    /// </summary>
    /// <returns>True if satisfiable, false otherwise</returns>
    bool IsSatisfiable();
    
    /// <summary>
    /// Get a concrete model for the current constraints (if satisfiable)
    /// </summary>
    /// <returns>Dictionary mapping variable names to concrete values</returns>
    Dictionary<string, BigInteger>? GetModel();
    
    /// <summary>
    /// Read a value from a register
    /// </summary>
    /// <param name="register">Register to read from</param>
    /// <returns>Symbolic value from the register</returns>
    ISymbolicValue ReadRegister(Register register);
    
    /// <summary>
    /// Write a value to a register
    /// </summary>
    /// <param name="register">Register to write to</param>
    /// <param name="value">Value to write</param>
    void WriteRegister(Register register, ISymbolicValue value);
    
    /// <summary>
    /// Read from memory
    /// </summary>
    /// <param name="address">Address to read from</param>
    /// <param name="sizeBytes">Number of bytes to read</param>
    /// <param name="endianness">Byte order</param>
    /// <returns>Symbolic value read from memory</returns>
    ISymbolicValue ReadMemory(ISymbolicValue address, int sizeBytes, Endianness endianness = Endianness.Little);
    
    /// <summary>
    /// Write to memory
    /// </summary>
    /// <param name="address">Address to write to</param>
    /// <param name="value">Value to write</param>
    /// <param name="endianness">Byte order</param>
    void WriteMemory(ISymbolicValue address, ISymbolicValue value, Endianness endianness = Endianness.Little);
    
    /// <summary>
    /// Create a copy of this state for path forking
    /// </summary>
    /// <returns>Independent copy of the state</returns>
    ISimState Copy();
    
    /// <summary>
    /// Step execution by one instruction
    /// </summary>
    /// <returns>Collection of successor states (typically 1, but can be multiple for branches)</returns>
    IEnumerable<ISimState> Step();
    
    /// <summary>
    /// Execute until a condition is met or maximum steps reached
    /// </summary>
    /// <param name="condition">Stop condition</param>
    /// <param name="maxSteps">Maximum number of steps</param>
    /// <returns>Final states when execution stops</returns>
    IEnumerable<ISimState> Execute(Func<ISimState, bool>? condition = null, int maxSteps = 1000);
}

/// <summary>
/// Configuration options for SimState
/// </summary>
public class SimStateOptions
{
    /// <summary>
    /// Maximum number of steps in execution
    /// </summary>
    public int MaxSteps { get; set; } = 10000;
    
    /// <summary>
    /// Maximum depth for path exploration
    /// </summary>
    public int MaxPathDepth { get; set; } = 100;
    
    /// <summary>
    /// Whether to simplify constraints automatically
    /// </summary>
    public bool SimplifyConstraints { get; set; } = true;
    
    /// <summary>
    /// Whether to use concrete optimization when possible
    /// </summary>
    public bool ConcreteOptimization { get; set; } = true;
    
    /// <summary>
    /// Whether to track memory access history
    /// </summary>
    public bool TrackMemoryAccess { get; set; } = false;
    
    /// <summary>
    /// Timeout for constraint solving (in milliseconds)
    /// </summary>
    public int SolverTimeoutMs { get; set; } = 5000;
}

/// <summary>
/// Execution state information
/// </summary>
public enum SimStateStatus
{
    Active,      // State is actively executing
    Terminated,  // State has terminated normally
    Errored,     // State encountered an error
    Unsatisfiable // State constraints are unsatisfiable
}