# SharpAngr API Documentation

## Overview

SharpAngr is a high-performance C# port of the angr binary analysis framework, leveraging CSEx VEX IR for 3x-5x performance improvements while maintaining API compatibility with Python angr workflows.

## Table of Contents

- [Quick Start](#quick-start)
- [API Compatibility](#api-compatibility)
- [Core Components](#core-components)
- [Analysis Framework](#analysis-framework)
- [Advanced Features](#advanced-features)
- [Configuration](#configuration)
- [Performance Optimization](#performance-optimization)
- [Examples](#examples)

## Quick Start

### Basic Binary Analysis

```csharp
using SharpAngr.Core.API;

// Load binary (just like angr.Project)
var proj = SharpAngrFactory.Project("example.exe");

// Get basic information
Console.WriteLine($"Architecture: {proj.Arch.Name}");
Console.WriteLine($"Entry point: 0x{proj.Entry:X}");

// Create CFG (like project.analyses.CFGFast())
var cfg = proj.CFG(normalize: true);
Console.WriteLine($"Functions found: {cfg.Functions.Count}");

// Get functions (like project.kb.functions)
foreach (var (addr, func) in proj.KB_Functions)
{
    Console.WriteLine($"Function at 0x{addr:X}: {func.Name}");
}
```

### Function Decompilation

```csharp
// Get main function
var main_func = proj.GetMainFunction();

// Variable recovery (like project.analyses.VariableRecovery)
var var_recovery = proj.VariableRecovery(main_func);

// Decompile function (like project.analyses.Decompiler)
var decompiler = proj.Decompiler(main_func);
var result = decompiler.Decompile();

Console.WriteLine("Decompiled code:");
Console.WriteLine(result.Code);
```

## API Compatibility

SharpAngr provides a compatibility layer that mimics Python angr's API while leveraging C# performance advantages.

### Project Creation

| Python angr | SharpAngr |
|-------------|-----------|
| `angr.Project("binary")` | `SharpAngrFactory.Project("binary")` |
| `project.arch` | `proj.Arch` |
| `project.entry` | `proj.Entry` |
| `project.kb.functions` | `proj.KB_Functions` |

### Analysis Creation

| Python angr | SharpAngr |
|-------------|-----------|
| `project.analyses.CFGFast()` | `proj.CFG()` |
| `project.analyses.VariableRecovery(func)` | `proj.VariableRecovery(func)` |
| `project.analyses.Decompiler(func)` | `proj.Decompiler(func)` |

### State Creation

| Python angr | SharpAngr |
|-------------|-----------|
| `project.factory.entry_state()` | `proj.Factory_Entry_State()` |
| `project.factory.blank_state(addr)` | `proj.Factory_Blank_State(addr)` |
| `project.factory.call_state(addr, args)` | `proj.Factory_Call_State(addr, args)` |

### Simulation

| Python angr | SharpAngr |
|-------------|-----------|
| `project.factory.simgr(state)` | `proj.Simgr(state)` |
| `simgr.step()` | `simgr.Step()` |
| `simgr.explore(find=addr)` | `simgr.Explore(find: s => s.Address == addr)` |

## Core Components

### 1. Project Class

The main entry point for binary analysis, similar to angr's Project class.

```csharp
public class Project
{
    public LoadedBinary Binary { get; }
    public IArchitecture Architecture { get; }
    
    public Project(string filename);
    public static Project FromBytes(byte[] data, string filename);
}
```

### 2. AngrCompatAPI

Enhanced API layer providing Python angr-like convenience methods.

```csharp
public class AngrCompatAPI
{
    // Basic properties
    public LoadedBinary Binary { get; }
    public IArchitecture Arch { get; }
    public BigInteger Entry { get; }
    
    // Analysis methods
    public CFGFast CFG(bool normalize = false, ...);
    public VariableRecovery VariableRecovery(Function func);
    public Decompiler Decompiler(Function func);
    
    // Factory methods
    public SimState Factory_Entry_State(...);
    public SimulationManager Simgr(SimState state);
}
```

### 3. Configuration System

Flexible configuration with fluent API:

```csharp
new SharpAngrConfigBuilder()
    .WithCFG(cfg => cfg.Normalize(true).ResolveIndirectJumps(true))
    .WithDecompiler(dec => dec.OptimizeExpressions(true))
    .WithPerformance(perf => perf.EnableParallelAnalysis(true))
    .Apply();
```

## Analysis Framework

### Control Flow Analysis

#### CFGFast

Fast control flow graph construction with advanced options:

```csharp
var cfg = proj.CFG(
    normalize: true,                    // Normalize CFG structure
    resolve_indirect_jumps: true,       // Resolve indirect jumps
    force_complete_scan: true,          // Scan entire binary
    function_addrs: specificFunctions,  // Target specific functions
    data_references: true,              // Include data references
    cross_references: true              // Include cross-references
);

// Access functions and basic blocks
foreach (var func in cfg.Functions.Values)
{
    Console.WriteLine($"Function: {func.Name} at 0x{func.Address:X}");
    Console.WriteLine($"  Basic blocks: {func.BasicBlocks.Count}");
    Console.WriteLine($"  Size: {func.Size} bytes");
}
```

### Data Flow Analysis

#### Variable Recovery

Advanced variable analysis with type inference:

```csharp
var var_recovery = proj.VariableRecovery(function);
var variables = var_recovery.VariableManager.Variables;

foreach (var variable in variables)
{
    Console.WriteLine($"Variable: {variable.Name}");
    Console.WriteLine($"  Type: {variable.Type}");
    Console.WriteLine($"  Location: {variable.Location}");
    Console.WriteLine($"  Size: {variable.Size}");
}
```

#### Reaching Definitions

Track variable definitions across the program:

```csharp
var reaching_defs = proj.ReachingDefinitions(function);
var definitions = reaching_defs.Definitions;

foreach (var (location, defs) in definitions)
{
    Console.WriteLine($"At 0x{location:X}:");
    foreach (var def in defs)
    {
        Console.WriteLine($"  {def.Variable} = {def.Expression}");
    }
}
```

### Decompilation

#### High-Level Code Generation

Transform binary code to readable high-level language:

```csharp
var decompiler = proj.Decompiler(function);
var result = decompiler.Decompile();

Console.WriteLine("Decompiled C code:");
Console.WriteLine(result.Code);

// Access structured representation
foreach (var statement in result.Statements)
{
    Console.WriteLine($"Statement: {statement.Type}");
    Console.WriteLine($"  Expression: {statement.Expression}");
}
```

#### Structural Analysis

Recover high-level program structures:

```csharp
var structural = new StructuralAnalysis(binary, cfg, function);
var structure = structural.RecoverStructure();

Console.WriteLine("Control flow structures:");
foreach (var loop in structure.Loops)
{
    Console.WriteLine($"Loop at 0x{loop.Header:X} (type: {loop.Type})");
}

foreach (var conditional in structure.Conditionals)
{
    Console.WriteLine($"If-statement at 0x{conditional.Condition:X}");
}
```

## Advanced Features

### Security Analysis

#### Buffer Overflow Detection

Comprehensive vulnerability analysis:

```csharp
var security = proj.SecurityAnalysis();
var result = security.AnalyzeVulnerabilities();

Console.WriteLine($"Vulnerabilities found: {result.Vulnerabilities.Count}");

foreach (var vuln in result.Vulnerabilities)
{
    Console.WriteLine($"{vuln.Type} at 0x{vuln.Address:X}");
    Console.WriteLine($"  Severity: {vuln.Severity}");
    Console.WriteLine($"  Description: {vuln.Description}");
    
    if (vuln.Type == VulnerabilityType.BufferOverflow)
    {
        Console.WriteLine($"  Buffer size: {vuln.Details["buffer_size"]}");
        Console.WriteLine($"  Overflow potential: {vuln.Details["overflow_size"]}");
    }
}
```

#### Stack Analysis

Advanced stack frame and calling convention analysis:

```csharp
var stack_tracker = new StackPointerTracker(binary, cfg);
var stack_result = stack_tracker.AnalyzeStackUsage();

foreach (var (func, frame_info) in stack_result.StackFrames)
{
    Console.WriteLine($"Function 0x{func.Address:X}:");
    Console.WriteLine($"  Stack size: {frame_info.FrameSize}");
    Console.WriteLine($"  Local variables: {frame_info.LocalVariables.Count}");
    Console.WriteLine($"  Calling convention: {frame_info.CallingConvention}");
}
```

### Binary Analysis Tools

#### Library Function Identification

Automatic identification of standard library functions:

```csharp
var identifier = proj.Identifier();
var result = identifier.IdentifyLibraryFunctions();

// Group by library
var by_library = result.IdentifiedFunctions.GroupBy(f => f.Library);

foreach (var library in by_library)
{
    Console.WriteLine($"\n{library.Key} functions:");
    foreach (var func in library)
    {
        Console.WriteLine($"  0x{func.Address:X}: {func.Name}");
        if (func.Signature != null)
        {
            var sig = func.Signature;
            var params_str = string.Join(", ", sig.ParameterTypes);
            Console.WriteLine($"    {sig.ReturnType} {func.Name}({params_str})");
        }
    }
}
```

#### Binary Comparison (BinDiff)

Compare two binaries for patch analysis:

```csharp
var proj1 = SharpAngrFactory.Project("version1.exe");
var proj2 = SharpAngrFactory.Project("version2.exe");

var bindiff = proj1.BinDiff(proj2.Binary);
var result = bindiff.Compare();

Console.WriteLine($"Similarity: {result.Similarity:P2}");
Console.WriteLine($"Matched functions: {result.MatchedFunctions.Count}");
Console.WriteLine($"New functions: {result.NewFunctions.Count}");
Console.WriteLine($"Modified functions: {result.ModifiedFunctions.Count}");

// Analyze function changes
foreach (var match in result.MatchedFunctions)
{
    if (match.Similarity < 0.9) // Functions with significant changes
    {
        Console.WriteLine($"Modified function:");
        Console.WriteLine($"  0x{match.Function1.Address:X} -> 0x{match.Function2.Address:X}");
        Console.WriteLine($"  Similarity: {match.Similarity:P2}");
        Console.WriteLine($"  Changes: {string.Join(", ", match.Differences)}");
    }
}
```

### C++ Analysis

#### Virtual Table Analysis

Comprehensive C++ object-oriented analysis:

```csharp
var vtable_finder = proj.VtableFinder();
var result = vtable_finder.Analyze();

Console.WriteLine($"Classes found: {result.ClassesIdentified}");

foreach (var (class_name, class_def) in result.Classes)
{
    Console.WriteLine($"\nClass: {class_name}");
    Console.WriteLine($"  Vtable: 0x{class_def.PrimaryVtableAddress:X}");
    Console.WriteLine($"  Type: {class_def.Type}");
    Console.WriteLine($"  Base classes: {string.Join(", ", class_def.BaseClasses)}");
    
    Console.WriteLine($"  Virtual methods:");
    foreach (var method in class_def.VirtualMethods)
    {
        Console.WriteLine($"    [{method.VtableIndex}] {method.Name} at 0x{method.Address:X}");
        if (method.OverriddenMethod != null)
        {
            Console.WriteLine($"      Overrides: {method.OverriddenMethod.Name}");
        }
    }
}

// Analyze inheritance hierarchies
foreach (var class_def in result.Classes.Values)
{
    var hierarchy = vtable_finder.GetClassHierarchy(class_def.Name);
    if (hierarchy != null && hierarchy.BaseClasses.Count > 0)
    {
        Console.WriteLine($"\nInheritance hierarchy for {class_def.Name}:");
        PrintHierarchy(hierarchy, 0);
    }
}

static void PrintHierarchy(ClassHierarchy hierarchy, int depth)
{
    var indent = new string(' ', depth * 2);
    Console.WriteLine($"{indent}{hierarchy.ClassName}");
    foreach (var base_class in hierarchy.BaseClasses)
    {
        PrintHierarchy(base_class, depth + 1);
    }
}
```

### Hook Generation

#### Automatic Hook Creation

Generate hooks for dynamic analysis:

```csharp
var hooker = proj.StaticHooker();
var result = hooker.GenerateHooks();

Console.WriteLine($"Hooks generated: {result.HooksGenerated}");

// Print hook types
var hook_types = result.Hooks.Values.GroupBy(h => h.Type);
foreach (var type_group in hook_types)
{
    Console.WriteLine($"{type_group.Key}: {type_group.Count()} hooks");
}

// Generate instrumentation code
Console.WriteLine("\nInstrumentation code:");
Console.WriteLine(result.OrchestrationCode);

// Custom hook generation
var main_func = proj.GetMainFunction();
if (main_func != null)
{
    var custom_hook = hooker.GenerateHook(
        main_func, 
        HookType.FunctionTracing, 
        HookTrigger.BeforeExecution
    );
    
    if (custom_hook != null)
    {
        Console.WriteLine($"\nCustom hook for main:");
        Console.WriteLine(custom_hook.Code);
    }
}
```

## Configuration

### Global Configuration

Configure SharpAngr behavior globally:

```csharp
// Set global defaults
SharpAngrConfig.Analysis.CFG.DefaultNormalize = true;
SharpAngrConfig.Analysis.Decompiler.OptimizeExpressions = true;
SharpAngrConfig.Performance.EnableParallelAnalysis = true;
SharpAngrConfig.Performance.MaxThreads = 8;

// Or use fluent configuration
new SharpAngrConfigBuilder()
    .WithCFG(cfg => cfg
        .Normalize(true)
        .ResolveIndirectJumps(true)
        .MaxFunctionSize(0x20000))
    .WithVariableRecovery(vr => vr
        .UseTypeInference(true)
        .RecoverStackVariables(true))
    .WithDecompiler(dec => dec
        .OptimizeExpressions(true)
        .RecoverStructures(true)
        .OutputLanguage("C"))
    .WithSecurity(sec => sec
        .DetectBufferOverflows(true)
        .CheckStackIntegrity(true))
    .WithPerformance(perf => perf
        .EnableParallelAnalysis(true)
        .MaxThreads(Environment.ProcessorCount)
        .AnalysisTimeout(TimeSpan.FromMinutes(15)))
    .Apply();
```

### Analysis-Specific Options

Configure individual analyses:

```csharp
// CFG with specific options
var cfg = proj.CFG(
    normalize: true,
    resolve_indirect_jumps: true,
    force_complete_scan: false,
    start: 0x401000,
    end: 0x402000,
    function_addrs: new HashSet<BigInteger> { 0x401000, 0x401500 }
);

// Variable recovery with options
var var_options = new VariableRecoveryOptions
{
    UseTypeInference = true,
    RecoverStackVariables = true,
    RecoverGlobalVariables = false,
    MaxVariableSize = 2048
};
var var_recovery = new VariableRecovery(binary, cfg, function, var_options);

// Decompiler with options
var decomp_options = new DecompilerOptions
{
    OptimizeExpressions = true,
    RecoverStructures = true,
    InferTypes = true,
    OutputLanguage = "C",
    GenerateComments = true
};
var decompiler = new Decompiler(binary, cfg, function, var_recovery, struct_analysis, decomp_options);
```

## Performance Optimization

### Parallel Analysis

Enable parallel processing for better performance:

```csharp
// Global parallel analysis
SharpAngrConfig.Performance.EnableParallelAnalysis = true;
SharpAngrConfig.Performance.MaxThreads = Environment.ProcessorCount;

// Parallel CFG construction
var cfg = proj.CFG(force_complete_scan: true); // Automatically uses parallel processing

// Parallel function analysis
var functions = cfg.Functions.Values.ToList();
var analysis_results = functions.AsParallel()
    .WithDegreeOfParallelism(8)
    .Select(func => new
    {
        Function = func,
        Variables = proj.VariableRecovery(func),
        Decompiled = proj.Decompiler(func).Decompile()
    })
    .ToList();
```

### Memory Optimization

Optimize memory usage for large binaries:

```csharp
// Configure memory settings
SharpAngrConfig.Memory.LazyMemoryLoading = true;
SharpAngrConfig.Memory.CacheMemoryPages = true;
SharpAngrConfig.Memory.MaxMemoryUsage = 2 * 1024 * 1024 * 1024; // 2GB

// Use lazy loading for large binaries
var proj = SharpAngrFactory.Project("large_binary.exe");

// Process functions in batches to control memory usage
var functions = proj.KB_Functions.Values.ToList();
var batch_size = 100;

for (int i = 0; i < functions.Count; i += batch_size)
{
    var batch = functions.Skip(i).Take(batch_size);
    
    foreach (var func in batch)
    {
        // Process function
        var analysis = proj.VariableRecovery(func);
        // ... process results ...
        
        // Force garbage collection after batch
        if (i % (batch_size * 10) == 0)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }
}
```

### CSEx Optimization

Leverage CSEx VEX IR optimizations:

```csharp
// Enable VEX optimizations
SharpAngrConfig.Execution.UseVEXOptimizations = true;

// Use optimized execution engines
var engine_options = new VEXEngineOptions
{
    OptimizeExpressions = true,
    CacheTranslations = true,
    EnableSIMDOptimizations = true
};

// Create optimized project
var proj = new Project("binary.exe");
// Analysis will automatically use CSEx optimizations
```

## Error Handling

### Exception Management

Handle analysis errors gracefully:

```csharp
try
{
    var proj = SharpAngrFactory.Project("binary.exe");
    var cfg = proj.CFG();
}
catch (BinaryLoadException ex)
{
    Console.WriteLine($"Failed to load binary: {ex.Message}");
}
catch (ArchitectureNotSupportedException ex)
{
    Console.WriteLine($"Unsupported architecture: {ex.Message}");
}
catch (AnalysisException ex)
{
    Console.WriteLine($"Analysis failed: {ex.Message}");
    Console.WriteLine($"Analysis type: {ex.AnalysisType}");
    Console.WriteLine($"Error location: 0x{ex.Address:X}");
}

// Analysis-specific error handling
var functions = cfg.Functions.Values;
var successful_analyses = new List<DecompilerResult>();

foreach (var func in functions)
{
    try
    {
        var decompiler = proj.Decompiler(func);
        var result = decompiler.Decompile();
        successful_analyses.Add(result);
    }
    catch (DecompilationException ex)
    {
        Console.WriteLine($"Failed to decompile function at 0x{func.Address:X}: {ex.Message}");
        // Continue with other functions
    }
}

Console.WriteLine($"Successfully decompiled {successful_analyses.Count}/{functions.Count} functions");
```

### Timeout Handling

Handle long-running analyses:

```csharp
// Set global timeout
SharpAngrConfig.Performance.AnalysisTimeout = TimeSpan.FromMinutes(10);

// Or use cancellation tokens
var cts = new CancellationTokenSource(TimeSpan.FromMinutes(5));

try
{
    var analysis_task = Task.Run(() => 
    {
        var cfg = proj.CFG(force_complete_scan: true);
        return cfg;
    }, cts.Token);
    
    var cfg = await analysis_task;
    Console.WriteLine("Analysis completed successfully");
}
catch (OperationCanceledException)
{
    Console.WriteLine("Analysis timed out");
}
```

## Best Practices

### 1. Resource Management

```csharp
// Use using statements for proper disposal
using var proj = SharpAngrFactory.Project("binary.exe");

// Or dispose explicitly
var proj = SharpAngrFactory.Project("binary.exe");
try
{
    // Analysis code
}
finally
{
    proj.Dispose();
}
```

### 2. Progressive Analysis

```csharp
// Start with fast analyses, then progressively add more detailed ones
var proj = SharpAngrFactory.Project("binary.exe");

// Step 1: Basic CFG
var cfg = proj.CFG(force_complete_scan: false);
Console.WriteLine($"Quick CFG: {cfg.Functions.Count} functions");

// Step 2: Identify interesting functions
var identifier = proj.Identifier();
var lib_functions = identifier.IdentifyLibraryFunctions();
var user_functions = cfg.Functions.Values.Except(lib_functions.IdentifiedFunctions);

// Step 3: Detailed analysis on user functions only
foreach (var func in user_functions.Take(10)) // Limit to first 10
{
    var var_recovery = proj.VariableRecovery(func);
    var decompiler = proj.Decompiler(func);
    var result = decompiler.Decompile();
    
    Console.WriteLine($"Analyzed function at 0x{func.Address:X}");
}
```

### 3. Caching Analysis Results

```csharp
// Enable caching for better performance
SharpAngrConfig.Performance.EnableAnalysisCaching = true;

// Manual caching for custom workflows
var analysis_cache = new Dictionary<string, object>();

T GetOrAnalyze<T>(string key, Func<T> analyzer)
{
    if (analysis_cache.TryGetValue(key, out var cached))
        return (T)cached;
    
    var result = analyzer();
    analysis_cache[key] = result;
    return result;
}

// Usage
var cfg = GetOrAnalyze($"cfg_{proj.Filename}", () => proj.CFG());
var main_func = GetOrAnalyze("main_function", () => proj.GetMainFunction());
```

## Troubleshooting

### Common Issues

#### 1. Unsupported Binary Format
```csharp
try
{
    var proj = SharpAngrFactory.Project("unknown_format.bin");
}
catch (UnsupportedBinaryFormatException ex)
{
    Console.WriteLine($"Binary format not supported: {ex.Format}");
    Console.WriteLine("Supported formats: PE, ELF");
}
```

#### 2. Architecture Not Supported
```csharp
try
{
    var proj = SharpAngrFactory.Project("mips_binary.elf");
}
catch (ArchitectureNotSupportedException ex)
{
    Console.WriteLine($"Architecture {ex.Architecture} not supported");
    Console.WriteLine("Supported architectures: AMD64, x86, ARM, ARM64");
}
```

#### 3. Memory Issues with Large Binaries
```csharp
// For large binaries, use streaming analysis
var proj = SharpAngrFactory.Project("huge_binary.exe");

// Process functions in smaller batches
var functions = proj.KB_Functions.Values.ToList();
const int batch_size = 50;

for (int i = 0; i < functions.Count; i += batch_size)
{
    var batch = functions.Skip(i).Take(batch_size);
    
    // Process batch
    foreach (var func in batch)
    {
        // Analyze function
    }
    
    // Force cleanup
    GC.Collect();
}
```

### Debug Mode

Enable debug logging for troubleshooting:

```csharp
// Enable debug logging
SharpAngrConfig.Logging.EnableDebugLogging = true;
SharpAngrConfig.Logging.LogLevel = "Debug";
SharpAngrConfig.Logging.EnableVerboseOutput = true;

// Analysis will now produce detailed logs
var proj = SharpAngrFactory.Project("binary.exe");
var cfg = proj.CFG(); // Will log detailed CFG construction steps
```

## Migration from Python angr

### Common Patterns

| Python angr Pattern | SharpAngr Equivalent |
|---------------------|---------------------|
| `p = angr.Project("binary")` | `var p = SharpAngrFactory.Project("binary");` |
| `cfg = p.analyses.CFGFast()` | `var cfg = p.CFG();` |
| `state = p.factory.entry_state()` | `var state = p.Factory_Entry_State();` |
| `simgr = p.factory.simgr(state)` | `var simgr = p.Simgr(state);` |
| `simgr.step(n)` | `simgr.Step(count: n);` |
| `simgr.explore(find=addr)` | `simgr.Explore(find: s => s.Address == addr);` |

### Key Differences

1. **Type Safety**: C# provides compile-time type checking
2. **Performance**: 3x-5x faster execution through CSEx
3. **Memory Management**: Automatic garbage collection
4. **Parallel Processing**: Built-in parallel analysis support
5. **Configuration**: Fluent configuration API

### Migration Tips

1. **Use var for type inference** to maintain Python-like conciseness
2. **Leverage LINQ** for functional programming patterns
3. **Use async/await** for long-running analyses
4. **Take advantage of IntelliSense** for API discovery
5. **Use the configuration system** to set global defaults

## Examples

See the [examples directory](../examples/) for complete working examples including:

- Basic binary analysis workflows
- Advanced decompilation examples
- Security analysis demonstrations
- C++ analysis with vtable detection
- Hook generation for dynamic analysis
- Performance optimization techniques
- Error handling best practices

## API Reference

For detailed API documentation, see the individual class documentation:

- [Project](api/Project.md)
- [AngrCompatAPI](api/AngrCompatAPI.md)
- [CFGFast](api/CFGFast.md)
- [VariableRecovery](api/VariableRecovery.md)
- [Decompiler](api/Decompiler.md)
- [SecurityAnalysis](api/SecurityAnalysis.md)
- [VtableFinder](api/VtableFinder.md)
- [StaticHooker](api/StaticHooker.md)

## Contributing

See [CONTRIBUTING.md](../CONTRIBUTING.md) for guidelines on contributing to SharpAngr.

## License

SharpAngr is licensed under the same terms as angr. See [LICENSE](../LICENSE) for details.