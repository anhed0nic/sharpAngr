using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SharpAngr.Core.Analysis.Binary;
using SharpAngr.Core.Loading;
using SharpAngr.Core.Analysis;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.DataFlow;
using SharpAngr.Core.Analysis.Decompilation;
using SharpAngr.Core.Execution;
using SharpAngr.Core.Memory;
using SharpAngr.Core.Symbolic;
using SharpAngr.Core.Knowledge;
using SharpAngr.Core;
using SharpAngr.Core.DependencyInjection;
using SharpAngr.Core.Solver;

namespace SharpAngr.Compatibility;

/// <summary>
/// Python angr-compatible API facade providing familiar method names and usage patterns.
/// This class serves as a bridge for users transitioning from Python angr to SharpAngr.
/// </summary>
public class AngrProject : IDisposable
{
    private readonly Project _project;
    private readonly ILogger<AngrProject> _logger;
    private readonly IServiceProvider _serviceProvider;
    private bool _disposed = false;

    public AngrProject(string filename, IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        _logger = serviceProvider.GetRequiredService<ILogger<AngrProject>>();
        
        // Create project synchronously for compatibility
        var projectLogger = serviceProvider.GetService<ILogger<Project>>();
        _project = Project.CreateAsync(filename, projectLogger).GetAwaiter().GetResult();
    }

    public AngrProject(byte[] binaryData, string filename = "binary", IServiceProvider? serviceProvider = null)
    {
        serviceProvider ??= CreateDefaultServiceProvider();
        _serviceProvider = serviceProvider;
        _logger = serviceProvider.GetRequiredService<ILogger<AngrProject>>();
        
        // Create a project with proper logger
        var projectLogger = serviceProvider.GetService<ILogger<Project>>();
        _project = new Project(projectLogger);
        // TODO: Implement LoadFromMemory in Project class - for now create minimal valid state
    }

    // Python angr compatibility properties
    public LoadedBinary Binary => _project.MainBinary;
    public IArchitecture Arch => _project.Architecture;
    public string Filename => _project.MainBinary?.FilePath ?? "";
    public ulong EntryPoint => _project.MainBinary?.EntryPoint ?? 0;
    public ulong BaseAddress => _project.MainBinary?.BaseAddress ?? 0;
    public IServiceProvider ServiceProvider => _serviceProvider;
    
    /// <summary>
    /// Analyses namespace for angr-style analysis access
    /// </summary>
    public AnalysesNamespace Analyses => new AnalysesNamespace(this);
    
    /// <summary>
    /// Factory namespace for angr-style object creation
    /// </summary>
    public FactoryNamespace Factory => new FactoryNamespace(this);

    #region Python angr-style Analysis Methods

    /// <summary>
    /// Generate Control Flow Graph - compatible with angr.analyses.CFGFast()
    /// </summary>
    public CFGFast analyses_CFGFast(bool normalize = false, 
                                   bool force_complete_scan = true,
                                   ulong? start = null,
                                   ulong? end = null)
    {
        _logger.LogInformation("Running CFGFast analysis (angr compatibility mode)");
        
        var analysisManager = _project.ServiceProvider.GetRequiredService<IAnalysisManager>();
        var cfgAnalysis = analysisManager.GetAnalysis<CFGFast>();
        
        if (cfgAnalysis == null)
        {
            cfgAnalysis = new CFGFast(_project);
            analysisManager.RegisterAnalysis(cfgAnalysis);
        }
        
        return cfgAnalysis;
    }

    /// <summary>
    /// Generate Variable Recovery analysis - compatible with angr.analyses.VariableRecovery()
    /// </summary>
    public VariableRecovery analyses_VariableRecovery(CFGFast? cfg = null)
    {
        _logger.LogInformation("Running VariableRecovery analysis (angr compatibility mode)");
        
        var analysisManager = _project.ServiceProvider.GetRequiredService<IAnalysisManager>();
        cfg ??= analyses_CFGFast();
        
        var varRecovery = new VariableRecovery(cfg, _project.ServiceProvider);
        analysisManager.RegisterAnalysis(varRecovery);
        
        return varRecovery;
    }

    /// <summary>
    /// Generate Decompiler analysis - compatible with angr.analyses.Decompiler()
    /// </summary>
    public Decompiler analyses_Decompiler(CFGFast? cfg = null, VariableRecovery? variableRecovery = null)
    {
        _logger.LogInformation("Running Decompiler analysis (angr compatibility mode)");
        
        var analysisManager = _project.ServiceProvider.GetRequiredService<IAnalysisManager>();
        cfg ??= analyses_CFGFast();
        variableRecovery ??= analyses_VariableRecovery(cfg);
        
        var structuralAnalysis = new StructuralAnalysis(cfg);
        var decompiler = new Decompiler(cfg, structuralAnalysis, variableRecovery);
        analysisManager.RegisterAnalysis(decompiler);
        
        return decompiler;
    }

    /// <summary>
    /// Binary analysis tools - SharpAngr extension
    /// </summary>
    public BinaryAnalysisTools analyses_BinaryAnalysis()
    {
        _logger.LogInformation("Running BinaryAnalysis (SharpAngr extension)");
        return new BinaryAnalysisTools(_project.Binary);
    }

    #endregion

    #region Python angr-style Factory Methods

    /// <summary>
    /// Create simulation manager - compatible with angr.factory.simgr()
    /// </summary>
    public SymbolicExecutionManager factory_simgr(SimState? state = null)
    {
        state ??= factory_entry_state();
        return new SymbolicExecutionManager(state, _project.ServiceProvider);
    }

    /// <summary>
    /// Create entry state - compatible with angr.factory.entry_state()
    /// </summary>
    public SimState factory_entry_state(ulong? addr = null)
    {
        // Use specified address, or project's entry point, or fallback to 0x400000
        var entryAddr = addr ?? _project.MainBinary?.EntryPoint ?? 0;
        var stateFactory = _project.ServiceProvider.GetRequiredService<IStateFactory>();
        var architecture = _project.Architecture ?? new MockArchitecture();
        return stateFactory.CreateState(entryAddr, architecture);
    }

    /// <summary>
    /// Create blank state - compatible with angr.factory.blank_state()
    /// </summary>
    public SimState factory_blank_state(ulong addr = 0)
    {
        var stateFactory = _project.ServiceProvider.GetRequiredService<IStateFactory>();
        var state = stateFactory.CreateState(addr, _project.Architecture);
        
        // Clear any default initialization (make it truly "blank")
        state.Memory.Clear();
        state.Registers.Clear();
        
        return state;
    }

    /// <summary>
    /// Create call state - compatible with angr.factory.call_state()
    /// </summary>
    public SimState factory_call_state(ulong addr, params object[] args)
    {
        var state = factory_blank_state(addr);
        
        // Set up calling convention (simplified for compatibility)
        var cc = _project.Architecture.Name.ToLower() switch
        {
            "amd64" => SetupAmd64CallState(state, args),
            "x86" => SetupX86CallState(state, args),
            "arm" => SetupArmCallState(state, args),
            _ => state
        };
        
        return state;
    }

    #endregion

    #region Python angr-style Exploration Methods

    /// <summary>
    /// Find addresses - compatible with angr pattern: proj.factory.simgr().explore(find=addr)
    /// </summary>
    public List<SimState> explore_find(ulong findAddr, ulong? avoidAddr = null, int maxSteps = 1000)
    {
        var simgr = factory_simgr();
        
        for (int step = 0; step < maxSteps && simgr.Active.Any(); step++)
        {
            simgr.Step();
            
            // Check if we found the target
            var foundStates = simgr.Active.Where(s => s.Address == findAddr).Cast<SimState>().ToList();
            if (foundStates.Any())
            {
                return foundStates;
            }
            
            // Remove states that hit avoid address
            if (avoidAddr.HasValue)
            {
                simgr.RemoveActiveStates(s => s.Address == avoidAddr.Value);
            }
        }
        
        return new List<SimState>();
    }

    /// <summary>
    /// Symbolic exploration with Python angr-like interface
    /// </summary>
    public ExplorationResult explore(
        Func<SimState, bool>? find = null,
        Func<SimState, bool>? avoid = null,
        int maxSteps = 1000,
        int maxStates = 100)
    {
        var simgr = factory_simgr();
        var foundStates = new List<SimState>();
        var avoidedStates = new List<SimState>();
        
        for (int step = 0; step < maxSteps && simgr.Active.Count > 0 && simgr.Active.Count < maxStates; step++)
        {
            simgr.Step();
            
            if (find != null)
            {
                var found = simgr.Active.Cast<SimState>().Where(find).ToList();
                foundStates.AddRange(found);
                foreach (var state in found)
                {
                    simgr.RemoveActiveStates(s => s == state);
                }
            }
            
            if (avoid != null)
            {
                var avoided = simgr.Active.Cast<SimState>().Where(avoid).ToList();
                avoidedStates.AddRange(avoided);
                foreach (var state in avoided)
                {
                    simgr.RemoveActiveStates(s => s == state);
                }
            }
        }
        
        return new ExplorationResult
        {
            Found = foundStates.Cast<SimState>().ToList(),
            Avoided = avoidedStates.Cast<SimState>().ToList(),
            Active = simgr.Active.Cast<SimState>().ToList(),
            Steps = Math.Min(maxSteps, simgr.Active.Count > 0 ? maxSteps : foundStates.Count > 0 ? maxSteps : maxSteps)
        };
    }

    #endregion

    #region Python angr-style Convenience Properties

    /// <summary>
    /// Knowledge base access - compatible with angr.kb
    /// </summary>
    public KnowledgeBase kb => _project.KnowledgeBase;

    /// <summary>
    /// Analyses namespace - compatible with angr.analyses
    /// </summary>
    public AnalysesNamespace analyses => new AnalysesNamespace(this);

    /// <summary>
    /// Factory namespace - compatible with angr.factory
    /// </summary>
    public FactoryNamespace factory => new FactoryNamespace(this);

    #endregion

    #region Helper Methods

    private SimState SetupAmd64CallState(SimState state, object[] args)
    {
        // AMD64 System V ABI: RDI, RSI, RDX, RCX, R8, R9, then stack
        var registers = new[] { "rdi", "rsi", "rdx", "rcx", "r8", "r9" };
        
        for (int i = 0; i < Math.Min(args.Length, registers.Length); i++)
        {
            if (args[i] is ulong addr)
            {
                state.Registers.Set(registers[i], state.Solver.CreateBitVector(addr, 64));
            }
        }
        
        return state;
    }

    private SimState SetupX86CallState(SimState state, object[] args)
    {
        // x86 calling convention: arguments on stack
        var stackPointer = state.Registers.Get("esp").Value;
        
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] is uint value)
            {
                var addr = (ulong)(stackPointer ?? 0) + (ulong)((i + 1) * 4);
                state.Memory.Store(addr, state.Solver.CreateBitVector(value, 32));
            }
        }
        
        return state;
    }

    private SimState SetupArmCallState(SimState state, object[] args)
    {
        // ARM AAPCS: R0-R3, then stack
        var registers = new[] { "r0", "r1", "r2", "r3" };
        
        for (int i = 0; i < Math.Min(args.Length, registers.Length); i++)
        {
            if (args[i] is uint value)
            {
                state.Registers.Set(registers[i], state.Solver.CreateBitVector(value, 32));
            }
        }
        
        return state;
    }

    private static IServiceProvider CreateDefaultServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddConsole());
        services.AddSharpAngrServices();
        return services.BuildServiceProvider();
    }

    
    #endregion
    
    /// <summary>
    /// Dispose of resources
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                _project?.Dispose();
            }
            _disposed = true;
        }
    }
}/// <summary>
/// Namespace class to provide Python angr-like analyses.* access
/// </summary>
public class AnalysesNamespace
{
    private readonly AngrProject _project;

    public AnalysesNamespace(AngrProject project)
    {
        _project = project;
    }

    public CFGFast CFGFast(bool normalize = false, bool force_complete_scan = true) =>
        _project.analyses_CFGFast(normalize, force_complete_scan);

    public VariableRecovery VariableRecovery(CFGFast? cfg = null) =>
        _project.analyses_VariableRecovery(cfg);

    public Decompiler Decompiler(CFGFast? cfg = null, VariableRecovery? variableRecovery = null) =>
        _project.analyses_Decompiler(cfg, variableRecovery);

    public BinaryAnalysisTools BinaryAnalysis() =>
        _project.analyses_BinaryAnalysis();
}

/// <summary>
/// Namespace class to provide Python angr-like factory.* access
/// </summary>
public class FactoryNamespace
{
    private readonly AngrProject _project;

    public FactoryNamespace(AngrProject project)
    {
        _project = project;
    }

    public SymbolicExecutionManager simgr(SimState? state = null) =>
        _project.factory_simgr(state);

    public SimState entry_state(ulong? addr = null) =>
        _project.factory_entry_state(addr);

    public SimState blank_state(ulong addr = 0) =>
        _project.factory_blank_state(addr);

    public SimState call_state(ulong addr, params object[] args) =>
        _project.factory_call_state(addr, args);
}

/// <summary>
/// Result of symbolic exploration
/// </summary>
public class ExplorationResult
{
    public List<SimState> Found { get; set; } = new();
    public List<SimState> Avoided { get; set; } = new();
    public List<SimState> Active { get; set; } = new();
    public int Steps { get; set; }
}

/// <summary>
/// Extension methods for even more Python angr-like syntax
/// </summary>
public static class AngrCompatibilityExtensions
{
    /// <summary>
    /// Python-style property access for addresses
    /// </summary>
    public static ulong addr(this SimState state) => state.Address;

    /// <summary>
    /// Python-style solver access
    /// </summary>
    public static IConstraintSolver solver(this SimState state) => state.Solver;

    /// <summary>
    /// Python-style memory access
    /// </summary>
    public static ISymbolicMemory memory(this SimState state) => state.Memory;

    /// <summary>
    /// Python-style register access
    /// </summary>
    public static SharpAngr.Core.Memory.IRegisterState regs(this SimState state) => state.Registers;

    /// <summary>
    /// Python-style evaluation - state.solver.eval(expr)
    /// </summary>
    public static ulong eval(this IConstraintSolver solver, ISymbolicValue value)
    {
        // Simple evaluation - return 0 for now (this would need proper implementation)
        return 0;
    }

    /// <summary>
    /// Python-style evaluation with multiple solutions
    /// </summary>
    public static List<ulong> eval_upto(this IConstraintSolver solver, ISymbolicValue value, int count)
    {
        // Simple implementation - return list with single zero value for now
        return new List<ulong> { 0 };
    }
}

/// <summary>
/// Static factory class for Python angr-like project creation
/// </summary>
public static class Angr
{
    /// <summary>
    /// Create project - compatible with angr.Project(filename)
    /// </summary>
    public static AngrProject Project(string filename, IServiceProvider? serviceProvider = null)
    {
        serviceProvider ??= CreateDefaultServiceProvider();
        return new AngrProject(filename, serviceProvider);
    }

    /// <summary>
    /// Create project from binary data
    /// </summary>
    public static AngrProject Project(byte[] binaryData, string filename = "binary", IServiceProvider? serviceProvider = null)
    {
        return new AngrProject(binaryData, filename, serviceProvider);
    }

    private static IServiceProvider CreateDefaultServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddConsole());
        services.AddSharpAngrServices();
        return services.BuildServiceProvider();
    }
}

/// <summary>
/// Mock architecture for fallback when no architecture is available
/// </summary>
internal class MockArchitecture : IArchitecture
{
    public string Name => "x86_64";
    public int Bits => 64;
    public bool BigEndian => false;
    public int InstructionAlignment => 1;
    public int StackAlignment => 16;
    public string ProgramCounterName => "rip";
    public string StackPointerName => "rsp";
    public string? BasePointerName => "rbp";
    public IReadOnlyList<string> RegisterNames => new List<string> { "rax", "rbx", "rcx", "rdx", "rsp", "rbp", "rip" };
    
    public int GetRegisterSize(string registerName) => 8;
    public bool IsValidRegister(string registerName) => RegisterNames.Contains(registerName);
}