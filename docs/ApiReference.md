# SharpAngr API Reference 📚

Complete API documentation for SharpAngr binary analysis framework.

## Table of Contents

1. [Core API](#core-api)
2. [Project Class](#project-class)
3. [Analysis Framework](#analysis-framework)
4. [Binary Loading](#binary-loading)
5. [Architecture Support](#architecture-support)
6. [Performance APIs](#performance-apis)
7. [Compatibility Layer](#compatibility-layer)
8. [Extension Points](#extension-points)

## Core API

### SharpAngr Namespace

The main namespace containing all SharpAngr functionality.

```csharp
namespace SharpAngr
{
    // Main entry points
    public class Project : IDisposable
    public class SharpAngrMain
    
    // Core analysis types
    public interface IAnalysis
    public abstract class ForwardAnalysis : IAnalysis
    public abstract class BackwardAnalysis : IAnalysis
}
```

### Main Entry Point

```csharp
public static class SharpAngrMain
{
    // Factory method for creating projects
    public static Project Load(string binaryPath, ILogger? logger = null)
    public static async Task<Project> LoadAsync(string binaryPath, ILogger? logger = null)
    
    // Version information
    public static Version Version { get; }
    public static string BuildInfo { get; }
}
```

## Project Class

The `Project` class is the main entry point for binary analysis.

### Constructor and Factory Methods

```csharp
public class Project : IDisposable
{
    // Primary factory method
    public static Project Load(string binaryPath, ILogger? logger = null)
    
    // Async factory method
    public static async Task<Project> LoadAsync(string binaryPath, ILogger? logger = null)
    
    // Advanced factory with options
    public static Project Load(string binaryPath, ProjectOptions options)
}
```

### Properties

```csharp
public class Project
{
    // Binary information
    public string BinaryPath { get; }
    public LoadedBinary Binary { get; }
    public IArchitecture Architecture { get; }
    public BinaryFormat BinaryFormat { get; }
    
    // Entry points and addresses
    public ulong EntryPoint { get; }
    public ulong BaseAddress { get; }
    
    // Symbol information
    public IReadOnlyList<Symbol> Symbols { get; }
    public IReadOnlyDictionary<string, ulong> Imports { get; }
    public IReadOnlyDictionary<string, ulong> Exports { get; }
    
    // Analysis access
    public AnalysesNamespace Analyses { get; }
    
    // Memory regions
    public IReadOnlyList<MemoryRegion> MemoryRegions { get; }
}
```

### Methods

```csharp
public class Project
{
    // Symbol resolution
    public Symbol? GetSymbol(string name)
    public Symbol? GetSymbolAt(ulong address)
    public IEnumerable<Symbol> GetSymbolsInRange(ulong start, ulong end)
    
    // Address utilities
    public bool IsValidAddress(ulong address)
    public MemoryRegion? GetMemoryRegion(ulong address)
    public byte[]? ReadBytes(ulong address, int count)
    
    // Analysis management
    public T GetOrCreateAnalysis<T>() where T : IAnalysis, new()
    public void ClearAnalysisCache()
    
    // Resource management
    public void Dispose()
}
```

### ProjectOptions

Configuration options for project creation:

```csharp
public class ProjectOptions
{
    // Loading options
    public bool LoadSymbols { get; set; } = true;
    public bool LoadImports { get; set; } = true;
    public bool LoadExports { get; set; } = true;
    
    // Architecture options
    public IArchitecture? ForceArchitecture { get; set; }
    public ulong? ForceBaseAddress { get; set; }
    public ulong? ForceEntryPoint { get; set; }
    
    // Performance options
    public bool EnableParallelProcessing { get; set; } = true;
    public int MaxMemoryUsageMB { get; set; } = 2048;
    
    // Logging
    public ILogger? Logger { get; set; }
    public LogLevel MinimumLogLevel { get; set; } = LogLevel.Information;
}
```

## Analysis Framework

### AnalysesNamespace

Central access point for all analysis types:

```csharp
public class AnalysesNamespace
{
    // Control flow analysis
    public CFGFast CFGFast()
    public CFGAccurate CFGAccurate()
    public CallGraph CallGraph()
    
    // Data flow analysis
    public VariableRecovery VariableRecovery()
    public ReachingDefinitions ReachingDefinitions()
    public DataDependencyGraph DataDependencyGraph()
    
    // High-level analysis
    public Decompiler Decompiler()
    public StructuralAnalysis StructuralAnalysis()
    
    // Binary analysis
    public BinaryAnalysisTools BinaryAnalysisTools()
    public StringAnalysis StringAnalysis()
    public CryptographicAnalysis CryptographicAnalysis()
    
    // Security analysis
    public VulnerabilityScanner VulnerabilityScanner()
    public TaintAnalysis TaintAnalysis()
    
    // Custom analysis
    public T GetAnalysis<T>() where T : IAnalysis, new()
    public T GetOrCreateAnalysis<T>() where T : IAnalysis, new()
}
```

### IAnalysis Interface

Base interface for all analysis types:

```csharp
public interface IAnalysis
{
    // Analysis metadata
    string Name { get; }
    Version Version { get; }
    string Description { get; }
    
    // Dependencies
    IReadOnlyList<Type> Dependencies { get; }
    
    // Lifecycle
    void Initialize(Project project);
    void Run();
    bool IsComplete { get; }
    
    // Results
    object GetResults();
    T GetResults<T>();
}
```

### ForwardAnalysis Base Class

Abstract base for forward data flow analyses:

```csharp
public abstract class ForwardAnalysis : IAnalysis
{
    // Configuration
    protected Project Project { get; }
    protected ILogger Logger { get; }
    
    // Analysis state
    protected bool IsInitialized { get; }
    protected bool IsRunning { get; }
    
    // Abstract methods to implement
    protected abstract void InitializeAnalysis();
    protected abstract void ProcessFunction(Function function);
    protected abstract void ProcessBasicBlock(BasicBlock block);
    protected abstract void ProcessInstruction(Instruction instruction);
    
    // Utility methods
    protected virtual bool ShouldAnalyzeFunction(Function function) => true;
    protected virtual void OnAnalysisStart() { }
    protected virtual void OnAnalysisComplete() { }
    
    // Results management
    protected abstract object GetAnalysisResults();
}
```

## Binary Loading

### LoadedBinary Class

Represents a loaded binary file:

```csharp
public class LoadedBinary
{
    // File information
    public string FilePath { get; }
    public string Name { get; }
    public long FileSize { get; }
    public BinaryFormat Format { get; }
    
    // Architecture and addressing
    public IArchitecture Architecture { get; }
    public ulong BaseAddress { get; }
    public ulong EntryPoint { get; }
    
    // Memory layout
    public IReadOnlyList<MemoryRegion> MemoryRegions { get; }
    public IReadOnlyList<Section> Sections { get; }
    
    // Symbol information
    public IReadOnlyList<Symbol> Symbols { get; }
    public IReadOnlyDictionary<string, ulong> Imports { get; }
    public IReadOnlyDictionary<string, ulong> Exports { get; }
    
    // Metadata
    public DateTime CompilationTime { get; }
    public string? Compiler { get; }
    public Dictionary<string, object> Metadata { get; }
}
```

### BinaryLoader Class

Handles loading different binary formats:

```csharp
public class BinaryLoader
{
    // Factory methods
    public static LoadedBinary LoadBinary(string filePath)
    public static async Task<LoadedBinary> LoadBinaryAsync(string filePath)
    
    // Format detection
    public static BinaryFormat DetectFormat(string filePath)
    public static BinaryFormat DetectFormat(byte[] header)
    
    // Supported formats
    public static IReadOnlyList<BinaryFormat> SupportedFormats { get; }
    
    // Registration for custom loaders
    public static void RegisterLoader<T>() where T : IBinaryFormatLoader, new()
}
```

### IBinaryFormatLoader Interface

Interface for implementing custom binary format loaders:

```csharp
public interface IBinaryFormatLoader
{
    // Format identification
    BinaryFormat Format { get; }
    bool CanLoad(string filePath);
    bool CanLoad(byte[] header);
    
    // Loading
    LoadedBinary Load(string filePath);
    Task<LoadedBinary> LoadAsync(string filePath);
    
    // Capabilities
    bool SupportsSymbols { get; }
    bool SupportsRelocations { get; }
    bool SupportsDynamicLinking { get; }
}
```

### Memory Management

```csharp
public class MemoryRegion
{
    // Address range
    public ulong StartAddress { get; }
    public ulong EndAddress { get; }
    public ulong Size { get; }
    
    // Properties
    public MemoryPermissions Permissions { get; }
    public string Name { get; }
    public string? SectionName { get; }
    
    // Data access
    public byte[] Data { get; }
    public bool IsInitialized { get; }
    
    // Utilities
    public bool Contains(ulong address)
    public byte[]? ReadBytes(ulong address, int count)
    public T? ReadStruct<T>(ulong address) where T : struct
}

[Flags]
public enum MemoryPermissions
{
    None = 0,
    Read = 1,
    Write = 2,
    Execute = 4,
    ReadWrite = Read | Write,
    ReadExecute = Read | Execute,
    All = Read | Write | Execute
}
```

## Architecture Support

### IArchitecture Interface

Defines CPU architecture capabilities:

```csharp
public interface IArchitecture
{
    // Basic properties
    string Name { get; }
    int Bits { get; }
    bool BigEndian { get; }
    int InstructionAlignment { get; }
    
    // Register information
    string ProgramCounterName { get; }
    string StackPointerName { get; }
    string? BasePointerName { get; }
    IReadOnlyList<string> RegisterNames { get; }
    
    // Register utilities
    int GetRegisterSize(string registerName);
    bool IsValidRegister(string registerName);
    RegisterCategory GetRegisterCategory(string registerName);
    
    // Instruction decoding
    Instruction DecodeInstruction(byte[] bytes, ulong address);
    IEnumerable<Instruction> DecodeInstructions(byte[] bytes, ulong startAddress);
    
    // Calling conventions
    IReadOnlyList<ICallingConvention> CallingConventions { get; }
    ICallingConvention DefaultCallingConvention { get; }
}
```

### Built-in Architectures

```csharp
// x86 32-bit
public class X86Architecture : IArchitecture
{
    public string Name => "x86";
    public int Bits => 32;
    // ... implementation
}

// x86-64
public class X64Architecture : IArchitecture
{
    public string Name => "x86_64";
    public int Bits => 64;
    // ... implementation
}

// ARM 32-bit
public class ARMArchitecture : IArchitecture
{
    public string Name => "arm";
    public int Bits => 32;
    // ... implementation
}

// ARM 64-bit
public class ARM64Architecture : IArchitecture
{
    public string Name => "arm64";
    public int Bits => 64;
    // ... implementation
}
```

### Instruction Representation

```csharp
public class Instruction
{
    // Basic properties
    public ulong Address { get; }
    public byte[] Bytes { get; }
    public string Mnemonic { get; }
    public string Operands { get; }
    public int Size { get; }
    
    // Semantics
    public InstructionType Type { get; }
    public IReadOnlyList<string> ReadRegisters { get; }
    public IReadOnlyList<string> WrittenRegisters { get; }
    
    // Control flow
    public bool IsCall { get; }
    public bool IsJump { get; }
    public bool IsReturn { get; }
    public bool IsConditional { get; }
    
    // Target resolution
    public ulong? GetJumpTarget();
    public ulong? GetCallTarget();
    public bool ReferencesAddress(ulong address);
    
    // String representation
    public override string ToString();
    public string ToDetailedString();
}

public enum InstructionType
{
    Unknown,
    Arithmetic,
    Logic,
    Memory,
    Control,
    Call,
    Return,
    System
}
```

## Control Flow Analysis

### CFGFast Class

Fast control flow graph generation:

```csharp
public class CFGFast : ForwardAnalysis
{
    // Results
    public IReadOnlyDictionary<ulong, Function> Functions { get; }
    public IReadOnlyDictionary<ulong, BasicBlock> BasicBlocks { get; }
    
    // Analysis methods
    public Function AnalyzeFunction(ulong address)
    public void AnalyzeAllFunctions()
    public void AnalyzeFunctionsInRange(ulong start, ulong end)
    
    // Utilities
    public Function? GetFunction(ulong address)
    public BasicBlock? GetBasicBlock(ulong address)
    public IEnumerable<Function> GetFunctionsCalling(ulong address)
    public IEnumerable<Function> GetFunctionsCalledBy(Function function)
}
```

### Function Class

Represents a function in the binary:

```csharp
public class Function
{
    // Basic properties
    public ulong Address { get; }
    public string? Name { get; }
    public int Size { get; }
    public bool IsThunk { get; }
    public bool IsLibraryFunction { get; }
    
    // Structure
    public IReadOnlyList<BasicBlock> BasicBlocks { get; }
    public BasicBlock EntryBlock { get; }
    public IReadOnlyList<BasicBlock> ExitBlocks { get; }
    
    // Call information
    public IReadOnlyList<ulong> CallSites { get; }
    public IReadOnlyList<ulong> CalledFunctions { get; }
    public IReadOnlyList<ulong> CallingFunctions { get; }
    
    // Analysis results
    public StackFrame? StackFrame { get; }
    public CallingConvention? CallingConvention { get; }
    
    // Utilities
    public bool Contains(ulong address)
    public BasicBlock? GetBasicBlock(ulong address)
    public IEnumerable<Instruction> GetInstructions()
}
```

### BasicBlock Class

Represents a basic block within a function:

```csharp
public class BasicBlock
{
    // Address range
    public ulong Address { get; }
    public ulong EndAddress { get; }
    public int Size { get; }
    
    // Parent function
    public Function Function { get; }
    
    // Instructions
    public IReadOnlyList<Instruction> Instructions { get; }
    
    // Control flow
    public IReadOnlyList<BasicBlock> Predecessors { get; }
    public IReadOnlyList<BasicBlock> Successors { get; }
    
    // Properties
    public bool IsEntryBlock { get; }
    public bool IsExitBlock { get; }
    public bool HasConditionalBranch { get; }
    public bool HasUnconditionalBranch { get; }
    
    // Utilities
    public bool Contains(ulong address)
    public Instruction? GetInstruction(ulong address)
}
```

## Variable Recovery

### VariableRecovery Class

Recovers variables and their types:

```csharp
public class VariableRecovery : ForwardAnalysis
{
    // Results
    public IReadOnlyList<Variable> Variables { get; }
    public IReadOnlyDictionary<Function, IReadOnlyList<Variable>> VariablesByFunction { get; }
    
    // Analysis options
    public VariableRecoveryOptions Options { get; set; }
    
    // Methods
    public void RecoverVariables()
    public void RecoverVariables(Function function)
    
    // Queries
    public IEnumerable<Variable> GetVariables(Function function)
    public IEnumerable<Variable> GetStackVariables(Function function)
    public IEnumerable<Variable> GetRegisterVariables(Function function)
    public Variable? GetVariable(string name)
}
```

### Variable Class

Represents a variable in the program:

```csharp
public class Variable
{
    // Identity
    public string Name { get; }
    public Function Function { get; }
    
    // Type information
    public DataType? Type { get; }
    public int Size { get; }
    
    // Location
    public VariableLocation Location { get; }
    public string? RegisterName { get; }
    public int StackOffset { get; }
    public ulong GlobalAddress { get; }
    
    // Analysis metadata
    public bool IsParameter { get; }
    public bool IsReturn { get; }
    public int ParameterIndex { get; }
    
    // Usage information
    public IReadOnlyList<ulong> ReadLocations { get; }
    public IReadOnlyList<ulong> WriteLocations { get; }
    
    // Utilities
    public bool IsUsedAt(ulong address)
    public bool IsDefinedAt(ulong address)
}

public enum VariableLocation
{
    Stack,
    Register,
    Global,
    Unknown
}
```

### DataType System

```csharp
public abstract class DataType
{
    public string Name { get; }
    public int Size { get; }
    public bool IsPointer { get; }
    public bool IsArray { get; }
    public bool IsStruct { get; }
}

public class PrimitiveType : DataType
{
    public PrimitiveKind Kind { get; }
    public bool IsSigned { get; }
}

public class PointerType : DataType
{
    public DataType PointeeType { get; }
}

public class ArrayType : DataType
{
    public DataType ElementType { get; }
    public int ElementCount { get; }
}

public class StructType : DataType
{
    public IReadOnlyList<StructField> Fields { get; }
}

public enum PrimitiveKind
{
    Void,
    Char,
    Short,
    Int,
    Long,
    Float,
    Double
}
```

## Decompilation

### Decompiler Class

High-level code generation:

```csharp
public class Decompiler : IAnalysis
{
    // Configuration
    public DecompilerOptions Options { get; set; }
    
    // Main methods
    public DecompiledFunction DecompileFunction(Function function)
    public async Task<DecompiledFunction> DecompileFunctionAsync(Function function)
    
    // Batch operations
    public IEnumerable<DecompiledFunction> DecompileAllFunctions()
    public async Task<IEnumerable<DecompiledFunction>> DecompileAllFunctionsAsync()
    
    // Utilities
    public string GenerateHeader(Function function)
    public string FormatSourceCode(string code)
}
```

### DecompiledFunction Class

Result of function decompilation:

```csharp
public class DecompiledFunction
{
    // Source function
    public Function Function { get; }
    
    // Generated code
    public string SourceCode { get; }
    public string Header { get; }
    public string Body { get; }
    
    // Quality metrics
    public double QualityScore { get; }
    public int VariableCount { get; }
    public int StatementCount { get; }
    
    // Metadata
    public TimeSpan DecompilationTime { get; }
    public DecompilerOptions Options { get; }
    
    // Structure information
    public IReadOnlyList<DecompiledVariable> Variables { get; }
    public IReadOnlyList<DecompiledStatement> Statements { get; }
}
```

### DecompilerOptions

Configuration for decompilation:

```csharp
public class DecompilerOptions
{
    // Code generation
    public string IndentString { get; set; } = "    ";
    public bool GenerateComments { get; set; } = true;
    public bool InlineSmallFunctions { get; set; } = false;
    
    // Variable naming
    public VariableNamingStrategy NamingStrategy { get; set; } = VariableNamingStrategy.Descriptive;
    public bool PreserveOriginalNames { get; set; } = true;
    
    // Type inference
    public bool EnableTypeInference { get; set; } = true;
    public bool AggressiveTypeInference { get; set; } = false;
    
    // Control flow
    public bool SimplifyControlFlow { get; set; } = true;
    public bool DetectLoops { get; set; } = true;
    public bool DetectSwitchStatements { get; set; } = true;
    
    // Performance
    public TimeSpan MaxDecompilationTime { get; set; } = TimeSpan.FromMinutes(5);
    public int MaxComplexity { get; set; } = 1000;
}

public enum VariableNamingStrategy
{
    Positional,    // var1, var2, etc.
    Typed,         // intVar1, ptrVar2, etc.
    Descriptive    // counter, filename, etc.
}
```

## Performance APIs

### PerformanceProfiler Class

Performance monitoring and analysis:

```csharp
public class PerformanceProfiler
{
    // Profiling methods
    public async Task<PerformanceResult> ProfileAsync<T>(string operationName, Func<Task<T>> operation)
    public PerformanceResult Profile<T>(string operationName, Func<T> operation)
    
    // Monitoring
    public void StartMonitoring(string sessionName)
    public void StopMonitoring()
    public PerformanceAnalysis GetCurrentAnalysis()
    
    // Configuration
    public bool EnableDetailedMetrics { get; set; }
    public bool EnableMemoryTracking { get; set; }
    public bool EnableGCTracking { get; set; }
}
```

### PerformanceResult Class

Results of performance profiling:

```csharp
public class PerformanceResult
{
    // Timing
    public string OperationName { get; }
    public long ElapsedMilliseconds { get; }
    public long ElapsedTicks { get; }
    
    // Memory
    public long MemoryUsedBytes { get; }
    public long PeakMemoryBytes { get; }
    public GCInfo GCCollections { get; }
    
    // Status
    public bool Success { get; }
    public Exception? Exception { get; }
    public object? Result { get; }
    
    // System info
    public SystemInfo SystemInfo { get; }
}
```

### PerformanceOptimizer Class

Automatic performance optimization:

```csharp
public class PerformanceOptimizer
{
    // Auto-tuning
    public async Task<AutoTuningResult> AutoTunePerformanceAsync()
    public ParallelOptimizationResult OptimizeParallelProcessing()
    
    // Component optimization
    public async Task<CFGOptimizationResult> OptimizeCFGGenerationAsync(CFGFast cfg)
    public async Task<VariableRecoveryOptimizationResult> OptimizeVariableRecoveryAsync(VariableRecovery varRecovery)
    
    // Manual optimization
    public void ApplyOptimizationRecommendations(IEnumerable<OptimizationRecommendation> recommendations)
}
```

## Compatibility Layer

### AngrProject Class

Python angr-compatible interface:

```csharp
namespace SharpAngr.Compatibility
{
    public class AngrProject : IDisposable
    {
        // Factory methods (Python angr style)
        public static AngrProject Load(string binaryPath)
        public static AngrProject Load(string binaryPath, Dictionary<string, object> options)
        
        // Properties (Python angr compatible)
        public string Filename { get; }
        public IArchitecture Arch { get; }
        public LoadedBinary Loader { get; }
        public ulong EntryPoint { get; }
        
        // Namespaces (Python angr style)
        public AnalysesNamespace Analyses { get; }
        public FactoryNamespace Factory { get; }
        
        // Utility methods
        public bool IsHooked(ulong address)
        public void Hook(ulong address, Action hook)
        public void Unhook(ulong address)
    }
    
    // Extension methods for Python-like syntax
    public static class AngrCompatibilityExtensions
    {
        public static CFGFast cfg_fast(this AnalysesNamespace analyses)
        public static VariableRecovery variable_recovery(this AnalysesNamespace analyses)
        public static Decompiler decompiler(this AnalysesNamespace analyses)
    }
}
```

## Extension Points

### Custom Analysis Registration

```csharp
// Custom analysis interface
public interface ICustomAnalysis : IAnalysis
{
    // Custom analysis methods
}

// Registration
public static class AnalysisRegistry
{
    public static void RegisterAnalysis<T>() where T : IAnalysis, new()
    public static void RegisterAnalysis<T>(Func<T> factory) where T : IAnalysis
    public static T CreateAnalysis<T>() where T : IAnalysis
}
```

### Plugin System

```csharp
public interface ISharpAngrPlugin
{
    string Name { get; }
    Version Version { get; }
    
    void Initialize(Project project);
    void OnAnalysisStart(IAnalysis analysis);
    void OnAnalysisComplete(IAnalysis analysis);
}

public static class PluginManager
{
    public static void RegisterPlugin<T>() where T : ISharpAngrPlugin, new()
    public static void RegisterPlugin(ISharpAngrPlugin plugin)
    public static IEnumerable<ISharpAngrPlugin> GetLoadedPlugins()
}
```

### Event System

```csharp
public static class SharpAngrEvents
{
    // Project events
    public static event EventHandler<ProjectLoadedEventArgs> ProjectLoaded;
    public static event EventHandler<ProjectDisposedEventArgs> ProjectDisposed;
    
    // Analysis events
    public static event EventHandler<AnalysisStartedEventArgs> AnalysisStarted;
    public static event EventHandler<AnalysisCompletedEventArgs> AnalysisCompleted;
    public static event EventHandler<AnalysisProgressEventArgs> AnalysisProgress;
    
    // Function events
    public static event EventHandler<FunctionDiscoveredEventArgs> FunctionDiscovered;
    public static event EventHandler<FunctionAnalyzedEventArgs> FunctionAnalyzed;
}
```

---

This API reference covers the complete SharpAngr public API. For implementation details and internal APIs, see the [Architecture Guide](ArchitectureGuide.md).

**Note**: This documentation reflects SharpAngr v1.0. API may evolve in future versions with appropriate deprecation notices.