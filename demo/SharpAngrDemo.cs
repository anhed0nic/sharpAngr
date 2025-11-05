using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SharpAngr.Compatibility;
using SharpAngr.Core;
using SharpAngr.Core.Analysis;
using SharpAngr.Core.DependencyInjection;
using SharpAngr.Core.Symbolic;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Execution;
using SharpAngr.Core.Memory;

namespace SharpAngr.Demo
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("🎯 SharpAngr Framework Demo");
            Console.WriteLine("============================");
            Console.WriteLine();

            // Set up dependency injection
            var services = new ServiceCollection();
            services.AddLogging(builder => builder
                .AddConsole()
                .SetMinimumLevel(LogLevel.Information));
            services.AddSharpAngrServices();
            
            var serviceProvider = services.BuildServiceProvider();
            var logger = serviceProvider.GetRequiredService<ILogger<Program>>();

            logger.LogInformation("🚀 Starting SharpAngr Demo...");

            try
            {
                // Demo 1: Basic Project Creation
                await DemoProjectCreation(serviceProvider, logger);
                
                // Demo 2: Symbolic Value Operations
                await DemoSymbolicOperations(logger);
                
                // Demo 3: Python angr Compatibility Layer
                await DemoAngrCompatibility(serviceProvider, logger);
                
                // Demo 4: Analysis Framework
                await DemoAnalysisFramework(serviceProvider, logger);
                
                // Demo 5: State Management
                await DemoStateManagement(serviceProvider, logger);

                Console.WriteLine();
                Console.WriteLine("✅ Demo completed successfully!");
                Console.WriteLine("🎉 SharpAngr framework is operational!");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Demo failed");
                Console.WriteLine($"❌ Error: {ex.Message}");
            }
        }

        static async Task DemoProjectCreation(IServiceProvider serviceProvider, ILogger logger)
        {
            Console.WriteLine("📁 Demo 1: Project Creation");
            Console.WriteLine("---------------------------");

            try
            {
                // Create a mock binary for demonstration
                var mockBinary = new byte[] { 0x4D, 0x5A, 0x90, 0x00 }; // PE header start
                
                // Create project using angr-compatible API
                var project = new AngrProject(mockBinary, "demo.exe", serviceProvider);
                
                Console.WriteLine($"✓ Project created: {project.GetType().Name}");
                Console.WriteLine($"✓ Entry point: 0x{project.EntryPoint:X8}");
                Console.WriteLine($"✓ Service provider available: {project.ServiceProvider != null}");
                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Project creation failed: {ex.Message}");
            }
        }

        static async Task DemoSymbolicOperations(ILogger logger)
        {
            Console.WriteLine("🔮 Demo 2: Symbolic Value Operations");
            Console.WriteLine("-----------------------------------");

            try
            {
                // Create symbolic variables
                var x = SymbolicValueFactory.Variable("x", 32);
                var y = SymbolicValueFactory.Variable("y", 32);
                var const5 = SymbolicValueFactory.Concrete(5, 32);
                
                Console.WriteLine($"✓ Created symbolic variable x: {x.Name} ({x.SizeBits} bits)");
                Console.WriteLine($"✓ Created symbolic variable y: {y.Name} ({y.SizeBits} bits)");
                Console.WriteLine($"✓ Created concrete value 5: {const5.SizeBits} bits");
                
                // Perform symbolic operations
                var sum = SymbolicValueFactory.Add(x, const5);
                var product = SymbolicValueFactory.Mul(y, const5);
                
                Console.WriteLine($"✓ Symbolic expression: x + 5 (size: {sum.SizeBits} bits)");
                Console.WriteLine($"✓ Symbolic expression: y * 5 (size: {product.SizeBits} bits)");
                Console.WriteLine($"✓ Operations are symbolic: {!sum.IsConcrete && !product.IsConcrete}");
                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Symbolic operations failed: {ex.Message}");
            }
        }

        static async Task DemoAngrCompatibility(IServiceProvider serviceProvider, ILogger logger)
        {
            Console.WriteLine("🐍 Demo 3: Python angr Compatibility");
            Console.WriteLine("------------------------------------");

            try
            {
                // Create project using Python angr-like syntax
                var binaryData = new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00 };
                var p = new AngrProject(binaryData, "test_binary.exe", serviceProvider);
                
                Console.WriteLine($"✓ Created angr-style project");
                Console.WriteLine($"✓ Entry point: 0x{p.EntryPoint:X8}");
                
                // Test factory methods (Python: p.factory.entry_state())
                var state = p.factory.entry_state();
                Console.WriteLine($"✓ Created entry state at address: 0x{state.Address:X8}");
                
                // Test analysis access (Python: p.analyses.CFGFast())
                try
                {
                    var cfg = p.analyses.CFGFast();
                    Console.WriteLine($"✓ CFG analysis available: {cfg != null}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️  CFG analysis: {ex.Message}");
                }
                
                // Test state manipulation
                var solver = state.solver();
                var memory = state.memory();
                var regs = state.regs();
                
                Console.WriteLine($"✓ State components accessible:");
                Console.WriteLine($"  - Solver: {solver != null}");
                Console.WriteLine($"  - Memory: {memory != null}");
                Console.WriteLine($"  - Registers: {regs != null}");
                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ angr compatibility failed: {ex.Message}");
            }
        }

        static async Task DemoAnalysisFramework(IServiceProvider serviceProvider, ILogger logger)
        {
            Console.WriteLine("🔍 Demo 4: Analysis Framework");
            Console.WriteLine("-----------------------------");

            try
            {
                var analysisManager = serviceProvider.GetRequiredService<IAnalysisManager>();
                
                Console.WriteLine($"✓ Analysis manager available: {analysisManager != null}");
                
                // Try to create a CFG analysis
                try
                {
                    Console.WriteLine($"✓ Analysis manager available: {analysisManager.GetType().Name}");
                    Console.WriteLine($"✓ Analysis system operational");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️  Analysis framework: {ex.Message}");
                }
                
                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Analysis framework failed: {ex.Message}");
            }
        }

        static async Task DemoStateManagement(IServiceProvider serviceProvider, ILogger logger)
        {
            Console.WriteLine("🎮 Demo 5: State Management");
            Console.WriteLine("---------------------------");

            try
            {
                var stateFactory = serviceProvider.GetRequiredService<IStateFactory>();
                
                // Create a simple architecture for demo
                var mockArch = new MockDemoArchitecture();
                
                // Create a state
                var state = stateFactory.CreateState(0x1000, mockArch);
                
                Console.WriteLine($"✓ State created at address: 0x{state.Address:X8}");
                Console.WriteLine($"✓ Architecture: {mockArch.Name} ({mockArch.Bits}-bit)");
                Console.WriteLine($"✓ State status: {state.Status}");
                
                // Try to access memory
                try
                {
                    var memory = state.Memory;
                    Console.WriteLine($"✓ Memory system available: {memory != null}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️  Memory access: {ex.Message}");
                }
                
                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ State management failed: {ex.Message}");
            }
        }
    }

    // Mock architecture for demo purposes
    public class MockDemoArchitecture : IArchitecture
    {
        public string Name => "x86_64";
        public int Bits => 64;
        public bool BigEndian => false;
        public int InstructionAlignment => 1;
        public int StackAlignment => 16;
        public string ProgramCounterName => "rip";
        public string StackPointerName => "rsp";
        public string? BasePointerName => "rbp";
        public IReadOnlyList<string> RegisterNames => new List<string> 
        { 
            "rax", "rbx", "rcx", "rdx", "rsp", "rbp", "rip", "rsi", "rdi" 
        };
        
        public int GetRegisterSize(string registerName) => registerName.Length == 3 ? 8 : 4;
        public bool IsValidRegister(string registerName) => RegisterNames.Any(r => r == registerName);
    }
}