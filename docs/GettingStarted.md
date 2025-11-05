# SharpAngr Getting Started Guide 🚀

Welcome to SharpAngr! This guide will help you get up and running with binary analysis in C#. Whether you're coming from Python angr or new to binary analysis, this guide covers everything you need to know.

## Table of Contents

1. [Prerequisites](#prerequisites)
2. [Installation](#installation)
3. [Your First Analysis](#your-first-analysis)
4. [Basic Concepts](#basic-concepts)
5. [Common Workflows](#common-workflows)
6. [Performance Tips](#performance-tips)
7. [Troubleshooting](#troubleshooting)
8. [Next Steps](#next-steps)

## Prerequisites

### System Requirements

- **Operating System**: Windows 10/11 (primary), Linux (experimental)
- **Runtime**: .NET 8.0 or later
- **Memory**: 4GB RAM minimum, 8GB recommended
- **Storage**: 500MB for SharpAngr + space for binaries to analyze

### Knowledge Requirements

- **C# Basics**: Familiarity with C# syntax and .NET concepts
- **Binary Analysis Concepts**: Understanding of executables, assembly, and reverse engineering basics
- **Optional**: Previous experience with Python angr (for migration)

## Installation

### Option 1: Clone and Build (Recommended)

```bash
# Clone the repository
git clone https://github.com/your-org/sharpAngr.git
cd sharpAngr

# Verify .NET installation
dotnet --version

# Restore dependencies
dotnet restore

# Build the solution
dotnet build --configuration Release

# Run tests to verify installation
dotnet test
```

### Option 2: NuGet Package (Coming Soon)

```bash
# Install SharpAngr via NuGet (future release)
dotnet add package SharpAngr
dotnet add package SharpAngr.Compatibility  # For Python angr compatibility
```

### Verify Installation

Create a simple test file to verify everything works:

```csharp
// TestInstallation.cs
using SharpAngr;

class Program
{
    static void Main()
    {
        Console.WriteLine("SharpAngr installation verified!");
        Console.WriteLine($"Version: {SharpAngr.Version.Current}");
    }
}
```

```bash
dotnet run TestInstallation.cs
```

## Your First Analysis

Let's perform a basic binary analysis step by step.

### Step 1: Prepare a Sample Binary

For this example, we'll create a simple test program:

```c
// sample.c
#include <stdio.h>

int add(int a, int b) {
    return a + b;
}

int main() {
    int result = add(5, 3);
    printf("Result: %d\n", result);
    return 0;
}
```

Compile it:
```bash
# Windows (Visual Studio)
cl sample.c /Fe:sample.exe

# Linux/WSL
gcc sample.c -o sample
```

### Step 2: Basic Analysis

```csharp
using SharpAngr;

class BasicAnalysisExample
{
    static async Task Main(string[] args)
    {
        // Load the binary
        using var project = SharpAngr.Project.Load("sample.exe");
        
        Console.WriteLine("=== Binary Information ===");
        Console.WriteLine($"Architecture: {project.Architecture.Name}");
        Console.WriteLine($"Format: {project.BinaryFormat}");
        Console.WriteLine($"Entry Point: 0x{project.EntryPoint:X}");
        Console.WriteLine($"Base Address: 0x{project.BaseAddress:X}");
        
        // Generate Control Flow Graph
        Console.WriteLine("\n=== Control Flow Analysis ===");
        var cfg = project.Analyses.CFGFast();
        
        Console.WriteLine($"Functions discovered: {cfg.Functions.Count}");
        
        // List functions
        foreach (var (address, function) in cfg.Functions.Take(5))
        {
            Console.WriteLine($"Function at 0x{address:X}:");
            Console.WriteLine($"  Name: {function.Name ?? "unnamed"}");
            Console.WriteLine($"  Basic blocks: {function.BasicBlocks.Count}");
            Console.WriteLine($"  Size: {function.Size} bytes");
        }
        
        // Variable recovery
        Console.WriteLine("\n=== Variable Analysis ===");
        var varRecovery = project.Analyses.VariableRecovery();
        
        Console.WriteLine($"Variables recovered: {varRecovery.Variables.Count}");
        
        // Show some variables
        var typedVars = varRecovery.Variables.Where(v => v.Type != null).Take(5);
        foreach (var variable in typedVars)
        {
            Console.WriteLine($"Variable {variable.Name}: {variable.Type} at {variable.Location}");
        }
        
        Console.WriteLine("\n=== Analysis Complete ===");
    }
}
```

### Step 3: Run the Analysis

```bash
dotnet run BasicAnalysisExample.cs
```

Expected output:
```
=== Binary Information ===
Architecture: x86_64
Format: PE
Entry Point: 0x401000
Base Address: 0x400000

=== Control Flow Analysis ===
Functions discovered: 3

Function at 0x401000:
  Name: main
  Basic blocks: 4
  Size: 64 bytes

Function at 0x401040:
  Name: add
  Basic blocks: 1
  Size: 16 bytes

=== Variable Analysis ===
Variables recovered: 8

Variable local_0: int at Stack
Variable local_1: int at Stack
Variable param_0: int at Register
Variable param_1: int at Register

=== Analysis Complete ===
```

## Basic Concepts

Understanding these core concepts will help you use SharpAngr effectively:

### 1. Project

The `Project` class is your main entry point:

```csharp
// Load a binary
using var project = SharpAngr.Project.Load("binary.exe");

// Access binary properties
var arch = project.Architecture;        // CPU architecture
var entryPoint = project.EntryPoint;    // Main entry address
var symbols = project.Symbols;          // Symbol table
var imports = project.Imports;          // Imported functions
```

### 2. Analyses

SharpAngr provides various analysis types through the `Analyses` property:

```csharp
var analyses = project.Analyses;

// Control flow analysis
var cfg = analyses.CFGFast();           // Fast CFG generation
var cfgAccurate = analyses.CFGAccurate(); // Accurate but slower CFG

// Data flow analysis
var varRecovery = analyses.VariableRecovery();
var reachingDefs = analyses.ReachingDefinitions();

// High-level analysis
var decompiler = analyses.Decompiler();
```

### 3. Functions and Basic Blocks

Functions contain basic blocks, which contain instructions:

```csharp
var cfg = project.Analyses.CFGFast();

foreach (var function in cfg.Functions.Values)
{
    Console.WriteLine($"Function {function.Name} at 0x{function.Address:X}");
    
    foreach (var basicBlock in function.BasicBlocks)
    {
        Console.WriteLine($"  Block 0x{basicBlock.Address:X} - 0x{basicBlock.EndAddress:X}");
        
        foreach (var instruction in basicBlock.Instructions)
        {
            Console.WriteLine($"    {instruction.Address:X}: {instruction.Mnemonic} {instruction.Operands}");
        }
    }
}
```

### 4. Variables

Variables represent data locations in the program:

```csharp
var varRecovery = project.Analyses.VariableRecovery();

foreach (var variable in varRecovery.Variables)
{
    Console.WriteLine($"Variable: {variable.Name}");
    Console.WriteLine($"  Type: {variable.Type}");
    Console.WriteLine($"  Location: {variable.Location}");
    Console.WriteLine($"  Size: {variable.Size} bytes");
    
    if (variable.Location == VariableLocation.Stack)
    {
        Console.WriteLine($"  Stack offset: {variable.StackOffset}");
    }
}
```

## Common Workflows

### Workflow 1: Function Analysis

```csharp
using var project = SharpAngr.Project.Load("binary.exe");

// Find a specific function
var cfg = project.Analyses.CFGFast();
var targetFunction = cfg.Functions.Values
    .FirstOrDefault(f => f.Name?.Contains("main") == true);

if (targetFunction != null)
{
    Console.WriteLine($"Analyzing function: {targetFunction.Name}");
    
    // Analyze control flow
    Console.WriteLine($"Basic blocks: {targetFunction.BasicBlocks.Count}");
    Console.WriteLine($"Call sites: {targetFunction.CallSites.Count}");
    
    // Recover variables in this function
    var varRecovery = project.Analyses.VariableRecovery();
    var functionVars = varRecovery.Variables
        .Where(v => v.Function == targetFunction);
    
    Console.WriteLine($"Local variables: {functionVars.Count()}");
    
    // Decompile the function
    var decompiler = project.Analyses.Decompiler();
    var decompiledCode = decompiler.DecompileFunction(targetFunction);
    
    Console.WriteLine("Decompiled code:");
    Console.WriteLine(decompiledCode.SourceCode);
}
```

### Workflow 2: Security Analysis

```csharp
using var project = SharpAngr.Project.Load("binary.exe");
var cfg = project.Analyses.CFGFast();

// Look for potentially dangerous functions
var dangerousFunctions = new[] { "strcpy", "strcat", "sprintf", "gets" };

foreach (var function in cfg.Functions.Values)
{
    foreach (var basicBlock in function.BasicBlocks)
    {
        foreach (var instruction in basicBlock.Instructions)
        {
            if (instruction.Mnemonic == "call")
            {
                var target = instruction.GetCallTarget();
                var targetSymbol = project.Symbols.FirstOrDefault(s => s.Address == target);
                
                if (targetSymbol != null && dangerousFunctions.Contains(targetSymbol.Name))
                {
                    Console.WriteLine($"Warning: Dangerous function call found!");
                    Console.WriteLine($"Function: {targetSymbol.Name}");
                    Console.WriteLine($"Location: 0x{instruction.Address:X}");
                    Console.WriteLine($"In function: {function.Name ?? "unnamed"}");
                }
            }
        }
    }
}
```

### Workflow 3: Cross-Reference Analysis

```csharp
using var project = SharpAngr.Project.Load("binary.exe");
var cfg = project.Analyses.CFGFast();

// Find all references to a specific address
var targetAddress = 0x401000UL;

Console.WriteLine($"Finding references to 0x{targetAddress:X}:");

foreach (var function in cfg.Functions.Values)
{
    foreach (var basicBlock in function.BasicBlocks)
    {
        foreach (var instruction in basicBlock.Instructions)
        {
            if (instruction.ReferencesAddress(targetAddress))
            {
                Console.WriteLine($"Reference found at 0x{instruction.Address:X}");
                Console.WriteLine($"  Instruction: {instruction}");
                Console.WriteLine($"  Function: {function.Name ?? "unnamed"}");
            }
        }
    }
}
```

## Performance Tips

### 1. Use Fast Analyses for Exploration

```csharp
// Use CFGFast for initial exploration
var cfg = project.Analyses.CFGFast();

// Switch to CFGAccurate only when needed
if (needsPrecision)
{
    var accurateCfg = project.Analyses.CFGAccurate();
}
```

### 2. Enable Performance Monitoring

```csharp
using SharpAngr.Performance;

var profiler = new PerformanceProfiler();

// Profile your analysis
var result = await profiler.ProfileAsync("MyAnalysis", async () =>
{
    var cfg = project.Analyses.CFGFast();
    var varRecovery = project.Analyses.VariableRecovery();
    return varRecovery;
});

Console.WriteLine($"Analysis took {result.ElapsedMilliseconds}ms");
Console.WriteLine($"Memory used: {result.MemoryUsedBytes / 1024 / 1024}MB");
```

### 3. Optimize for Large Binaries

```csharp
// For large binaries, analyze functions selectively
var cfg = project.Analyses.CFGFast();

// Analyze only functions of interest
var importantFunctions = cfg.Functions.Values
    .Where(f => f.Name?.Contains("main") == true || 
                f.Name?.Contains("critical") == true);

foreach (var function in importantFunctions)
{
    var varRecovery = project.Analyses.VariableRecovery();
    // Analyze just this function
}
```

## Python angr Compatibility

If you're migrating from Python angr, use the compatibility layer:

### Python angr Code:
```python
import angr

# Python angr
project = angr.Project('binary.exe')
cfg = project.analyses.CFGFast()
print(f"Functions: {len(cfg.functions)}")
```

### SharpAngr Equivalent:
```csharp
using SharpAngr.Compatibility;

// SharpAngr with compatibility layer
using var project = AngrProject.Load("binary.exe");
var cfg = project.Analyses.CFGFast();
Console.WriteLine($"Functions: {cfg.Functions.Count}");
```

See our [Migration Guide](MigrationGuide.md) for more detailed comparisons.

## Troubleshooting

### Common Issues

**Issue**: "Binary format not supported"
```
Solution: Ensure you're using PE (Windows) or ELF (Linux) binaries.
Check: project.BinaryFormat to see what was detected.
```

**Issue**: "No functions detected"
```
Possible causes:
- Stripped binary with no symbols
- Packed/obfuscated binary
- Analysis started from wrong entry point

Try: Use CFGAccurate instead of CFGFast
Try: Manual function detection at known addresses
```

**Issue**: "OutOfMemoryException during analysis"
```
Solutions:
- Analyze functions selectively instead of entire binary
- Use Fast analyses instead of Accurate ones
- Increase available memory
- Process in smaller chunks
```

**Issue**: "Poor decompilation quality"
```
Improvements:
- Ensure variable recovery completed successfully
- Check if CFG is complete and accurate
- Verify architecture detection is correct
- Some binaries are inherently difficult to decompile
```

### Debug Mode

Enable detailed logging for troubleshooting:

```csharp
using Microsoft.Extensions.Logging;

var loggerFactory = LoggerFactory.Create(builder =>
{
    builder.AddConsole().SetMinimumLevel(LogLevel.Debug);
});

var logger = loggerFactory.CreateLogger<SharpAngr.Project>();

// Pass logger to analyses for detailed output
using var project = SharpAngr.Project.Load("binary.exe", logger);
```

### Performance Issues

If analysis is slow:

```csharp
using SharpAngr.Performance;

// Profile to identify bottlenecks
var profiler = new PerformanceProfiler();
var optimizer = new PerformanceOptimizer(profiler);

// Auto-tune performance
var tuningResult = await optimizer.AutoTunePerformanceAsync();
Console.WriteLine($"Performance improvements: {tuningResult.OverallImprovement:F2}%");
```

## Next Steps

Now that you understand the basics, explore these advanced topics:

### 📚 **Further Reading**
- [**API Reference**](ApiReference.md) - Complete API documentation
- [**Architecture Guide**](ArchitectureGuide.md) - Internal architecture details
- [**Performance Guide**](PerformanceGuide.md) - Advanced optimization techniques

### 🧪 **Example Projects**
- [**Basic Usage Examples**](../examples/BasicUsage/) - Simple analysis scripts
- [**Advanced Analysis Examples**](../examples/AdvancedAnalysis/) - Complex workflows
- [**Compatibility Examples**](../examples/Compatibility/) - Python angr migration

### 🔧 **Advanced Features**
- **Custom Analysis**: Extend SharpAngr with your own analysis types
- **Performance Optimization**: Fine-tune for your specific use cases
- **Integration**: Embed SharpAngr in larger applications

### 💬 **Community**
- **GitHub Discussions**: Ask questions and share experiences
- **Issues**: Report bugs and request features
- **Contributing**: Help improve SharpAngr

---

**Congratulations!** 🎉 You're now ready to perform binary analysis with SharpAngr. Start with simple binaries and gradually work your way up to more complex analysis scenarios.

**Happy analyzing!** 🔍✨