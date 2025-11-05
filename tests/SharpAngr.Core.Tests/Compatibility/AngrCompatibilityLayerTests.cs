using Xunit;
using SharpAngr.Compatibility;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.DependencyInjection;
using SharpAngr.Core.Execution;
using SharpAngr.Core.Symbolic;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace SharpAngr.Core.Tests.Compatibility;

public class AngrCompatibilityLayerTests
{
    private readonly IServiceProvider _serviceProvider;

    public AngrCompatibilityLayerTests()
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddConsole());
        services.AddSharpAngrServices();
        _serviceProvider = services.BuildServiceProvider();
    }

    [Fact]
    public void AngrProject_StaticFactory_CreatesProject()
    {
        // Arrange & Act - using mock binary data since we don't have real files
        var binaryData = new byte[] { 0x4D, 0x5A }; // PE header start
        var project = Angr.Project(binaryData, "test.exe", _serviceProvider);

        // Assert
        Assert.NotNull(project);
        Assert.Equal("test.exe", project.Filename);
        Assert.NotNull(project.Binary);
        Assert.NotNull(project.Arch);
    }

    [Fact]
    public void AngrProject_AnalysesProperty_ProvidesAccessToAnalyses()
    {
        // Arrange
        var binaryData = CreateMockPEBinary();
        var project = new AngrProject(binaryData, "test.exe", _serviceProvider);

        // Act & Assert
        Assert.NotNull(project.analyses);
        
        // Should not throw when accessing analysis methods
        var cfg = project.analyses.CFGFast();
        Assert.NotNull(cfg);
    }

    [Fact]
    public void AngrProject_FactoryProperty_ProvidesAccessToFactory()
    {
        // Arrange
        var binaryData = CreateMockPEBinary();
        var project = new AngrProject(binaryData, "test.exe", _serviceProvider);

        // Act & Assert
        Assert.NotNull(project.factory);
        
        var state = project.factory.entry_state();
        Assert.NotNull(state);
        Assert.Equal(project.EntryPoint, state.Address);
    }

    [Fact]
    public void AngrProject_CFGFastAnalysis_WorksWithCompatibilityAPI()
    {
        // Arrange
        var binaryData = CreateMockPEBinary();
        var project = new AngrProject(binaryData, "test.exe", _serviceProvider);

        // Act
        var cfg = project.analyses_CFGFast();

        // Assert
        Assert.NotNull(cfg);
        Assert.IsType<CFGFast>(cfg);
    }

    [Fact]
    public void AngrProject_StateFactory_CreatesCorrectStates()
    {
        // Arrange
        var binaryData = CreateMockPEBinary();
        var project = new AngrProject(binaryData, "test.exe", _serviceProvider);

        // Act
        var entryState = project.factory_entry_state();
        var blankState = project.factory_blank_state(0x1000);
        var callState = project.factory_call_state(0x2000, 0x123, 0x456);

        // Assert
        Assert.NotNull(entryState);
        Assert.Equal(project.EntryPoint, entryState.Address);
        
        Assert.NotNull(blankState);
        Assert.Equal(0x1000UL, blankState.Address);
        
        Assert.NotNull(callState);
        Assert.Equal(0x2000UL, callState.Address);
    }

    [Fact]
    public void AngrProject_ExploreMethod_ReturnsExplorationResult()
    {
        // Arrange
        var binaryData = CreateMockPEBinary();
        var project = new AngrProject(binaryData, "test.exe", _serviceProvider);

        // Act
        var result = project.explore(
            find: state => state.Address == 0x401000,
            avoid: state => state.Address == 0x401100,
            maxSteps: 10
        );

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.Found);
        Assert.NotNull(result.Avoided);
        Assert.NotNull(result.Active);
    }

    [Fact]
    public void AngrCompatibilityExtensions_WorkWithStates()
    {
        // Arrange
        var binaryData = CreateMockPEBinary();
        var project = new AngrProject(binaryData, "test.exe", _serviceProvider);
        var state = project.factory.entry_state();

        // Act & Assert - Python angr-like syntax
        var addr = state.addr();
        var solver = state.solver();
        var memory = state.memory();
        var regs = state.regs();

        Assert.Equal(state.Address, addr);
        Assert.NotNull(solver);
        Assert.NotNull(memory);
        Assert.NotNull(regs);
    }

    [Fact]
    public void AnalysesNamespace_ProvidesMethodAccess()
    {
        // Arrange
        var binaryData = CreateMockPEBinary();
        var project = new AngrProject(binaryData, "test.exe", _serviceProvider);

        // Act
        var cfg = project.analyses.CFGFast();
        var varRecovery = project.analyses.VariableRecovery(cfg);
        var decompiler = project.analyses.Decompiler(cfg, varRecovery);

        // Assert
        Assert.NotNull(cfg);
        Assert.NotNull(varRecovery);
        Assert.NotNull(decompiler);
    }

    [Fact]
    public void FactoryNamespace_ProvidesMethodAccess()
    {
        // Arrange
        var binaryData = CreateMockPEBinary();
        var project = new AngrProject(binaryData, "test.exe", _serviceProvider);

        // Act
        var state = project.factory.entry_state();
        var simgr = project.factory.simgr(state);
        var blankState = project.factory.blank_state(0x1000);
        var callState = project.factory.call_state(0x2000, 0x123);

        // Assert
        Assert.NotNull(state);
        Assert.NotNull(simgr);
        Assert.NotNull(blankState);
        Assert.NotNull(callState);
    }

    [Fact]
    public void AngrProject_PropertiesMatchBinary()
    {
        // Arrange
        var binaryData = CreateMockPEBinary();
        var project = new AngrProject(binaryData, "test.exe", _serviceProvider);

        // Act & Assert
        Assert.Equal(project.Binary.FilePath, project.Filename);
        Assert.Equal(project.Binary.EntryPoint, project.EntryPoint);
        Assert.Equal(project.Binary.BaseAddress, project.BaseAddress);
        Assert.Equal(project.Binary.Architecture, project.Arch);
    }

    [Fact]
    public void ExplorationResult_HasCorrectStructure()
    {
        // Arrange & Act
        var result = new global::SharpAngr.Compatibility.ExplorationResult
        {
            Found = new List<SimState>(),
            Avoided = new List<SimState>(),
            Active = new List<SimState>(),
            Steps = 42
        };

        // Assert
        Assert.NotNull(result.Found);
        Assert.NotNull(result.Avoided);
        Assert.NotNull(result.Active);
        Assert.Equal(42, result.Steps);
    }

    [Fact]
    public void AngrProject_BinaryAnalysisExtension_Works()
    {
        // Arrange
        var binaryData = CreateMockPEBinary();
        var project = new AngrProject(binaryData, "test.exe", _serviceProvider);

        // Act
        var binaryAnalysis = project.analyses_BinaryAnalysis();
        var results = binaryAnalysis.Analyze();

        // Assert
        Assert.NotNull(binaryAnalysis);
        Assert.NotNull(results);
        Assert.NotNull(results.EntropyAnalysis);
        Assert.NotNull(results.StringAnalysis);
        Assert.NotNull(results.SignatureMatches);
    }

    private byte[] CreateMockPEBinary()
    {
        // Create a minimal PE header for testing
        var data = new byte[1024];
        
        // DOS header
        data[0] = 0x4D; // 'M'
        data[1] = 0x5A; // 'Z'
        
        // PE signature offset (at 0x3C)
        data[0x3C] = 0x80; // PE header at offset 0x80
        
        // PE signature at offset 0x80
        data[0x80] = 0x50; // 'P'
        data[0x81] = 0x45; // 'E'
        data[0x82] = 0x00; // null
        data[0x83] = 0x00; // null
        
        // Some test strings for analysis
        var testString = "Hello World Test String";
        var stringBytes = System.Text.Encoding.ASCII.GetBytes(testString);
        Array.Copy(stringBytes, 0, data, 100, stringBytes.Length);
        
        return data;
    }
}

public class AngrCompatibilityIntegrationTests
{
    [Fact]
    public void PythonAngrPattern_BasicUsage_WorksInSharpAngr()
    {
        // This test demonstrates that Python angr patterns work in SharpAngr
        // with minimal syntax changes
        
        // Arrange - simulate Python angr usage pattern
        var binaryData = CreateTestBinary();
        
        // Act - Python angr-like code
        var p = Angr.Project(binaryData, "test.exe");
        var cfg = p.analyses.CFGFast();
        var state = p.factory.entry_state();
        var simgr = p.factory.simgr(state);
        
        // Assert - verify it works like Python angr
        Assert.NotNull(p);
        Assert.NotNull(cfg);
        Assert.NotNull(state);
        Assert.NotNull(simgr);
        
        // Python-style property access
        Assert.Equal(p.Binary.EntryPoint, state.addr());
    }

    [Fact]
    public void PythonAngrPattern_AnalysisChaining_WorksInSharpAngr()
    {
        // Arrange
        var binaryData = CreateTestBinary();
        var p = Angr.Project(binaryData, "test.exe");
        
        // Act - chained analysis like Python angr
        var cfg = p.analyses.CFGFast();
        var varRecovery = p.analyses.VariableRecovery(cfg);
        var decompiler = p.analyses.Decompiler(cfg, varRecovery);
        
        // Assert
        Assert.NotNull(cfg);
        Assert.NotNull(varRecovery);
        Assert.NotNull(decompiler);
    }

    [Fact]
    public void PythonAngrPattern_StateManipulation_WorksInSharpAngr()
    {
        // Arrange
        var binaryData = CreateTestBinary();
        var p = Angr.Project(binaryData, "test.exe");
        var state = p.factory.entry_state();
        
        // Act - Python angr-like state manipulation
        var solver = state.solver();
        var memory = state.memory();
        var regs = state.regs();
        
        // Create symbolic value (Python: state.solver.BVS('x', 32))
        var x = SymbolicValueFactory.Variable("x", 32);
        
        // Assert
        Assert.NotNull(solver);
        Assert.NotNull(memory);
        Assert.NotNull(regs);
        Assert.NotNull(x);
        Assert.Equal("x", x.Name);
        Assert.Equal(32, x.SizeBits);
    }

    private byte[] CreateTestBinary()
    {
        var data = new byte[512];
        // Minimal PE structure
        data[0] = 0x4D; data[1] = 0x5A; // MZ header
        data[0x3C] = 0x80; // PE offset
        data[0x80] = 0x50; data[0x81] = 0x45; // PE signature
        return data;
    }
}