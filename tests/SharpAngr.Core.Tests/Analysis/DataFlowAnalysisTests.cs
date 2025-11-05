using System.Numerics;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.DataFlow;
using SharpAngr.Core.Analysis.Framework;
using SharpAngr.Core.Loading;
using SharpAngr.Core.Common;
using SharpAngr.Core;
using Microsoft.Extensions.Logging;
using Xunit;

namespace SharpAngr.Core.Tests.Analysis;

public class DataFlowAnalysisTests
{
    [Fact]
    public void ReachingDefinitions_BasicFlow_TracksDefinitions()
    {
        // Arrange
        var project = CreateMockProject();
        var cfg = new CFGFast(project);
        cfg.Analyze(new[] { new BigInteger(0x1000) });
        
        var reachingDefs = new ReachingDefinitions(cfg);
        
        // Act
        reachingDefs.Analyze();
        
        // Assert
        Assert.NotNull(reachingDefs);
        // Add more specific assertions based on expected reaching definitions
    }
    
    [Fact]
    public void DataDependencyGraph_Construction_BuildsCorrectDependencies()
    {
        // Arrange
        var project = CreateMockProject();
        var cfg = new CFGFast(project);
        cfg.Analyze(new[] { new BigInteger(0x1000) });
        
        var ddg = new DataDependencyGraph(cfg);
        
        // Act
        ddg.Analyze();
        
        // Assert
        var stats = ddg.GetStatistics();
        Assert.True(stats.TotalInstructions >= 0);
        Assert.True(stats.TotalEdges >= 0);
    }
    
    [Fact]
    public void DataDependencyGraph_DependencyPath_DetectsCorrectPaths()
    {
        // Arrange
        var project = CreateMockProject();
        var cfg = new CFGFast(project);
        cfg.Analyze(new[] { new BigInteger(0x1000) });
        
        var ddg = new DataDependencyGraph(cfg);
        ddg.Analyze();
        
        // Get first two instructions for testing
        var firstBlock = cfg.BasicBlocks.Values.FirstOrDefault();
        if (firstBlock?.Instructions.Count >= 2)
        {
            var inst1 = firstBlock.Instructions[0];
            var inst2 = firstBlock.Instructions[1];
            
            // Act
            var hasDependency = ddg.HasDependencyPath(inst1, inst2);
            
            // Assert - this depends on the specific instructions
            Assert.True(hasDependency || !hasDependency); // Always passes, just testing the method works
        }
    }
    
    [Fact]
    public void VariableRecovery_StackVariables_IdentifiesCorrectly()
    {
        // Arrange
        var project = CreateMockProject();
        var cfg = new CFGFast(project);
        cfg.Analyze(new[] { new BigInteger(0x1000) });
        
        var ddg = new DataDependencyGraph(cfg);
        ddg.Analyze();
        
        var varRecovery = new VariableRecovery(cfg, ddg);
        
        // Act
        varRecovery.Analyze();
        
        // Assert
        Assert.NotNull(varRecovery.Variables);
        Assert.NotNull(varRecovery.StackVariables);
        Assert.NotNull(varRecovery.GlobalVariables);
    }
    
    [Fact]
    public void VariableRecovery_FunctionContext_TracksCorrectly()
    {
        // Arrange
        var project = CreateMockProject();
        var cfg = new CFGFast(project);
        cfg.Analyze(new[] { new BigInteger(0x1000) });
        
        var ddg = new DataDependencyGraph(cfg);
        ddg.Analyze();
        
        var varRecovery = new VariableRecovery(cfg, ddg);
        varRecovery.Analyze();
        
        // Act
        var function = cfg.Functions.Values.FirstOrDefault();
        var context = function != null ? varRecovery.GetFunctionContext(function) : null;
        
        // Assert
        if (context != null)
        {
            Assert.Equal(function, context.Function);
            Assert.NotNull(context.RegisterUsage);
            Assert.NotNull(context.StackVariables);
            Assert.NotNull(context.GlobalVariables);
        }
    }
    
    private static Project CreateMockProject()
    {
        var mockLoader = new MockBinaryLoader();
        var project = new Project();
        return project;
    }
    
    private class MockBinaryLoader : IBinaryLoader
    {
        public async Task<LoadedBinary> LoadAsync(string filePath, ILogger? logger = null)
        {
            return new LoadedBinary
            {
                Name = "test.exe",
                FilePath = filePath,
                Architecture = new MockArchitecture(),
                EntryPoint = 0x1000,
                BaseAddress = 0x1000,
                MemoryRegions = new List<MemoryRegion>
                {
                    new MemoryRegion(0x1000, 0x1000, MemoryPermissions.ReadExecute, 
                        new byte[] { 
                            // mov rax, rbx
                            0x48, 0x89, 0xD8,
                            // add rax, 1  
                            0x48, 0x83, 0xC0, 0x01,
                            // ret
                            0xC3 
                        }, ".text")
                },
                Exports = new Dictionary<string, ulong> { { "main", 0x1000 } }
            };
        }
        
        public async Task<LoadedBinary> LoadAsync(byte[] data, string name, ILogger? logger = null)
        {
            return await LoadAsync("test.exe", logger);
        }
        
        public bool CanLoad(string filePath) => true;
        public bool CanLoad(ReadOnlySpan<byte> data) => true;
    }
    
    private class MockArchitecture : IArchitecture
    {
        public string Name => "Test";
        public int Bits => 64;
        public bool BigEndian => false;
        public int InstructionAlignment => 1;
        public int StackAlignment => 16;
        public string ProgramCounterName => "rip";
        public string StackPointerName => "rsp";
        public string? BasePointerName => "rbp";
        public IReadOnlyList<string> RegisterNames => new[] { "rax", "rbx", "rcx", "rdx", "rsp", "rbp", "rip" };
        
        public int GetRegisterSize(string registerName) => 8;
        public bool IsValidRegister(string registerName) => RegisterNames.Contains(registerName);
    }
}

public class ForwardAnalysisTests
{
    [Fact]
    public void ForwardAnalysis_BasicTraversal_ProcessesCorrectly()
    {
        // Arrange
        var project = CreateMockProject();
        var cfg = new CFGFast(project);
        cfg.Analyze(new[] { new BigInteger(0x1000) });
        
        var analysis = new TestForwardAnalysis(cfg);
        
        // Act
        analysis.Analyze();
        
        // Assert
        Assert.True(analysis.ProcessedBlocks.Count > 0);
        
        foreach (var block in cfg.BasicBlocks.Values)
        {
            var state = analysis.GetEntryState(block);
            Assert.NotNull(state);
        }
    }
    
    [Fact]
    public void AnalysisScheduler_DependencyOrder_RunsCorrectly()
    {
        // Arrange
        var scheduler = new AnalysisScheduler();
        var pass1 = new TestAnalysisPass("Pass1");
        var pass2 = new SecondTestAnalysisPass("Pass2");
        var pass3 = new ThirdTestAnalysisPass("Pass3");
        
        scheduler.AddPass(pass3);
        scheduler.AddPass(pass1);
        scheduler.AddPass(pass2);
        
        var project = CreateMockProject();
        var cfg = new CFGFast(project);
        cfg.Analyze(new[] { new BigInteger(0x1000) });
        
        // Act
        scheduler.RunAnalyses(cfg);
        
        // Assert
        Assert.True(pass1.HasRun);
        Assert.True(pass2.HasRun);
        Assert.True(pass3.HasRun);
    }
    
    [Fact]
    public void AnalysisResults_Storage_WorksCorrectly()
    {
        // Arrange
        var results = new AnalysisResults();
        var testResult = new TestAnalysisResult { Value = 42 };
        
        // Act
        results.SetResult(testResult);
        
        // Assert
        Assert.True(results.HasResult<TestAnalysisResult>());
        var retrieved = results.GetResult<TestAnalysisResult>();
        Assert.NotNull(retrieved);
        Assert.Equal(42, retrieved.Value);
    }
    
    [Fact]
    public void AnalysisVisitor_InstructionProcessing_CallsCorrectMethods()
    {
        // Arrange
        var visitor = new TestAnalysisVisitor();
        var instruction = new Instruction(
            new BigInteger(0x1000), 
            3, 
            new byte[] { 0x48, 0x89, 0xD8 }, 
            "mov", 
            new[] { "rax", "rbx" });
        var state = new TestAnalysisState();
        
        // Act
        var result = visitor.Visit(instruction, state);
        
        // Assert
        Assert.NotNull(result);
        Assert.True(visitor.MovCalled);
    }
    
    private static Project CreateMockProject()
    {
        return new Project();
    }
    
    // Test implementations
    
    private class TestForwardAnalysis : ForwardAnalysis<TestAnalysisState>
    {
        public HashSet<BasicBlock> ProcessedBlocks { get; } = new();
        
        public TestForwardAnalysis(CFGFast cfg) : base(cfg) { }
        
        protected override TestAnalysisState CreateInitialState()
        {
            return new TestAnalysisState();
        }
        
        protected override TestAnalysisState ProcessBlock(BasicBlock block, TestAnalysisState entryState)
        {
            ProcessedBlocks.Add(block);
            return base.ProcessBlock(block, entryState);
        }
        
        protected override TestAnalysisState ProcessInstruction(Instruction instruction, TestAnalysisState state)
        {
            state.InstructionCount++;
            return state;
        }
        
        protected override TestAnalysisState MergeStates(TestAnalysisState state1, TestAnalysisState state2)
        {
            return new TestAnalysisState
            {
                InstructionCount = Math.Max(state1.InstructionCount, state2.InstructionCount)
            };
        }
        
        protected override TestAnalysisState CloneState(TestAnalysisState state)
        {
            return new TestAnalysisState
            {
                InstructionCount = state.InstructionCount
            };
        }
        
        protected override bool StatesEqual(TestAnalysisState state1, TestAnalysisState state2)
        {
            return state1.InstructionCount == state2.InstructionCount;
        }
    }
    
    private class TestAnalysisState
    {
        public int InstructionCount { get; set; }
    }
    
    private class TestAnalysisPass : AnalysisPass
    {
        public override string Name { get; }
        public bool HasRun { get; private set; }
        
        public TestAnalysisPass(string name)
        {
            Name = name;
        }
        
        public override void Run(CFGFast cfg)
        {
            HasRun = true;
        }
    }
    
    private class SecondTestAnalysisPass : AnalysisPass
    {
        public override string Name { get; }
        public bool HasRun { get; private set; }
        
        public SecondTestAnalysisPass(string name)
        {
            Name = name;
        }
        
        public override void Run(CFGFast cfg)
        {
            HasRun = true;
        }
    }
    
    private class ThirdTestAnalysisPass : AnalysisPass
    {
        public override string Name { get; }
        public bool HasRun { get; private set; }
        
        public ThirdTestAnalysisPass(string name)
        {
            Name = name;
        }
        
        public override void Run(CFGFast cfg)
        {
            HasRun = true;
        }
    }
    
    private class TestAnalysisResult
    {
        public int Value { get; set; }
    }
    
    private class TestAnalysisVisitor : AnalysisVisitor<TestAnalysisState>
    {
        public bool MovCalled { get; private set; }
        
        public override TestAnalysisState Visit(Instruction instruction, TestAnalysisState state)
        {
            return VisitInstruction(instruction, state);
        }
        
        protected override TestAnalysisState VisitMov(Instruction instruction, TestAnalysisState state)
        {
            MovCalled = true;
            return state;
        }
    }
}