using SharpAngr.Core.Memory;
using SharpAngr.Core.Symbolic;
using SharpAngr.Core.Lifting;
using SharpAngr.Core.Solver;
using Microsoft.Extensions.Logging;
using CSEx.Core;
using System.Numerics;

namespace SharpAngr.Core.Execution;

/// <summary>
/// Main symbolic execution state implementation
/// </summary>
public class SimState : ISimState
{
    private readonly List<ISymbolicValue> _pathConstraints;
    private readonly List<ulong> _executionHistory;
    private readonly ILifter _lifter;
    private readonly ILogger<SimState>? _logger;
    
    public ISymbolicValue InstructionPointer { get; set; }
    public ISymbolicValue StackPointer { get; set; }
    public ISymbolicMemory Memory { get; }
    public IRegisterState Registers { get; }
    public IConstraintSolver Solver { get; }
    public IReadOnlyList<ISymbolicValue> PathConstraints => _pathConstraints.AsReadOnly();
    public ArchId Architecture { get; }
    public SimStateOptions Options { get; }
    public SimStateStatus Status { get; set; }
    
    /// <summary>
    /// Current address (instruction pointer as ulong)
    /// </summary>
    public ulong Address 
    { 
        get 
        {
            if (InstructionPointer.TryGetConcreteValue(out var value))
                return (ulong)value;
            return 0; // Default for symbolic addresses
        }
        set
        {
            InstructionPointer = SymbolicValueFactory.Concrete(value, GetPointerSize());
        }
    }
    
    /// <summary>
    /// Current step count
    /// </summary>
    public int StepCount { get; set; }
    
    /// <summary>
    /// Execution history of addresses visited
    /// </summary>
    public IReadOnlyList<ulong> History => _executionHistory.AsReadOnly();
    
    /// <summary>
    /// Path depth (number of branches taken)
    /// </summary>
    public int PathDepth { get; private set; }
    
    public SimState(ArchId architecture, ILifter lifter, SimStateOptions? options = null)
    {
        Architecture = architecture;
        _lifter = lifter;
        Options = options ?? new SimStateOptions();
        
        Memory = new SymbolicMemory();
        Registers = new SymbolicRegisterState(architecture);
        Solver = new Z3ConstraintSolver();
        _pathConstraints = new List<ISymbolicValue>();
        _executionHistory = new List<ulong>();
        
        Status = SimStateStatus.Active;
        StepCount = 0;
        PathDepth = 0;
        
        // Initialize instruction pointer and stack pointer - will be set in InitializeDefaultState
        InstructionPointer = SymbolicValueFactory.Concrete(0, GetPointerSize());
        StackPointer = SymbolicValueFactory.Concrete(0, GetPointerSize());
        
        // Initialize default state values
        InitializeDefaultState();
    }
    
    /// <summary>
    /// Constructor for creating state at specific address
    /// </summary>
    public SimState(ulong address, IRegisterState registers, ISymbolicMemory memory, 
                   IConstraintSolver solver, ILogger<SimState>? logger = null)
    {
        _logger = logger;
        Address = address;
        Registers = registers;
        Memory = memory;
        Solver = solver;
        _pathConstraints = new List<ISymbolicValue>();
        Status = SimStateStatus.Active;
        StepCount = 0;
        PathDepth = 0;
        
        // Set up architecture from registers
        Architecture = registers.Architecture;
        _lifter = null!; // Will be set if needed
        Options = new SimStateOptions();
        
        // Initialize pointers
        InstructionPointer = SymbolicValueFactory.Concrete(address, GetPointerSize());
        StackPointer = SymbolicValueFactory.Concrete(0x7fff0000, GetPointerSize()); // Default stack
    }
    
    /// <summary>
    /// Private constructor for copying
    /// </summary>
    private SimState(ArchId architecture, ILifter lifter, SimStateOptions options,
                    ISymbolicMemory memory, IRegisterState registers, IConstraintSolver solver,
                    List<ISymbolicValue> pathConstraints, ISymbolicValue ip, ISymbolicValue sp,
                    SimStateStatus status, int stepCount, int pathDepth)
    {
        Architecture = architecture;
        _lifter = lifter;
        Options = options;
        Memory = memory;
        Registers = registers;
        Solver = solver;
        _pathConstraints = pathConstraints;
        InstructionPointer = ip;
        StackPointer = sp;
        Status = status;
        StepCount = stepCount;
        PathDepth = pathDepth;
    }
    
    public bool AddConstraint(ISymbolicValue constraint)
    {
        if (constraint.SizeBits != 1)
            throw new ArgumentException("Constraint must be a 1-bit boolean expression");
            
        _pathConstraints.Add(constraint);
        
        // Add to solver and check satisfiability
        var solverConstraint = new Constraint(constraint);
        Solver.AddConstraint(solverConstraint);
        var result = Solver.CheckSatisfiability();
        
        if (result != SolverResult.Satisfiable)
        {
            Status = SimStateStatus.Unsatisfiable;
        }
        
        return result == SolverResult.Satisfiable;
    }
    
    public bool IsSatisfiable()
    {
        return Status != SimStateStatus.Unsatisfiable && 
               Solver.CheckSatisfiability() == SolverResult.Satisfiable;
    }
    
    public Dictionary<string, BigInteger>? GetModel()
    {
        if (!IsSatisfiable())
            return null;
        
        var solverModel = Solver.GetModel();
        if (solverModel == null)
            return null;
            
        // Convert SolverModel to Dictionary<string, BigInteger>
        var result = new Dictionary<string, BigInteger>();
        foreach (var assignment in solverModel.Assignments)
        {
            // Find the symbolic variable with this ID
            foreach (var constraint in _pathConstraints)
            {
                if (constraint is SymbolicVariable variable && variable.Id == assignment.Key)
                {
                    result[variable.Name] = assignment.Value;
                    break;
                }
                // Could also recursively search in expressions
            }
        }
        
        return result;
    }
    
    public ISymbolicValue ReadRegister(Register register)
    {
        return Registers.Read(register);
    }
    
    public void WriteRegister(Register register, ISymbolicValue value)
    {
        Registers.Write(register, value);
        
        // Update special registers
        UpdateSpecialRegisters(register, value);
    }
    
    public ISymbolicValue ReadMemory(ISymbolicValue address, int sizeBytes, Endianness endianness = Endianness.Little)
    {
        return Memory.Read(address, sizeBytes, endianness);
    }
    
    public void WriteMemory(ISymbolicValue address, ISymbolicValue value, Endianness endianness = Endianness.Little)
    {
        Memory.Write(address, value, endianness);
    }
    
    public IEnumerable<ISimState> Step()
    {
        if (Status != SimStateStatus.Active)
        {
            yield return this;
            yield break;
        }
        
        if (StepCount >= Options.MaxSteps)
        {
            Status = SimStateStatus.Terminated;
            yield return this;
            yield break;
        }
        
        // Get current instruction address
        if (!InstructionPointer.TryGetConcreteValue(out var ipValue))
        {
            // Symbolic instruction pointer - this is complex, for now just terminate
            Status = SimStateStatus.Errored;
            yield return this;
            yield break;
        }
        
        var address = (ulong)ipValue;
        
        // Lift the instruction at current IP
        var liftResult = _lifter.LiftInstruction(address);
        if (liftResult == null)
        {
            Status = SimStateStatus.Errored;
            yield return this;
            yield break;
        }
        
        // Execute the lifted VEX IR
        IEnumerable<ISimState> successors;
        Exception? exception = null;
        
        try
        {
            successors = ExecuteVexIR(liftResult);
            StepCount++;
        }
        catch (Exception ex)
        {
            exception = ex;
            successors = Enumerable.Empty<ISimState>();
        }
        
        if (exception != null)
        {
            Status = SimStateStatus.Errored;
            yield return this;
            yield break;
        }
        
        foreach (var successor in successors)
        {
            yield return successor;
        }
    }
    
    public IEnumerable<ISimState> Execute(Func<ISimState, bool>? condition = null, int maxSteps = 1000)
    {
        var currentStates = new Queue<ISimState>();
        currentStates.Enqueue(this);
        
        var finalStates = new List<ISimState>();
        var steps = 0;
        
        while (currentStates.Count > 0 && steps < maxSteps)
        {
            var current = currentStates.Dequeue();
            
            // Check stop condition
            if (condition != null && condition(current))
            {
                finalStates.Add(current);
                continue;
            }
            
            // Check if state should continue
            if (current.Status != SimStateStatus.Active)
            {
                finalStates.Add(current);
                continue;
            }
            
            // Step the state
            var successors = current.Step();
            foreach (var successor in successors)
            {
                if (successor.Status == SimStateStatus.Active)
                {
                    currentStates.Enqueue(successor);
                }
                else
                {
                    finalStates.Add(successor);
                }
            }
            
            steps++;
        }
        
        // Add any remaining active states as final states
        while (currentStates.Count > 0)
        {
            finalStates.Add(currentStates.Dequeue());
        }
        
        return finalStates;
    }
    
    /// <summary>
    /// Initialize default state values
    /// </summary>
    private void InitializeDefaultState()
    {
        // Initialize registers with default values
        Registers.InitializeDefaults();
        
        // Set initial instruction pointer (will be set by caller typically)
        InstructionPointer = SymbolicValueFactory.Concrete(0x1000, GetPointerSize());
        
        // Get stack pointer from registers (it was initialized in SymbolicRegisterState)
        var spRegister = new Register(GetStackPointerOffset(), GetPointerSize() / 8);
        StackPointer = Registers.Read(spRegister);
        
        // Map some default memory regions
        MapDefaultMemoryRegions();
    }
    
    /// <summary>
    /// Map default memory regions for the program
    /// </summary>
    private void MapDefaultMemoryRegions()
    {
        var ptrSize = GetPointerSize() / 8;
        
        // Map stack region
        var stackBase = SymbolicValueFactory.Concrete(GetStackBase(), GetPointerSize());
        Memory.MapRegion(stackBase, 0x100000); // 1MB stack
        
        // Map code region  
        var codeBase = SymbolicValueFactory.Concrete(0x400000, GetPointerSize());
        Memory.MapRegion(codeBase, 0x100000); // 1MB code
        
        // Map heap region
        var heapBase = SymbolicValueFactory.Concrete(0x600000, GetPointerSize());
        Memory.MapRegion(heapBase, 0x100000); // 1MB heap
    }
    
    /// <summary>
    /// Execute VEX IR and return successor states
    /// </summary>
    private IEnumerable<ISimState> ExecuteVexIR(LiftResult liftResult)
    {
        // This is a simplified version - full implementation would need a VEX IR interpreter
        // For now, just advance the instruction pointer
        
        var nextIp = SymbolicValueFactory.Add(InstructionPointer, 
            SymbolicValueFactory.Concrete(liftResult.InstructionLength, GetPointerSize()));
        
        var successor = Copy();
        successor.InstructionPointer = nextIp;
        
        yield return successor;
    }
    
    /// <summary>
    /// Update special registers when they're written
    /// </summary>
    private void UpdateSpecialRegisters(Register register, ISymbolicValue value)
    {
        var spOffset = GetStackPointerOffset();
        var ipOffset = GetInstructionPointerOffset();
        
        if (register.Offset == spOffset)
        {
            StackPointer = value;
        }
        else if (register.Offset == ipOffset)
        {
            InstructionPointer = value;
        }
    }
    
    /// <summary>
    /// Get pointer size in bits for the architecture
    /// </summary>
    private int GetPointerSize()
    {
        return Architecture switch
        {
            ArchId.X86_64 or ArchId.ARM_64 => 64,
            _ => 32
        };
    }
    
    /// <summary>
    /// Get stack base address for the architecture
    /// </summary>
    private ulong GetStackBase()
    {
        return Architecture switch
        {
            ArchId.X86_64 => 0x7FFF_F000_0000UL,
            ArchId.X86_32 => 0xBFFF_F000UL,
            ArchId.ARM_32 => 0x8000_0000UL,
            ArchId.ARM_64 => 0x0000_7FFF_F000_0000UL,
            _ => 0x1000_0000UL
        };
    }
    
    /// <summary>
    /// Get stack pointer register offset
    /// </summary>
    private int GetStackPointerOffset()
    {
        return Architecture switch
        {
            ArchId.X86_64 => 152, // RSP
            ArchId.X86_32 => 68,  // ESP
            ArchId.ARM_32 => 52,  // SP (R13)
            ArchId.ARM_64 => 248, // SP
            _ => 0
        };
    }
    
    /// <summary>
    /// Get instruction pointer register offset
    /// </summary>
    private int GetInstructionPointerOffset()
    {
        return Architecture switch
        {
            ArchId.X86_64 => 184, // RIP
            ArchId.X86_32 => 100, // EIP
            ArchId.ARM_32 => 60,  // PC (R15)
            ArchId.ARM_64 => 256, // PC
            _ => 0
        };
    }
    
    /// <summary>
    /// Create a copy of this state for forking execution paths
    /// </summary>
    public ISimState Copy()
    {
        _logger?.LogDebug(new EventId(11), "Creating copy of state at 0x{Address:X}", Address);
        
        // Create deep copies of mutable state components
        var newConstraints = new List<ISymbolicValue>(_pathConstraints);
        var newMemory = Memory.Copy();
        var newRegisters = Registers.Copy();
        var newSolver = Solver.Copy();
        
        // Create new state with copied components
        var newState = new SimState(Address, newRegisters, newMemory, newSolver, _logger)
        {
            Status = Status,
            StepCount = StepCount,
            PathDepth = PathDepth
        };
        
        // Copy path constraints to new solver
        foreach (var constraint in _pathConstraints)
        {
            newState._pathConstraints.Add(constraint);
            newSolver.AddConstraint(new Constraint(constraint));
        }
        
        return newState;
    }
}