using SharpAngr.Core;
using SharpAngr.Core.Execution;
using Microsoft.Extensions.Logging;

namespace SharpAngr.Examples;

/// <summary>
/// Basic usage example of SharpAngr for binary analysis
/// </summary>
class Program
{
    static async Task Main(string[] args)
    {
        // Configure logging
        using var loggerFactory = LoggerFactory.Create(builder =>
            builder.AddConsole().SetMinimumLevel(LogLevel.Information));
        var logger = loggerFactory.CreateLogger<Core.SharpAngr>();

        Console.WriteLine("SharpAngr Basic Example");
        Console.WriteLine("======================");

        try
        {
            // Example 1: Basic API usage without loading a real binary
            await BasicApiExample(logger);
            
            // Example 2: Symbolic execution concepts
            await SymbolicExecutionExample(logger);
            
            // Example 3: Path exploration strategies
            await PathExplorationExample(logger);
            
            Console.WriteLine("\n✅ All examples completed successfully!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error: {ex.Message}");
        }
    }

    static async Task BasicApiExample(ILogger<Core.SharpAngr> logger)
    {
        Console.WriteLine("\n🔍 Example 1: Basic API Usage");
        Console.WriteLine("--------------------------------");

        // Create SharpAngr instance
        var sharpAngr = new Core.SharpAngr(logger);
        Console.WriteLine("✓ Created SharpAngr instance");

        // Demonstrate API without loading a binary
        var functions = sharpAngr.GetFunctions().ToList();
        Console.WriteLine($"✓ Functions found: {functions.Count} (expected 0 without loaded binary)");

        var function = sharpAngr.GetFunction("main");
        Console.WriteLine($"✓ Function 'main': {(function != null ? "Found" : "Not found")} (expected not found)");

        // Test analysis options
        var options = new AnalysisOptions
        {
            InitialStackPointer = 0x7FFF_0000,
            MaxConstraints = 500,
            VerboseLogging = false
        };
        Console.WriteLine($"✓ Created analysis options: Stack=0x{options.InitialStackPointer:X}, MaxConstraints={options.MaxConstraints}");
    }

    static async Task SymbolicExecutionExample(ILogger<Core.SharpAngr> logger)
    {
        Console.WriteLine("\n🔧 Example 2: Symbolic Execution Concepts");
        Console.WriteLine("------------------------------------------");

        var sharpAngr = new Core.SharpAngr(logger);

        // Test exploration strategies
        var strategies = new[]
        {
            ExplorationStrategy.DepthFirst,
            ExplorationStrategy.BreadthFirst,
            ExplorationStrategy.Priority
        };

        foreach (var strategy in strategies)
        {
            Console.WriteLine($"✓ Strategy {strategy}: Available for path exploration");
        }

        // Demonstrate what would happen if we tried to create states without a binary
        try
        {
            var state = sharpAngr.CreateEntryState();
            Console.WriteLine("❌ This should not happen - no binary loaded");
        }
        catch (InvalidOperationException)
        {
            Console.WriteLine("✓ Correctly prevented state creation without loaded binary");
        }
    }

    static async Task PathExplorationExample(ILogger<Core.SharpAngr> logger)
    {
        Console.WriteLine("\n🗺️  Example 3: Path Exploration Concepts");
        Console.WriteLine("------------------------------------------");

        var sharpAngr = new Core.SharpAngr(logger);

        // Demonstrate the API that would be used with a real binary
        Console.WriteLine("📋 Path exploration methods available:");
        Console.WriteLine("   • Explore(state, maxSteps, strategy) - General exploration");
        Console.WriteLine("   • FindPath(targetAddress, maxSteps) - Find paths to specific address");
        Console.WriteLine("   • AvoidAddress(avoidAddress, maxSteps) - Exploration avoiding address");
        Console.WriteLine("   • ConcreteExecution(maxSteps) - Single-path concrete execution");

        // Show typical usage patterns
        Console.WriteLine("\n📝 Typical usage patterns:");
        Console.WriteLine("   1. Load binary: await SharpAngr.CreateAsync(\"binary.exe\")");
        Console.WriteLine("   2. Create state: var state = sharpAngr.CreateEntryState()");
        Console.WriteLine("   3. Explore: var result = sharpAngr.Explore(state, 1000)");
        Console.WriteLine("   4. Analyze results: result.FoundStates, result.DeadStates");

        Console.WriteLine("\n🎯 Analysis capabilities:");
        Console.WriteLine("   • Symbolic execution with constraint solving");
        Console.WriteLine("   • Multiple architecture support (x86, x64, ARM)");
        Console.WriteLine("   • PE binary format loading");
        Console.WriteLine("   • VEX IR intermediate representation");
        Console.WriteLine("   • Z3-based constraint solving");
    }
}

/// <summary>
/// Example showing how to use SharpAngr with a real binary (when available)
/// </summary>
class RealBinaryExample
{
    public static async Task RunWithBinary(string binaryPath)
    {
        Console.WriteLine($"\n🔍 Analyzing binary: {binaryPath}");
        Console.WriteLine("=====================================");

        try
        {
            // Load the binary
            var sharpAngr = await Core.SharpAngr.CreateAsync(binaryPath);
            Console.WriteLine($"✓ Loaded binary: {sharpAngr.Project.MainBinary.Name}");
            Console.WriteLine($"   Entry point: 0x{sharpAngr.Project.MainBinary.EntryPoint:X}");
            Console.WriteLine($"   Architecture: {sharpAngr.Project.Architecture.Name}");

            // Get function information
            var functions = sharpAngr.GetFunctions().ToList();
            Console.WriteLine($"✓ Found {functions.Count} functions");

            foreach (var func in functions.Take(5)) // Show first 5 functions
            {
                Console.WriteLine($"   • {func.Name} @ 0x{func.Address:X} (size: {func.Size} bytes)");
            }

            // Create symbolic execution state
            var state = sharpAngr.CreateEntryState();
            Console.WriteLine($"✓ Created symbolic state at entry point");

            // Perform basic exploration
            var result = sharpAngr.Explore(state, maxSteps: 100);
            Console.WriteLine($"✓ Exploration completed:");
            Console.WriteLine($"   • Found states: {result.FoundStates.Count}");
            Console.WriteLine($"   • Dead states: {result.DeadStates.Count}");
            Console.WriteLine($"   • Explored states: {result.ExploredStateCount}");
            Console.WriteLine($"   • Execution time: {result.Duration.TotalMilliseconds:F1}ms");

            // Try concrete execution
            var concreteState = sharpAngr.ConcreteExecution(maxSteps: 50);
            Console.WriteLine($"✓ Concrete execution status: {concreteState.Status}");
            Console.WriteLine($"   • Steps taken: {concreteState.StepCount}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error analyzing binary: {ex.Message}");
        }
    }
}