using SharpAngr;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.DataFlow;
using SharpAngr.Core.Analysis.Decompilation;
using System;
using System.Linq;

namespace SharpAngr.Examples.AdvancedAnalysis;

/// <summary>
/// Advanced binary analysis example demonstrating the complete SharpAngr analysis pipeline.
/// This example shows CFG generation, variable recovery, and decompilation working together.
/// </summary>
public class CompleteAnalysisPipeline
{
    public static async Task Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: CompleteAnalysisPipeline <binary_path> [function_address]");
            Console.WriteLine("Example: CompleteAnalysisPipeline sample.exe");
            Console.WriteLine("Example: CompleteAnalysisPipeline sample.exe 0x401000");
            return;
        }

        var binaryPath = args[0];
        ulong? targetAddress = null;

        if (args.Length > 1 && args[1].StartsWith("0x"))
        {
            if (ulong.TryParse(args[1].Substring(2), System.Globalization.NumberStyles.HexNumber, null, out var addr))
            {
                targetAddress = addr;
            }
        }

        try
        {
            await RunCompleteAnalysis(binaryPath, targetAddress);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Analysis failed: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
            }
        }
    }

    static async Task RunCompleteAnalysis(string binaryPath, ulong? targetAddress)
    {
        Console.WriteLine("=== SharpAngr Complete Analysis Pipeline ===");
        Console.WriteLine($"Target: {binaryPath}");
        if (targetAddress.HasValue)
        {
            Console.WriteLine($"Focus: Function at 0x{targetAddress.Value:X}");
        }
        Console.WriteLine();

        using var project = SharpAngr.Project.Load(binaryPath);

        // Phase 1: Control Flow Analysis
        Console.WriteLine("Phase 1: Control Flow Graph Generation");
        var cfg = await PerformCFGAnalysis(project);

        // Phase 2: Variable Recovery
        Console.WriteLine("\nPhase 2: Variable Recovery and Type Inference");
        var varRecovery = await PerformVariableRecovery(project, cfg);

        // Phase 3: Decompilation
        Console.WriteLine("\nPhase 3: Decompilation");
        await PerformDecompilation(project, cfg, varRecovery, targetAddress);

        // Phase 4: Security Analysis
        Console.WriteLine("\nPhase 4: Security Analysis");
        await PerformSecurityAnalysis(project, cfg);

        // Phase 5: Cross-Reference Analysis
        Console.WriteLine("\nPhase 5: Cross-Reference Analysis");
        await PerformCrossReferenceAnalysis(project, cfg);

        Console.WriteLine("\n=== Complete Analysis Finished ===");
    }

    static async Task<CFGFast> PerformCFGAnalysis(Project project)
    {
        var startTime = DateTime.Now;
        
        // Generate control flow graph
        var cfg = project.Analyses.CFGFast();
        
        var elapsed = DateTime.Now - startTime;
        Console.WriteLine($"CFG Generation completed in {elapsed.TotalMilliseconds:F1}ms");
        Console.WriteLine($"Functions discovered: {cfg.Functions.Count}");
        Console.WriteLine($"Basic blocks: {cfg.BasicBlocks.Count}");

        // Analyze function characteristics
        var functionSizes = cfg.Functions.Values.Select(f => f.Size).ToList();
        var avgSize = functionSizes.Any() ? functionSizes.Average() : 0;
        var maxSize = functionSizes.Any() ? functionSizes.Max() : 0;
        var minSize = functionSizes.Any() ? functionSizes.Min() : 0;

        Console.WriteLine($"Function size stats: avg={avgSize:F1}, min={minSize}, max={maxSize}");

        // Find interesting functions
        var largeFunctions = cfg.Functions.Values
            .Where(f => f.Size > avgSize * 2)
            .OrderByDescending(f => f.Size)
            .Take(5);

        Console.WriteLine("Large functions (potential main logic):");
        foreach (var func in largeFunctions)
        {
            var name = func.Name ?? $"sub_{func.Address:X}";
            Console.WriteLine($"  0x{func.Address:X}: {name} ({func.Size} bytes, {func.BasicBlocks.Count} blocks)");
        }

        // Analyze call graph depth
        var callDepths = CalculateCallGraphDepths(cfg);
        if (callDepths.Any())
        {
            var maxDepth = callDepths.Values.Max();
            var deepFunctions = callDepths.Where(kvp => kvp.Value > maxDepth - 2);
            
            Console.WriteLine($"Call graph max depth: {maxDepth}");
            Console.WriteLine("Deep call chain functions:");
            foreach (var (address, depth) in deepFunctions.Take(3))
            {
                var func = cfg.GetFunction(address);
                var name = func?.Name ?? $"sub_{address:X}";
                Console.WriteLine($"  0x{address:X}: {name} (depth {depth})");
            }
        }

        return cfg;
    }

    static async Task<VariableRecovery> PerformVariableRecovery(Project project, CFGFast cfg)
    {
        var startTime = DateTime.Now;
        
        var varRecovery = project.Analyses.VariableRecovery();
        
        var elapsed = DateTime.Now - startTime;
        Console.WriteLine($"Variable recovery completed in {elapsed.TotalMilliseconds:F1}ms");
        Console.WriteLine($"Variables recovered: {varRecovery.Variables.Count}");

        // Analyze variable distribution
        var stackVars = varRecovery.Variables.Count(v => v.Location == VariableLocation.Stack);
        var registerVars = varRecovery.Variables.Count(v => v.Location == VariableLocation.Register);
        var globalVars = varRecovery.Variables.Count(v => v.Location == VariableLocation.Global);
        var typedVars = varRecovery.Variables.Count(v => v.Type != null);

        Console.WriteLine($"Variable distribution:");
        Console.WriteLine($"  Stack variables: {stackVars}");
        Console.WriteLine($"  Register variables: {registerVars}");
        Console.WriteLine($"  Global variables: {globalVars}");
        Console.WriteLine($"  Typed variables: {typedVars} ({(double)typedVars / varRecovery.Variables.Count * 100:F1}%)");

        // Show type distribution
        var typeGroups = varRecovery.Variables
            .Where(v => v.Type != null)
            .GroupBy(v => v.Type!.Name)
            .OrderByDescending(g => g.Count())
            .Take(10);

        if (typeGroups.Any())
        {
            Console.WriteLine("Most common types:");
            foreach (var typeGroup in typeGroups)
            {
                Console.WriteLine($"  {typeGroup.Key}: {typeGroup.Count()} variables");
            }
        }

        // Analyze function with most variables
        var functionVariableCounts = varRecovery.VariablesByFunction
            .ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Count);

        if (functionVariableCounts.Any())
        {
            var topVarFunction = functionVariableCounts.OrderByDescending(kvp => kvp.Value).First();
            var func = topVarFunction.Key;
            var count = topVarFunction.Value;
            
            Console.WriteLine($"Function with most variables:");
            Console.WriteLine($"  0x{func.Address:X}: {func.Name ?? "unnamed"} ({count} variables)");
            
            // Show variables in this function
            var funcVars = varRecovery.GetVariables(func).Take(5);
            foreach (var variable in funcVars)
            {
                var typeStr = variable.Type?.Name ?? "unknown";
                Console.WriteLine($"    {variable.Name}: {typeStr} at {variable.Location}");
            }
        }

        return varRecovery;
    }

    static async Task PerformDecompilation(Project project, CFGFast cfg, VariableRecovery varRecovery, ulong? targetAddress)
    {
        var decompiler = project.Analyses.Decompiler();
        
        // Select functions to decompile
        var functionsToDecompile = new List<Function>();
        
        if (targetAddress.HasValue)
        {
            var targetFunc = cfg.GetFunction(targetAddress.Value);
            if (targetFunc != null)
            {
                functionsToDecompile.Add(targetFunc);
                Console.WriteLine($"Decompiling target function at 0x{targetAddress.Value:X}");
            }
            else
            {
                Console.WriteLine($"Warning: No function found at 0x{targetAddress.Value:X}");
            }
        }
        
        // Always include entry function and a few interesting ones
        var entryFunc = cfg.GetFunction(project.EntryPoint);
        if (entryFunc != null)
        {
            functionsToDecompile.Add(entryFunc);
        }

        // Add some of the largest functions
        var largeFunctions = cfg.Functions.Values
            .Where(f => f.Size > 50 && f.BasicBlocks.Count > 2)
            .OrderByDescending(f => f.Size)
            .Take(3);
        
        functionsToDecompile.AddRange(largeFunctions);
        functionsToDecompile = functionsToDecompile.Distinct().ToList();

        Console.WriteLine($"Decompiling {functionsToDecompile.Count} functions...");

        var totalQuality = 0.0;
        var decompiledCount = 0;

        foreach (var function in functionsToDecompile)
        {
            try
            {
                var startTime = DateTime.Now;
                var result = decompiler.DecompileFunction(function);
                var elapsed = DateTime.Now - startTime;

                Console.WriteLine($"\nFunction 0x{function.Address:X} ({function.Name ?? "unnamed"}):");
                Console.WriteLine($"  Decompilation time: {elapsed.TotalMilliseconds:F1}ms");
                Console.WriteLine($"  Quality score: {result.QualityScore:F1}%");
                Console.WriteLine($"  Variables: {result.VariableCount}");
                Console.WriteLine($"  Statements: {result.StatementCount}");

                // Show the decompiled code
                Console.WriteLine("  Decompiled code:");
                var lines = result.SourceCode.Split('\n');
                foreach (var line in lines.Take(20)) // Show first 20 lines
                {
                    Console.WriteLine($"    {line}");
                }
                
                if (lines.Length > 20)
                {
                    Console.WriteLine($"    ... ({lines.Length - 20} more lines)");
                }

                totalQuality += result.QualityScore;
                decompiledCount++;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  Failed to decompile function 0x{function.Address:X}: {ex.Message}");
            }
        }

        if (decompiledCount > 0)
        {
            var avgQuality = totalQuality / decompiledCount;
            Console.WriteLine($"\nDecompilation summary:");
            Console.WriteLine($"  Successfully decompiled: {decompiledCount}/{functionsToDecompile.Count} functions");
            Console.WriteLine($"  Average quality score: {avgQuality:F1}%");
        }
    }

    static async Task PerformSecurityAnalysis(Project project, CFGFast cfg)
    {
        Console.WriteLine("Looking for potential security issues...");

        var issues = new List<string>();

        // Check for dangerous function calls
        var dangerousFunctions = new[]
        {
            "strcpy", "strcat", "sprintf", "vsprintf", "gets", "scanf",
            "strncpy", "strncat", "snprintf", "vsnprintf"
        };

        var dangerousCalls = new Dictionary<string, List<ulong>>();

        foreach (var function in cfg.Functions.Values)
        {
            foreach (var block in function.BasicBlocks)
            {
                foreach (var instruction in block.Instructions)
                {
                    if (instruction.IsCall)
                    {
                        var target = instruction.GetCallTarget();
                        if (target.HasValue)
                        {
                            var symbol = project.GetSymbolAt(target.Value);
                            if (symbol != null && dangerousFunctions.Contains(symbol.Name))
                            {
                                if (!dangerousCalls.ContainsKey(symbol.Name))
                                    dangerousCalls[symbol.Name] = new List<ulong>();
                                dangerousCalls[symbol.Name].Add(instruction.Address);
                            }
                        }
                    }
                }
            }
        }

        if (dangerousCalls.Any())
        {
            Console.WriteLine("Potentially dangerous function calls found:");
            foreach (var (funcName, addresses) in dangerousCalls)
            {
                Console.WriteLine($"  {funcName}: {addresses.Count} call(s)");
                foreach (var addr in addresses.Take(3))
                {
                    Console.WriteLine($"    at 0x{addr:X}");
                }
                if (addresses.Count > 3)
                {
                    Console.WriteLine($"    ... and {addresses.Count - 3} more");
                }
            }
        }

        // Check for stack string operations
        var stackStringOps = 0;
        foreach (var function in cfg.Functions.Values)
        {
            var hasStackAlloc = function.BasicBlocks
                .SelectMany(bb => bb.Instructions)
                .Any(instr => instr.Mnemonic.Contains("sub") && 
                             instr.Operands.Contains("rsp")); // Stack allocation

            var hasStringOp = function.BasicBlocks
                .SelectMany(bb => bb.Instructions)
                .Any(instr => instr.IsCall && 
                             instr.GetCallTarget().HasValue &&
                             project.GetSymbolAt(instr.GetCallTarget()!.Value)?.Name?.Contains("str") == true);

            if (hasStackAlloc && hasStringOp)
            {
                stackStringOps++;
            }
        }

        if (stackStringOps > 0)
        {
            Console.WriteLine($"Functions with stack allocation + string operations: {stackStringOps}");
            Console.WriteLine("  (Potential buffer overflow candidates)");
        }

        // Check for code complexity
        var complexFunctions = cfg.Functions.Values
            .Where(f => f.BasicBlocks.Count > 20)
            .OrderByDescending(f => f.BasicBlocks.Count)
            .Take(3);

        if (complexFunctions.Any())
        {
            Console.WriteLine("Highly complex functions (potential attack targets):");
            foreach (var func in complexFunctions)
            {
                Console.WriteLine($"  0x{func.Address:X}: {func.Name ?? "unnamed"} ({func.BasicBlocks.Count} blocks)");
            }
        }

        if (!dangerousCalls.Any() && stackStringOps == 0 && !complexFunctions.Any())
        {
            Console.WriteLine("No obvious security issues detected");
        }
    }

    static async Task PerformCrossReferenceAnalysis(Project project, CFGFast cfg)
    {
        Console.WriteLine("Analyzing cross-references and call patterns...");

        // Find most called functions
        var callCounts = new Dictionary<ulong, int>();
        
        foreach (var function in cfg.Functions.Values)
        {
            foreach (var calledAddr in function.CalledFunctions)
            {
                callCounts[calledAddr] = callCounts.GetValueOrDefault(calledAddr, 0) + 1;
            }
        }

        var mostCalled = callCounts
            .OrderByDescending(kvp => kvp.Value)
            .Take(10);

        Console.WriteLine("Most frequently called functions:");
        foreach (var (address, count) in mostCalled)
        {
            var func = cfg.GetFunction(address);
            var symbol = project.GetSymbolAt(address);
            var name = func?.Name ?? symbol?.Name ?? $"sub_{address:X}";
            Console.WriteLine($"  0x{address:X}: {name} ({count} calls)");
        }

        // Find functions that don't call anything (leaf functions)
        var leafFunctions = cfg.Functions.Values
            .Where(f => !f.CalledFunctions.Any())
            .Where(f => f.Size > 10) // Filter out tiny functions
            .OrderByDescending(f => f.Size)
            .Take(5);

        Console.WriteLine("\nLarge leaf functions (potential utility functions):");
        foreach (var func in leafFunctions)
        {
            Console.WriteLine($"  0x{func.Address:X}: {func.Name ?? "unnamed"} ({func.Size} bytes)");
        }

        // Find functions with many outgoing calls (high fan-out)
        var highFanOut = cfg.Functions.Values
            .Where(f => f.CalledFunctions.Count > 5)
            .OrderByDescending(f => f.CalledFunctions.Count)
            .Take(5);

        Console.WriteLine("\nFunctions with many outgoing calls (orchestrator functions):");
        foreach (var func in highFanOut)
        {
            Console.WriteLine($"  0x{func.Address:X}: {func.Name ?? "unnamed"} (calls {func.CalledFunctions.Count} functions)");
        }

        // Analyze calling patterns for imported functions
        var importUsage = new Dictionary<string, List<ulong>>();
        
        foreach (var function in cfg.Functions.Values)
        {
            foreach (var block in function.BasicBlocks)
            {
                foreach (var instruction in block.Instructions)
                {
                    if (instruction.IsCall)
                    {
                        var target = instruction.GetCallTarget();
                        if (target.HasValue)
                        {
                            var import = project.Imports.FirstOrDefault(kvp => kvp.Value == target.Value);
                            if (!string.IsNullOrEmpty(import.Key))
                            {
                                if (!importUsage.ContainsKey(import.Key))
                                    importUsage[import.Key] = new List<ulong>();
                                importUsage[import.Key].Add(function.Address);
                            }
                        }
                    }
                }
            }
        }

        var topImports = importUsage
            .OrderByDescending(kvp => kvp.Value.Count)
            .Take(8);

        if (topImports.Any())
        {
            Console.WriteLine("\nMost used imported functions:");
            foreach (var (importName, callers) in topImports)
            {
                Console.WriteLine($"  {importName}: used by {callers.Distinct().Count()} functions");
            }
        }
    }

    static Dictionary<ulong, int> CalculateCallGraphDepths(CFGFast cfg)
    {
        var depths = new Dictionary<ulong, int>();
        var visited = new HashSet<ulong>();

        int CalculateDepth(ulong funcAddr, HashSet<ulong> currentPath)
        {
            if (currentPath.Contains(funcAddr)) return 0; // Cycle detected
            if (depths.ContainsKey(funcAddr)) return depths[funcAddr];

            currentPath.Add(funcAddr);
            var func = cfg.GetFunction(funcAddr);
            
            if (func == null || !func.CalledFunctions.Any())
            {
                depths[funcAddr] = 0;
            }
            else
            {
                var maxChildDepth = func.CalledFunctions
                    .Select(childAddr => CalculateDepth(childAddr, currentPath))
                    .DefaultIfEmpty(0)
                    .Max();
                depths[funcAddr] = maxChildDepth + 1;
            }
            
            currentPath.Remove(funcAddr);
            return depths[funcAddr];
        }

        foreach (var function in cfg.Functions.Values)
        {
            if (!visited.Contains(function.Address))
            {
                CalculateDepth(function.Address, new HashSet<ulong>());
                visited.Add(function.Address);
            }
        }

        return depths;
    }
}