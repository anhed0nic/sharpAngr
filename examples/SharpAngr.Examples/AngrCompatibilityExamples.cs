using System.Numerics;
using SharpAngr.Core.API;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Common;

namespace SharpAngr.Examples;

/// <summary>
/// Comprehensive examples demonstrating SharpAngr's Python angr-like API usage patterns.
/// These examples show how to use SharpAngr with familiar angr syntax and workflows.
/// </summary>
public static class AngrCompatibilityExamples
{
    /// <summary>
    /// Basic binary loading and CFG construction (angr-style)
    /// </summary>
    public static void BasicBinaryAnalysis()
    {
        Console.WriteLine("=== Basic Binary Analysis (angr-style) ===");
        
        // Create project (just like angr.Project)
        var proj = SharpAngrFactory.Project("example.exe");
        
        // Get binary information
        Console.WriteLine($"Binary: {proj.Filename}");
        Console.WriteLine($"Architecture: {proj.Arch.Name}");
        Console.WriteLine($"Entry point: 0x{proj.Entry:X}");
        Console.WriteLine($"Base address: 0x{proj.BaseAddress:X}");
        
        // Create CFG (just like project.analyses.CFGFast())
        var cfg = proj.CFG(normalize: true, resolve_indirect_jumps: true);
        
        Console.WriteLine($"Functions found: {cfg.Functions.Count}");
        Console.WriteLine($"Basic blocks: {cfg.BasicBlocks.Count}");
        
        // Iterate through functions (just like project.kb.functions)
        foreach (var (addr, function) in proj.KB_Functions)
        {
            Console.WriteLine($"Function at 0x{addr:X}: {function.Name ?? "unnamed"}");
            Console.WriteLine($"  Basic blocks: {function.BasicBlocks.Count}");
            Console.WriteLine($"  Size: {function.Size} bytes");
            
            if (function.BasicBlocks.Count > 10)
            {
                Console.WriteLine("  [Large function - potentially interesting]");
            }
        }
    }
    
    /// <summary>
    /// Function analysis and decompilation (angr-style)
    /// </summary>
    public static void FunctionAnalysis()
    {
        Console.WriteLine("\n=== Function Analysis and Decompilation ===");
        
        var proj = SharpAngrFactory.Project("example.exe");
        
        // Get main function (common pattern)
        var main_func = proj.GetMainFunction();
        if (main_func == null)
        {
            Console.WriteLine("Could not find main function");
            return;
        }
        
        Console.WriteLine($"Analyzing main function at 0x{main_func.Address:X}");
        
        // Variable recovery (like project.analyses.VariableRecovery)
        var var_recovery = proj.VariableRecovery(main_func);
        Console.WriteLine($"Variables recovered: {var_recovery.VariableManager.Variables.Count}");
        
        // Print recovered variables
        foreach (var variable in var_recovery.VariableManager.Variables)
        {
            Console.WriteLine($"  Variable: {variable.Name} ({variable.Type}) at offset {variable.Offset}");
        }
        
        // Decompile function (like project.analyses.Decompiler)
        var decompiler = proj.Decompiler(main_func);
        var decomp_result = decompiler.Decompile();
        
        Console.WriteLine("\nDecompiled code:");
        Console.WriteLine(decomp_result.Code);
        
        // Print decompilation statistics
        Console.WriteLine($"\nDecompilation statistics:");
        Console.WriteLine($"  Expressions: {decomp_result.Expressions.Count}");
        Console.WriteLine($"  Statements: {decomp_result.Statements.Count}");
        Console.WriteLine($"  Analysis time: {decomp_result.AnalysisTime.TotalMilliseconds:F2}ms");
    }
    
    /// <summary>
    /// Security analysis (angr-style)
    /// </summary>
    public static void SecurityAnalysis()
    {
        Console.WriteLine("\n=== Security Analysis ===");
        
        var proj = SharpAngrFactory.Project("example.exe");
        
        // Security analysis (buffer overflow detection)
        var security = proj.SecurityAnalysis();
        var vuln_result = security.AnalyzeVulnerabilities();
        
        Console.WriteLine($"Vulnerabilities found: {vuln_result.Vulnerabilities.Count}");
        
        foreach (var vuln in vuln_result.Vulnerabilities)
        {
            Console.WriteLine($"\nVulnerability: {vuln.Type}");
            Console.WriteLine($"  Location: 0x{vuln.Address:X}");
            Console.WriteLine($"  Severity: {vuln.Severity}");
            Console.WriteLine($"  Description: {vuln.Description}");
            
            if (vuln.Type == VulnerabilityType.BufferOverflow)
            {
                Console.WriteLine($"  Buffer size: {vuln.Details["buffer_size"]}");
                Console.WriteLine($"  Overflow size: {vuln.Details["overflow_size"]}");
            }
        }
        
        // Stack analysis
        Console.WriteLine($"\nStack analysis:");
        Console.WriteLine($"  Stack frames analyzed: {vuln_result.StackFramesAnalyzed}");
        Console.WriteLine($"  Stack violations: {vuln_result.StackViolations}");
    }
    
    /// <summary>
    /// Binary comparison (angr-style)
    /// </summary>
    public static void BinaryComparison()
    {
        Console.WriteLine("\n=== Binary Comparison ===");
        
        var proj1 = SharpAngrFactory.Project("version1.exe");
        var proj2 = SharpAngrFactory.Project("version2.exe");
        
        // Binary diff (like BinDiff analysis)
        var bindiff = proj1.BinDiff(proj2.Binary);
        var diff_result = bindiff.Compare();
        
        Console.WriteLine($"Binary comparison results:");
        Console.WriteLine($"  Functions in binary 1: {diff_result.Functions1Count}");
        Console.WriteLine($"  Functions in binary 2: {diff_result.Functions2Count}");
        Console.WriteLine($"  Matched functions: {diff_result.MatchedFunctions.Count}");
        Console.WriteLine($"  New functions: {diff_result.NewFunctions.Count}");
        Console.WriteLine($"  Removed functions: {diff_result.RemovedFunctions.Count}");
        Console.WriteLine($"  Modified functions: {diff_result.ModifiedFunctions.Count}");
        Console.WriteLine($"  Overall similarity: {diff_result.Similarity:P2}");
        
        // Print function matches
        Console.WriteLine("\nFunction matches:");
        foreach (var match in diff_result.MatchedFunctions.Take(5))
        {
            Console.WriteLine($"  0x{match.Function1.Address:X} <-> 0x{match.Function2.Address:X} " +
                            $"(similarity: {match.Similarity:P2})");
        }
    }
    
    /// <summary>
    /// Library function identification (angr-style)
    /// </summary>
    public static void LibraryIdentification()
    {
        Console.WriteLine("\n=== Library Function Identification ===");
        
        var proj = SharpAngrFactory.Project("example.exe");
        
        // Library identification
        var identifier = proj.Identifier();
        var id_result = identifier.IdentifyLibraryFunctions();
        
        Console.WriteLine($"Library functions identified: {id_result.IdentifiedFunctions.Count}");
        
        // Group by library
        var byLibrary = id_result.IdentifiedFunctions.GroupBy(f => f.Library);
        
        foreach (var library in byLibrary)
        {
            Console.WriteLine($"\n{library.Key} functions:");
            foreach (var func in library.Take(10))
            {
                Console.WriteLine($"  0x{func.Address:X}: {func.Name}");
                if (func.Signature != null)
                {
                    Console.WriteLine($"    Signature: {func.Signature.ReturnType} " +
                                    $"{func.Name}({string.Join(", ", func.Signature.ParameterTypes)})");
                }
            }
            
            if (library.Count() > 10)
            {
                Console.WriteLine($"  ... and {library.Count() - 10} more");
            }
        }
    }
    
    /// <summary>
    /// C++ analysis with vtables (angr-style)
    /// </summary>
    public static void CppAnalysis()
    {
        Console.WriteLine("\n=== C++ Analysis (Vtables) ===");
        
        var proj = SharpAngrFactory.Project("cpp_example.exe");
        
        // Find vtables and C++ structures
        var vtable_finder = proj.VtableFinder();
        var vtable_result = vtable_finder.Analyze();
        
        Console.WriteLine($"Virtual tables found: {vtable_result.VtablesFound}");
        Console.WriteLine($"Classes identified: {vtable_result.ClassesIdentified}");
        Console.WriteLine($"Virtual calls found: {vtable_result.VirtualCallsFound}");
        
        // Print class information
        foreach (var (className, classDefinition) in vtable_result.Classes.Take(5))
        {
            Console.WriteLine($"\nClass: {className}");
            Console.WriteLine($"  Vtable at: 0x{classDefinition.PrimaryVtableAddress:X}");
            Console.WriteLine($"  Virtual methods: {classDefinition.VirtualMethods.Count}");
            Console.WriteLine($"  Base classes: {string.Join(", ", classDefinition.BaseClasses)}");
            Console.WriteLine($"  Type: {classDefinition.Type}");
            
            // Print virtual methods
            foreach (var method in classDefinition.VirtualMethods.Take(3))
            {
                Console.WriteLine($"    {method.Name} at 0x{method.Address:X} (index {method.VtableIndex})");
            }
        }
    }
    
    /// <summary>
    /// Hook generation for dynamic analysis (angr-style)
    /// </summary>
    public static void HookGeneration()
    {
        Console.WriteLine("\n=== Hook Generation ===");
        
        var proj = SharpAngrFactory.Project("example.exe");
        
        // Generate hooks automatically
        var hooker = proj.StaticHooker();
        var hook_result = hooker.GenerateHooks();
        
        Console.WriteLine($"Hook generation results:");
        Console.WriteLine($"  Functions analyzed: {hook_result.FunctionsAnalyzed}");
        Console.WriteLine($"  Hook points found: {hook_result.HookPointsFound}");
        Console.WriteLine($"  Hooks generated: {hook_result.HooksGenerated}");
        Console.WriteLine($"  Analysis time: {hook_result.AnalysisTime.TotalMilliseconds:F2}ms");
        
        // Print some hook information
        Console.WriteLine("\nGenerated hooks:");
        foreach (var (addr, hook) in hook_result.Hooks.Take(5))
        {
            Console.WriteLine($"  Hook at 0x{addr:X}: {hook.Name} ({hook.Type})");
        }
        
        // Print orchestration code (first 500 chars)
        Console.WriteLine("\nOrchestration code preview:");
        var code = hook_result.OrchestrationCode;
        if (code.Length > 500)
        {
            code = code.Substring(0, 500) + "...";
        }
        Console.WriteLine(code);
    }
    
    /// <summary>
    /// Simulation and symbolic execution (angr-style)
    /// </summary>
    public static void SymbolicExecution()
    {
        Console.WriteLine("\n=== Symbolic Execution ===");
        
        var proj = SharpAngrFactory.Project("example.exe");
        
        // Create initial state (like project.factory.entry_state())
        var initial_state = proj.Factory_Entry_State();
        
        // Create simulation manager (like project.factory.simgr())
        var simgr = proj.Simgr(initial_state);
        
        Console.WriteLine($"Initial state at: 0x{initial_state.Address:X}");
        Console.WriteLine($"Active states: {simgr.Active.Count}");
        
        // Explore for a few steps (like simgr.step())
        simgr.Step(count: 10);
        
        Console.WriteLine($"After 10 steps:");
        Console.WriteLine($"  Active states: {simgr.Active.Count}");
        Console.WriteLine($"  Dead-ended states: {simgr.Deadended.Count}");
        Console.WriteLine($"  Errored states: {simgr.Errored.Count}");
        
        // Explore until specific condition
        var target_addr = proj.GetMainFunction()?.Address;
        if (target_addr.HasValue)
        {
            simgr.Explore(find: state => state.Address == target_addr);
            
            Console.WriteLine($"Exploration to main function:");
            Console.WriteLine($"  Found states: {simgr.Found.Count}");
            
            if (simgr.Found.Count > 0)
            {
                var found_state = simgr.Found.First();
                Console.WriteLine($"  Reached target at: 0x{found_state.Address:X}");
            }
        }
    }
    
    /// <summary>
    /// Configuration examples (fluent API)
    /// </summary>
    public static void ConfigurationExample()
    {
        Console.WriteLine("\n=== Configuration Example ===");
        
        // Configure SharpAngr with fluent API
        new SharpAngrConfigBuilder()
            .WithCFG(cfg => cfg
                .Normalize(true)
                .ResolveIndirectJumps(true)
                .MaxFunctionSize(0x20000))
            .WithVariableRecovery(vr => vr
                .UseTypeInference(true)
                .RecoverStackVariables(true)
                .MaxVariableSize(2048))
            .WithDecompiler(dec => dec
                .OptimizeExpressions(true)
                .RecoverStructures(true)
                .OutputLanguage("C"))
            .WithSecurity(sec => sec
                .DetectBufferOverflows(true)
                .CheckStackIntegrity(true))
            .WithPerformance(perf => perf
                .EnableParallelAnalysis(true)
                .MaxThreads(8)
                .AnalysisTimeout(TimeSpan.FromMinutes(15)))
            .Apply();
        
        Console.WriteLine("Configuration applied:");
        Console.WriteLine($"  CFG normalization: {SharpAngrConfig.Analysis.CFG.DefaultNormalize}");
        Console.WriteLine($"  Type inference: {SharpAngrConfig.Analysis.VariableRecovery.UseTypeInference}");
        Console.WriteLine($"  Expression optimization: {SharpAngrConfig.Analysis.Decompiler.OptimizeExpressions}");
        Console.WriteLine($"  Buffer overflow detection: {SharpAngrConfig.Analysis.Security.DetectBufferOverflows}");
        Console.WriteLine($"  Parallel analysis: {SharpAngrConfig.Performance.EnableParallelAnalysis}");
        Console.WriteLine($"  Max threads: {SharpAngrConfig.Performance.MaxThreads}");
        
        // Now create project with configured settings
        var proj = SharpAngrFactory.Project("example.exe");
        var cfg = proj.CFG(); // Will use configured settings
        
        Console.WriteLine($"CFG created with configured settings");
    }
    
    /// <summary>
    /// Complete workflow example combining multiple analyses
    /// </summary>
    public static void CompleteWorkflowExample()
    {
        Console.WriteLine("\n=== Complete Workflow Example ===");
        
        var proj = SharpAngrFactory.Project("malware_sample.exe");
        
        Console.WriteLine("Step 1: Basic analysis");
        var cfg = proj.CFG(normalize: true, resolve_indirect_jumps: true);
        Console.WriteLine($"  Found {cfg.Functions.Count} functions");
        
        Console.WriteLine("\nStep 2: Library identification");
        var identifier = proj.Identifier();
        var lib_result = identifier.IdentifyLibraryFunctions();
        Console.WriteLine($"  Identified {lib_result.IdentifiedFunctions.Count} library functions");
        
        Console.WriteLine("\nStep 3: Security analysis");
        var security = proj.SecurityAnalysis();
        var vuln_result = security.AnalyzeVulnerabilities();
        Console.WriteLine($"  Found {vuln_result.Vulnerabilities.Count} vulnerabilities");
        
        Console.WriteLine("\nStep 4: Decompilation of main function");
        var main_func = proj.GetMainFunction();
        if (main_func != null)
        {
            var decompiler = proj.Decompiler(main_func);
            var decomp_result = decompiler.Decompile();
            Console.WriteLine($"  Decompiled main function ({decomp_result.Statements.Count} statements)");
        }
        
        Console.WriteLine("\nStep 5: Hook generation");
        var hooker = proj.StaticHooker();
        var hook_result = hooker.GenerateHooks();
        Console.WriteLine($"  Generated {hook_result.HooksGenerated} hooks");
        
        Console.WriteLine("\nStep 6: C++ analysis (if applicable)");
        var vtable_finder = proj.VtableFinder();
        var vtable_result = vtable_finder.Analyze();
        if (vtable_result.VtablesFound > 0)
        {
            Console.WriteLine($"  Found {vtable_result.VtablesFound} vtables, {vtable_result.ClassesIdentified} classes");
        }
        else
        {
            Console.WriteLine($"  No C++ structures detected");
        }
        
        Console.WriteLine("\nAnalysis complete!");
        Console.WriteLine($"Total analysis shows this appears to be a " +
                         $"{(vuln_result.Vulnerabilities.Count > 5 ? "potentially malicious" : "benign")} binary");
    }
    
    /// <summary>
    /// Run all examples
    /// </summary>
    public static void RunAllExamples()
    {
        try
        {
            BasicBinaryAnalysis();
            FunctionAnalysis();
            SecurityAnalysis();
            BinaryComparison();
            LibraryIdentification();
            CppAnalysis();
            HookGeneration();
            SymbolicExecution();
            ConfigurationExample();
            CompleteWorkflowExample();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\nExample execution error: {ex.Message}");
            Console.WriteLine("Note: These examples require actual binary files to work properly.");
            Console.WriteLine("They demonstrate the API usage patterns that will work with real binaries.");
        }
    }
}