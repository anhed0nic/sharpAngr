using Microsoft.Extensions.Logging;
using SharpAngr.Core.Execution;
using SharpAngr.Core.Memory;
using SharpAngr.Core.Solver;
using SharpAngr.Core.Symbolic;
using SharpAngr.Core.Loading;
using SharpAngr.Core.Lifting;
using CSEx.Core;

namespace SharpAngr.Core;

/// <summary>
/// Exploration strategy for symbolic execution
/// </summary>
public enum ExplorationStrategy
{
    DepthFirst,
    BreadthFirst,
    Priority
}

/// <summary>
/// Main SharpAngr API - provides high-level interface for binary analysis
/// </summary>
public class SharpAngr
{
    private readonly ILogger<SharpAngr> _logger;
    
    public Project Project { get; private set; } = null!;
    
    public SharpAngr(ILogger<SharpAngr>? logger = null)
    {
        _logger = logger ?? LoggerFactory.Create(builder => builder.AddConsole()).CreateLogger<SharpAngr>();
    }
    
    /// <summary>
    /// Create a new SharpAngr analysis session by loading a binary
    /// </summary>
    public static async Task<SharpAngr> CreateAsync(string binaryPath, ILogger<SharpAngr>? logger = null)
    {
        var sharpAngr = new SharpAngr(logger);
        var projectLogger = logger != null ? LoggerFactory.Create(builder => builder.AddConsole()).CreateLogger<Project>() : null;
        sharpAngr.Project = await Project.CreateAsync(binaryPath, projectLogger);
        return sharpAngr;
    }
    
    /// <summary>
    /// Create a symbolic execution state at the binary's entry point
    /// </summary>
    public ISimState CreateEntryState(AnalysisOptions? options = null)
    {
        if (Project?.MainBinary == null)
            throw new InvalidOperationException("No binary loaded");
            
        return CreateState(Project.MainBinary.EntryPoint, options);
    }
    
    /// <summary>
    /// Create a symbolic execution state at a specific address
    /// </summary>
    public ISimState CreateState(ulong address, AnalysisOptions? options = null)
    {
        if (Project?.MainBinary == null)
            throw new InvalidOperationException("No binary loaded");
            
        options ??= new AnalysisOptions();
        
        // Convert IArchitecture to ArchId - this needs proper mapping
        var archId = ConvertToArchId(Project.Architecture);
        
        // Get lifter - check what VexEngine provides
        var lifter = GetLifterFromVexEngine();
        
        // Create the symbolic execution state with default options
        var state = new SimState(archId, lifter);
        
        // Initialize the state with the binary's memory layout
        InitializeStateMemory(state);
        
        // Set the instruction pointer to the target address
        state.WriteRegister(GetInstructionPointerRegister(archId), CreateSymbolicValue(address));
        
        // Set up stack pointer if specified in options
        if (options.InitialStackPointer.HasValue)
        {
            state.WriteRegister(GetStackPointerRegister(archId), CreateSymbolicValue(options.InitialStackPointer.Value));
        }
        else
        {
            // Default stack setup - place it at a high address
            var stackBase = 0x7FFF_0000UL;
            state.WriteRegister(GetStackPointerRegister(archId), CreateSymbolicValue(stackBase));
        }
        
        _logger.LogInformation("Created symbolic state at 0x{Address:X}", address);
        
        return state;
    }
    
    /// <summary>
    /// Execute symbolic execution starting from the entry point
    /// </summary>
    public ExplorationResult Explore(int maxSteps = 1000, ExplorationStrategy strategy = ExplorationStrategy.DepthFirst)
    {
        var entryState = CreateEntryState();
        return Explore(entryState, maxSteps, strategy);
    }
    
    /// <summary>
    /// Execute symbolic execution starting from a specific address
    /// </summary>
    public ExplorationResult ExploreFrom(ulong address, int maxSteps = 1000, ExplorationStrategy strategy = ExplorationStrategy.DepthFirst)
    {
        var state = CreateState(address);
        return Explore(state, maxSteps, strategy);
    }
    
    /// <summary>
    /// Execute symbolic execution starting from a given state
    /// </summary>
    public ExplorationResult Explore(ISimState initialState, int maxSteps = 1000, ExplorationStrategy strategy = ExplorationStrategy.DepthFirst)
    {
        var pathExplorer = CreatePathExplorer(strategy);
        var manager = new SymbolicExecutionManager(pathExplorer);
        
        return manager.Explore(initialState, null, null, maxSteps);
    }
    
    /// <summary>
    /// Find paths to a specific address
    /// </summary>
    public ExplorationResult FindPath(ulong targetAddress, int maxSteps = 1000, ExplorationStrategy strategy = ExplorationStrategy.BreadthFirst)
    {
        var entryState = CreateEntryState();
        return FindPath(entryState, targetAddress, maxSteps, strategy);
    }
    
    /// <summary>
    /// Find paths from a starting state to a target address
    /// </summary>
    public ExplorationResult FindPath(ISimState startState, ulong targetAddress, int maxSteps = 1000, ExplorationStrategy strategy = ExplorationStrategy.BreadthFirst)
    {
        var pathExplorer = CreatePathExplorer(strategy);
        var manager = new SymbolicExecutionManager(pathExplorer);
        
        return manager.Explore(startState, state =>
        {
            var ip = state.ReadRegister(GetInstructionPointerRegister(startState.Architecture));
            if (ip.IsConcrete && ip.TryGetConcreteValue(out var value))
            {
                return (ulong)value == targetAddress;
            }
            return false;
        }, null, maxSteps);
    }
    
    /// <summary>
    /// Find paths that avoid a specific address
    /// </summary>
    public ExplorationResult AvoidAddress(ulong avoidAddress, int maxSteps = 1000, ExplorationStrategy strategy = ExplorationStrategy.DepthFirst)
    {
        var entryState = CreateEntryState();
        var pathExplorer = CreatePathExplorer(strategy);
        var manager = new SymbolicExecutionManager(pathExplorer);
        
        return manager.Explore(entryState, null, state =>
        {
            var ip = state.ReadRegister(GetInstructionPointerRegister(entryState.Architecture));
            if (ip.IsConcrete && ip.TryGetConcreteValue(out var value))
            {
                // Stop if we hit the avoid address
                if ((ulong)value == avoidAddress)
                {
                    state.Status = SimStateStatus.Terminated; // Use available status
                    return true;
                }
            }
            return false;
        }, maxSteps);
    }
    
    /// <summary>
    /// Perform concrete execution (single path) starting from entry point
    /// </summary>
    public ISimState ConcreteExecution(int maxSteps = 100)
    {
        var state = CreateEntryState();
        return ConcreteExecution(state, maxSteps);
    }
    
    /// <summary>
    /// Perform concrete execution (single path) from a given state
    /// </summary>
    public ISimState ConcreteExecution(ISimState state, int maxSteps = 100)
    {
        for (int i = 0; i < maxSteps && state.Status == SimStateStatus.Active; i++)
        {
            var successors = state.Step().ToList();
            
            if (successors.Count == 0)
            {
                state.Status = SimStateStatus.Terminated;
                break;
            }
            
            // For concrete execution, take the first path
            state = successors.First();
            
            Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(_logger, "Step {Step}: IP = 0x{IP:X}", i + 1, GetCurrentIP(state));
        }
        
        return state;
    }
    
    /// <summary>
    /// Get function symbols from the binary
    /// </summary>
    public IEnumerable<Symbol> GetFunctions()
    {
        if (Project?.MainBinary == null)
            yield break;
            
        foreach (var symbol in Project.MainBinary.Symbols)
        {
            if (symbol.Type == SymbolType.Function)
                yield return symbol;
        }
    }
    
    /// <summary>
    /// Get function symbol by name
    /// </summary>
    public Symbol? GetFunction(string name)
    {
        return GetFunctions().FirstOrDefault(f => f.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }
    
    /// <summary>
    /// Get function symbol by address
    /// </summary>
    public Symbol? GetFunctionAt(ulong address)
    {
        return GetFunctions().FirstOrDefault(f => f.Address == address);
    }
    
    private void InitializeStateMemory(ISimState state)
    {
        if (Project?.MainBinary == null) return;
        
        // Map binary sections into symbolic memory
        foreach (var region in Project.MainBinary.MemoryRegions)
        {
            // Create concrete memory for the region
            for (ulong offset = 0; offset < region.Size; offset++)
            {
                if (offset < (ulong)region.Data.Length)
                {
                    var address = region.BaseAddress + offset;
                    var value = region.Data[offset];
                    state.WriteMemory(CreateSymbolicValue(address), CreateSymbolicValue(value), Endianness.Little);
                }
            }
            
            Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(_logger, "Mapped memory region: 0x{Base:X}-0x{End:X} ({Name})", 
                region.BaseAddress, region.BaseAddress + region.Size, region.Name ?? "Unknown");
        }
    }
    
    private Register GetInstructionPointerRegister(ArchId architecture)
    {
        return architecture switch
        {
            ArchId.X86_64 => new Register(0, 8), // RIP
            ArchId.X86_32 => new Register(0, 4), // EIP  
            ArchId.ARM_64 => new Register(0, 8), // PC
            ArchId.ARM_32 => new Register(0, 4), // PC
            _ => new Register(0, 8) // Default
        };
    }
    
    private Register GetStackPointerRegister(ArchId architecture)
    {
        return architecture switch
        {
            ArchId.X86_64 => new Register(8, 8),  // RSP
            ArchId.X86_32 => new Register(8, 4),  // ESP
            ArchId.ARM_64 => new Register(8, 8),  // SP
            ArchId.ARM_32 => new Register(8, 4),  // SP
            _ => new Register(8, 8) // Default
        };
    }
    
    private ulong GetCurrentIP(ISimState state)
    {
        var ip = state.ReadRegister(GetInstructionPointerRegister(state.Architecture));
        if (ip.IsConcrete && ip.TryGetConcreteValue(out var value))
        {
            return (ulong)value;
        }
        return 0;
    }
    
    private ArchId ConvertToArchId(IArchitecture architecture)
    {
        // Convert IArchitecture to ArchId based on architecture name
        return architecture.Name.ToLowerInvariant() switch
        {
            var name when name.Contains("x86_64") || name.Contains("amd64") => ArchId.X86_64,
            var name when name.Contains("x86") => ArchId.X86_32,
            var name when name.Contains("arm64") || name.Contains("aarch64") => ArchId.ARM_64,
            var name when name.Contains("arm") => ArchId.ARM_32,
            _ => ArchId.X86_64 // Default
        };
    }
    
    private ILifter GetLifterFromVexEngine()
    {
        // For now, create a simple lifter wrapper or return null
        // This might need to be implemented based on the actual VexEngine interface
        return null!; // TODO: Implement proper lifter integration
    }
    
    private ISymbolicValue CreateSymbolicValue(ulong value)
    {
        return SymbolicValueFactory.Word64(value);
    }
    
    private IPathExplorer CreatePathExplorer(ExplorationStrategy strategy)
    {
        return strategy switch
        {
            ExplorationStrategy.DepthFirst => new DfsPathExplorer(),
            ExplorationStrategy.BreadthFirst => new BfsPathExplorer(),
            ExplorationStrategy.Priority => new PriorityPathExplorer(state => state.StepCount), // Simple priority by step count
            _ => new DfsPathExplorer()
        };
    }
}

/// <summary>
/// Options for symbolic execution analysis
/// </summary>
public class AnalysisOptions
{
    /// <summary>
    /// Initial stack pointer value (if not specified, a default will be used)
    /// </summary>
    public ulong? InitialStackPointer { get; set; }
    
    /// <summary>
    /// Whether to initialize memory with concrete values from the binary
    /// </summary>
    public bool InitializeMemoryFromBinary { get; set; } = true;
    
    /// <summary>
    /// Maximum number of constraints before stopping exploration
    /// </summary>
    public int MaxConstraints { get; set; } = 1000;
    
    /// <summary>
    /// Whether to enable detailed logging
    /// </summary>
    public bool VerboseLogging { get; set; } = false;
}