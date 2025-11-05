using SharpAngr.Compatibility;
using System;
using System.Linq;

namespace SharpAngr.Examples.Compatibility;

/// <summary>
/// Python angr compatibility example showing side-by-side comparison
/// between Python angr code and equivalent SharpAngr code using the compatibility layer.
/// 
/// This example demonstrates how Python angr users can migrate to SharpAngr
/// with minimal code changes by using the compatibility namespace.
/// </summary>
public class PythonAngrCompatibilityDemo
{
    public static async Task Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: PythonAngrCompatibilityDemo <binary_path>");
            Console.WriteLine();
            Console.WriteLine("This example demonstrates Python angr compatibility in SharpAngr.");
            Console.WriteLine("It shows equivalent operations using both native SharpAngr API");
            Console.WriteLine("and the Python angr compatibility layer.");
            return;
        }

        var binaryPath = args[0];

        if (!File.Exists(binaryPath))
        {
            Console.WriteLine($"Error: File '{binaryPath}' not found.");
            return;
        }

        Console.WriteLine("=== Python angr Compatibility Demo ===");
        Console.WriteLine($"Analyzing: {binaryPath}");
        Console.WriteLine();

        // Demonstrate both APIs side by side
        await DemonstrateBasicUsage(binaryPath);
        await DemonstrateCFGAnalysis(binaryPath);
        await DemonstrateVariableRecovery(binaryPath);
        await DemonstrateDecompilation(binaryPath);

        Console.WriteLine("=== Compatibility Demo Complete ===");
    }

    static async Task DemonstrateBasicUsage(string binaryPath)
    {
        Console.WriteLine("1. Basic Project Loading");
        Console.WriteLine("========================");
        
        Console.WriteLine("Python angr equivalent:");
        Console.WriteLine("```python");
        Console.WriteLine("import angr");
        Console.WriteLine("project = angr.Project('binary.exe')");
        Console.WriteLine("print(f'Architecture: {project.arch.name}')");
        Console.WriteLine("print(f'Entry point: {hex(project.entry)}')");
        Console.WriteLine("```");
        Console.WriteLine();

        Console.WriteLine("SharpAngr native API:");
        Console.WriteLine("```csharp");
        Console.WriteLine("using var project = SharpAngr.Project.Load(\"binary.exe\");");
        Console.WriteLine("Console.WriteLine($\"Architecture: {project.Architecture.Name}\");");
        Console.WriteLine("Console.WriteLine($\"Entry point: 0x{project.EntryPoint:X}\");");
        Console.WriteLine("```");
        Console.WriteLine();

        Console.WriteLine("SharpAngr compatibility API:");
        Console.WriteLine("```csharp");
        Console.WriteLine("using var project = AngrProject.Load(\"binary.exe\");");
        Console.WriteLine("Console.WriteLine($\"Architecture: {project.Arch.Name}\");");
        Console.WriteLine("Console.WriteLine($\"Entry point: 0x{project.Entry:X}\");");
        Console.WriteLine("```");
        Console.WriteLine();

        // Demonstrate the actual compatibility API
        Console.WriteLine("Running compatibility API:");
        using var project = AngrProject.Load(binaryPath);
        Console.WriteLine($"Architecture: {project.Arch.Name}");
        Console.WriteLine($"Entry point: 0x{project.Entry:X}");
        Console.WriteLine($"Filename: {project.Filename}");
        Console.WriteLine();
    }

    static async Task DemonstrateCFGAnalysis(string binaryPath)
    {
        Console.WriteLine("2. Control Flow Graph Analysis");
        Console.WriteLine("==============================");

        Console.WriteLine("Python angr equivalent:");
        Console.WriteLine("```python");
        Console.WriteLine("cfg = project.analyses.CFGFast()");
        Console.WriteLine("print(f'Functions: {len(cfg.functions)}')");
        Console.WriteLine("for addr, func in cfg.functions.items():");
        Console.WriteLine("    print(f'Function at {hex(addr)}: {func.name}')");
        Console.WriteLine("```");
        Console.WriteLine();

        Console.WriteLine("SharpAngr native API:");
        Console.WriteLine("```csharp");
        Console.WriteLine("var cfg = project.Analyses.CFGFast();");
        Console.WriteLine("Console.WriteLine($\"Functions: {cfg.Functions.Count}\");");
        Console.WriteLine("foreach (var (addr, func) in cfg.Functions)");
        Console.WriteLine("    Console.WriteLine($\"Function at 0x{addr:X}: {func.Name}\");");
        Console.WriteLine("```");
        Console.WriteLine();

        Console.WriteLine("SharpAngr compatibility API:");
        Console.WriteLine("```csharp");
        Console.WriteLine("var cfg = project.Analyses.CFGFast();");
        Console.WriteLine("Console.WriteLine($\"Functions: {cfg.Functions.Count}\");");
        Console.WriteLine("// Access through Python-like properties");
        Console.WriteLine("var functions = cfg.Functions; // Dictionary-like access");
        Console.WriteLine("```");
        Console.WriteLine();

        // Demonstrate the actual compatibility API
        Console.WriteLine("Running compatibility API:");
        using var project = AngrProject.Load(binaryPath);
        var cfg = project.Analyses.CFGFast();
        
        Console.WriteLine($"Functions discovered: {cfg.Functions.Count}");
        
        // Show first few functions
        var functions = cfg.Functions.Take(5);
        foreach (var (address, function) in functions)
        {
            var name = function.Name ?? $"sub_{address:X}";
            Console.WriteLine($"  Function at 0x{address:X}: {name}");
            Console.WriteLine($"    Basic blocks: {function.BasicBlocks.Count}");
            Console.WriteLine($"    Size: {function.Size} bytes");
        }
        Console.WriteLine();
    }

    static async Task DemonstrateVariableRecovery(string binaryPath)
    {
        Console.WriteLine("3. Variable Recovery");
        Console.WriteLine("====================");

        Console.WriteLine("Python angr equivalent:");
        Console.WriteLine("```python");
        Console.WriteLine("var_recovery = project.analyses.VariableRecovery()");
        Console.WriteLine("print(f'Variables: {len(var_recovery.variables)}')");
        Console.WriteLine("for var in var_recovery.variables:");
        Console.WriteLine("    print(f'{var.name}: {var.type} at {var.location}')");
        Console.WriteLine("```");
        Console.WriteLine();

        Console.WriteLine("SharpAngr native API:");
        Console.WriteLine("```csharp");
        Console.WriteLine("var varRecovery = project.Analyses.VariableRecovery();");
        Console.WriteLine("Console.WriteLine($\"Variables: {varRecovery.Variables.Count}\");");
        Console.WriteLine("foreach (var variable in varRecovery.Variables)");
        Console.WriteLine("    Console.WriteLine($\"{variable.Name}: {variable.Type} at {variable.Location}\");");
        Console.WriteLine("```");
        Console.WriteLine();

        Console.WriteLine("SharpAngr compatibility API:");
        Console.WriteLine("```csharp");
        Console.WriteLine("var var_recovery = project.Analyses.VariableRecovery();");
        Console.WriteLine("// Python-style property names");
        Console.WriteLine("var variables = var_recovery.Variables;");
        Console.WriteLine("```");
        Console.WriteLine();

        // Demonstrate the actual compatibility API
        Console.WriteLine("Running compatibility API:");
        using var project = AngrProject.Load(binaryPath);
        
        // First generate CFG (required for variable recovery)
        var cfg = project.Analyses.CFGFast();
        var varRecovery = project.Analyses.VariableRecovery();
        
        Console.WriteLine($"Variables recovered: {varRecovery.Variables.Count}");
        
        // Show variable distribution
        var stackVars = varRecovery.Variables.Count(v => v.Location == VariableLocation.Stack);
        var registerVars = varRecovery.Variables.Count(v => v.Location == VariableLocation.Register);
        var globalVars = varRecovery.Variables.Count(v => v.Location == VariableLocation.Global);
        
        Console.WriteLine($"  Stack variables: {stackVars}");
        Console.WriteLine($"  Register variables: {registerVars}");
        Console.WriteLine($"  Global variables: {globalVars}");
        
        // Show some typed variables
        var typedVars = varRecovery.Variables.Where(v => v.Type != null).Take(5);
        if (typedVars.Any())
        {
            Console.WriteLine("Sample typed variables:");
            foreach (var variable in typedVars)
            {
                Console.WriteLine($"  {variable.Name}: {variable.Type} at {variable.Location}");
            }
        }
        Console.WriteLine();
    }

    static async Task DemonstrateDecompilation(string binaryPath)
    {
        Console.WriteLine("4. Decompilation");
        Console.WriteLine("================");

        Console.WriteLine("Python angr equivalent:");
        Console.WriteLine("```python");
        Console.WriteLine("decompiler = project.analyses.Decompiler()");
        Console.WriteLine("main_func = cfg.functions[project.entry]");
        Console.WriteLine("decomp_result = decompiler.decompile_function(main_func)");
        Console.WriteLine("print(decomp_result.codegen.text)");
        Console.WriteLine("```");
        Console.WriteLine();

        Console.WriteLine("SharpAngr native API:");
        Console.WriteLine("```csharp");
        Console.WriteLine("var decompiler = project.Analyses.Decompiler();");
        Console.WriteLine("var mainFunc = cfg.GetFunction(project.EntryPoint);");
        Console.WriteLine("var result = decompiler.DecompileFunction(mainFunc);");
        Console.WriteLine("Console.WriteLine(result.SourceCode);");
        Console.WriteLine("```");
        Console.WriteLine();

        Console.WriteLine("SharpAngr compatibility API:");
        Console.WriteLine("```csharp");
        Console.WriteLine("var decompiler = project.Analyses.Decompiler();");
        Console.WriteLine("// Access functions through Python-like interface");
        Console.WriteLine("var functions = cfg.Functions;");
        Console.WriteLine("```");
        Console.WriteLine();

        // Demonstrate the actual compatibility API
        Console.WriteLine("Running compatibility API:");
        using var project = AngrProject.Load(binaryPath);
        
        // Generate prerequisites
        var cfg = project.Analyses.CFGFast();
        var varRecovery = project.Analyses.VariableRecovery();
        var decompiler = project.Analyses.Decompiler();
        
        // Find entry function
        var entryFunction = cfg.GetFunction(project.Entry);
        if (entryFunction != null)
        {
            Console.WriteLine($"Decompiling entry function at 0x{project.Entry:X}...");
            
            try
            {
                var result = decompiler.DecompileFunction(entryFunction);
                
                Console.WriteLine($"Decompilation quality: {result.QualityScore:F1}%");
                Console.WriteLine($"Variables recovered: {result.VariableCount}");
                Console.WriteLine();
                Console.WriteLine("Decompiled code:");
                Console.WriteLine("```c");
                
                // Show first 15 lines of decompiled code
                var lines = result.SourceCode.Split('\n');
                foreach (var line in lines.Take(15))
                {
                    Console.WriteLine(line);
                }
                
                if (lines.Length > 15)
                {
                    Console.WriteLine($"... ({lines.Length - 15} more lines)");
                }
                
                Console.WriteLine("```");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Decompilation failed: {ex.Message}");
            }
        }
        else
        {
            Console.WriteLine("No entry function found for decompilation");
        }
        Console.WriteLine();
    }
}

/// <summary>
/// Example showing advanced Python angr compatibility features
/// </summary>
public class AdvancedCompatibilityExample
{
    public static void DemonstrateAdvancedFeatures(string binaryPath)
    {
        Console.WriteLine("Advanced Python angr Compatibility Features");
        Console.WriteLine("==========================================");

        using var project = AngrProject.Load(binaryPath);

        // Demonstrate factory namespace (Python angr style)
        Console.WriteLine("Factory namespace usage:");
        Console.WriteLine("```python");
        Console.WriteLine("# Python angr");
        Console.WriteLine("state = project.factory.entry_state()");
        Console.WriteLine("```");
        Console.WriteLine();
        Console.WriteLine("```csharp");
        Console.WriteLine("// SharpAngr compatibility");
        Console.WriteLine("var factory = project.Factory;");
        Console.WriteLine("// var state = factory.EntryState(); // Future feature");
        Console.WriteLine("```");
        Console.WriteLine();

        // Demonstrate loader access (Python angr style)
        Console.WriteLine("Loader access:");
        Console.WriteLine("```python");
        Console.WriteLine("# Python angr");
        Console.WriteLine("print(f'Main object: {project.loader.main_object}')");
        Console.WriteLine("print(f'All objects: {len(project.loader.all_objects)}')");
        Console.WriteLine("```");
        Console.WriteLine();
        Console.WriteLine("```csharp");
        Console.WriteLine("// SharpAngr compatibility");
        Console.WriteLine("var loader = project.Loader;");
        Console.WriteLine($"Console.WriteLine($\"Architecture: {{loader.Architecture.Name}}\");");
        Console.WriteLine($"Console.WriteLine($\"Entry point: 0x{{loader.EntryPoint:X}}\");");
        Console.WriteLine("```");
        Console.WriteLine();

        // Show actual loader properties
        var loader = project.Loader;
        Console.WriteLine("Actual loader information:");
        Console.WriteLine($"  Architecture: {loader.Architecture.Name}");
        Console.WriteLine($"  Entry point: 0x{loader.EntryPoint:X}");
        Console.WriteLine($"  Base address: 0x{loader.BaseAddress:X}");
        Console.WriteLine($"  Memory regions: {loader.MemoryRegions.Count}");
        Console.WriteLine();

        // Demonstrate analysis access patterns
        Console.WriteLine("Analysis access patterns:");
        Console.WriteLine("```python");
        Console.WriteLine("# Python angr - snake_case methods");
        Console.WriteLine("cfg = project.analyses.cfg_fast()");
        Console.WriteLine("var_recovery = project.analyses.variable_recovery()");
        Console.WriteLine("```");
        Console.WriteLine();
        Console.WriteLine("```csharp");
        Console.WriteLine("// SharpAngr - both PascalCase and compatibility methods");
        Console.WriteLine("var cfg1 = project.Analyses.CFGFast();           // Native");
        Console.WriteLine("var cfg2 = project.Analyses.cfg_fast();          // Python-style");
        Console.WriteLine("var vars1 = project.Analyses.VariableRecovery(); // Native");
        Console.WriteLine("var vars2 = project.Analyses.variable_recovery(); // Python-style");
        Console.WriteLine("```");
        Console.WriteLine();
    }
}

/// <summary>
/// Migration guide showing common Python angr patterns and their SharpAngr equivalents
/// </summary>
public static class MigrationPatterns
{
    public static void ShowCommonPatterns()
    {
        Console.WriteLine("Common Migration Patterns");
        Console.WriteLine("=========================");
        
        var patterns = new[]
        {
            new {
                Description = "Project creation",
                Python = "project = angr.Project('binary.exe')",
                SharpAngr = "using var project = AngrProject.Load(\"binary.exe\");"
            },
            new {
                Description = "CFG generation",
                Python = "cfg = project.analyses.CFGFast()",
                SharpAngr = "var cfg = project.Analyses.CFGFast();"
            },
            new {
                Description = "Function iteration", 
                Python = "for addr, func in cfg.functions.items():",
                SharpAngr = "foreach (var (addr, func) in cfg.Functions)"
            },
            new {
                Description = "Symbol lookup",
                Python = "symbol = project.loader.find_symbol('main')",
                SharpAngr = "var symbol = project.GetSymbol(\"main\");"
            },
            new {
                Description = "Memory reading",
                Python = "data = project.loader.memory.load(addr, size)",
                SharpAngr = "var data = project.ReadBytes(addr, size);"
            },
            new {
                Description = "Architecture info",
                Python = "print(project.arch.name, project.arch.bits)",
                SharpAngr = "Console.WriteLine($\"{project.Arch.Name} {project.Arch.Bits}\");"
            }
        };

        foreach (var pattern in patterns)
        {
            Console.WriteLine($"{pattern.Description}:");
            Console.WriteLine($"  Python:    {pattern.Python}");
            Console.WriteLine($"  SharpAngr: {pattern.SharpAngr}");
            Console.WriteLine();
        }
    }
}