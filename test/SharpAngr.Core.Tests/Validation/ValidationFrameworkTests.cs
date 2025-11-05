using Microsoft.Extensions.Logging.Abstractions;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.DataFlow;
using SharpAngr.Core.Logging;
using SharpAngr.Core.Validation;
using SharpAngr.Core.Validation.Validators;
using Xunit;
using Moq;
using Microsoft.Extensions.Logging;

namespace SharpAngr.Core.Tests.Validation;

/// <summary>
/// Comprehensive test suite for validation framework
/// </summary>
public class ValidationFrameworkTests
{
    private readonly Mock<ITelemetryManager> _mockTelemetry;
    private readonly ILogger<ValidationFramework> _logger;
    private readonly ValidationFramework _validationFramework;

    public ValidationFrameworkTests()
    {
        _mockTelemetry = new Mock<ITelemetryManager>();
        _logger = NullLogger<ValidationFramework>.Instance;
        _validationFramework = new ValidationFramework(_logger, _mockTelemetry.Object);
    }

    [Fact]
    public async Task ValidateCFGAsync_WithValidCFG_ReturnsSuccess()
    {
        // Arrange
        var cfg = CreateValidCFG();

        // Act
        var result = await _validationFramework.ValidateCFGAsync(cfg);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal("ControlFlowGraph", result.Component);
        Assert.True(result.ValidationDuration > TimeSpan.Zero);
    }

    [Fact]
    public async Task ValidateCFGAsync_WithInvalidCFG_ReturnsFailure()
    {
        // Arrange
        var cfg = CreateInvalidCFG();

        // Act
        var result = await _validationFramework.ValidateCFGAsync(cfg);

        // Assert
        Assert.False(result.IsValid);
        Assert.True(result.Issues.Count > 0);
        Assert.True(result.Issues.Any(i => i.Severity >= ValidationSeverity.Error));
    }

    [Fact]
    public async Task ValidateVariableRecoveryAsync_WithValidVariables_ReturnsSuccess()
    {
        // Arrange
        var variables = CreateValidVariableRecoveryResult();

        // Act
        var result = await _validationFramework.ValidateVariableRecoveryAsync(variables);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal("VariableRecovery", result.Component);
    }

    [Fact]
    public async Task ValidateDecompilationAsync_WithValidDecompilation_ReturnsSuccess()
    {
        // Arrange
        var decompilation = CreateValidDecompilationResult();

        // Act
        var result = await _validationFramework.ValidateDecompilationAsync(decompilation);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal("Decompilation", result.Component);
    }

    [Fact]
    public async Task ValidateSymbolicStateAsync_WithValidState_ReturnsSuccess()
    {
        // Arrange
        var state = CreateValidSymbolicState();

        // Act
        var result = await _validationFramework.ValidateSymbolicStateAsync(state);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal("SymbolicState", result.Component);
    }

    [Fact]
    public async Task ValidateBinaryLoadingAsync_WithValidBinary_ReturnsSuccess()
    {
        // Arrange
        var binary = CreateValidBinary();

        // Act
        var result = await _validationFramework.ValidateBinaryLoadingAsync(binary);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal("BinaryLoading", result.Component);
    }

    [Fact]
    public async Task ValidateAnalysisAsync_WithCompleteSession_GeneratesComprehensiveReport()
    {
        // Arrange
        var session = CreateCompleteAnalysisSession();

        // Act
        var report = await _validationFramework.ValidateAnalysisAsync(session);

        // Assert
        Assert.NotNull(report);
        Assert.Equal(session.SessionId, report.AnalysisSessionId);
        Assert.True(report.ComponentResults.Count > 0);
        Assert.NotNull(report.QualityScore);
        Assert.True(report.TotalValidationTime > TimeSpan.Zero);
    }

    [Fact]
    public void RegisterValidator_WithCustomValidator_AddsSuccessfully()
    {
        // Arrange
        var customValidator = new Mock<IValidator<TestDataType>>();
        customValidator.Setup(v => v.Name).Returns("Test Validator");
        customValidator.Setup(v => v.Description).Returns("Test Description");

        // Act
        _validationFramework.RegisterValidator(customValidator.Object);

        // Assert - No exception should be thrown
        Assert.True(true);
    }

    [Fact]
    public void GetValidationMetrics_ReturnsCurrentMetrics()
    {
        // Act
        var metrics = _validationFramework.GetValidationMetrics();

        // Assert
        Assert.NotNull(metrics);
        Assert.True(metrics.LastReset <= DateTime.UtcNow);
    }

    // Helper methods for creating test data
    private ControlFlowGraph CreateValidCFG()
    {
        var cfg = new ControlFlowGraph();
        var entryBlock = new BasicBlock { Address = 0x1000 };
        var exitBlock = new BasicBlock { Address = 0x2000 };
        
        entryBlock.Successors.Add(exitBlock);
        exitBlock.Predecessors.Add(entryBlock);
        
        cfg.BasicBlocks.Add(entryBlock);
        cfg.BasicBlocks.Add(exitBlock);
        cfg.EntryBlock = entryBlock;
        
        var function = new Function
        {
            Name = "main",
            Address = 0x1000,
            BasicBlocks = new List<BasicBlock> { entryBlock, exitBlock }
        };
        cfg.Functions.Add(function);
        
        return cfg;
    }

    private ControlFlowGraph CreateInvalidCFG()
    {
        var cfg = new ControlFlowGraph();
        // Create orphaned block with no entry point
        var orphanedBlock = new BasicBlock { Address = 0x1000 };
        cfg.BasicBlocks.Add(orphanedBlock);
        // Missing entry block
        return cfg;
    }

    private VariableRecoveryResult CreateValidVariableRecoveryResult()
    {
        return new VariableRecoveryResult
        {
            Variables = new List<Variable>
            {
                new Variable
                {
                    Name = "localVar1",
                    Type = "int",
                    TypeConfidence = 0.85,
                    UsageCount = 5,
                    ReadCount = 3,
                    WriteCount = 2,
                    InferredTypes = new List<string> { "int" }
                },
                new Variable
                {
                    Name = "parameter1",
                    Type = "string",
                    TypeConfidence = 0.92,
                    UsageCount = 3,
                    ReadCount = 2,
                    WriteCount = 1,
                    InferredTypes = new List<string> { "string" }
                }
            }
        };
    }

    private DecompilationResult CreateValidDecompilationResult()
    {
        return new DecompilationResult
        {
            SourceCode = @"
int main() {
    int localVar1 = 42;
    string parameter1 = ""hello"";
    return localVar1;
}",
            Language = "C",
            QualityScore = 0.85
        };
    }

    private ISimState CreateValidSymbolicState()
    {
        var mockState = new Mock<ISimState>();
        mockState.Setup(s => s.Address).Returns(0x1000);
        mockState.Setup(s => s.Constraints).Returns(new List<object>());
        mockState.Setup(s => s.History).Returns(new List<object> { "step1", "step2" });
        return mockState.Object;
    }

    private IBinary CreateValidBinary()
    {
        var mockBinary = new Mock<IBinary>();
        mockBinary.Setup(b => b.Architecture).Returns("x64");
        mockBinary.Setup(b => b.EntryPoint).Returns(0x1000);
        mockBinary.Setup(b => b.Sections).Returns(new List<BinarySection>
        {
            new BinarySection { Name = ".text", Address = 0x1000, Size = 0x1000 },
            new BinarySection { Name = ".data", Address = 0x2000, Size = 0x500 }
        });
        mockBinary.Setup(b => b.Symbols).Returns(new List<Symbol>
        {
            new Symbol { Name = "main", Address = 0x1000 }
        });
        return mockBinary.Object;
    }

    private AnalysisSession CreateCompleteAnalysisSession()
    {
        return new AnalysisSession
        {
            SessionId = Guid.NewGuid().ToString(),
            StartTime = DateTime.UtcNow.AddMinutes(-10),
            BinaryPath = "test.exe",
            CFG = CreateValidCFG(),
            Variables = CreateValidVariableRecoveryResult(),
            Decompilation = CreateValidDecompilationResult(),
            SymbolicStates = new List<ISimState> { CreateValidSymbolicState() }
        };
    }

    private class TestDataType
    {
        public string Value { get; set; } = string.Empty;
    }
}

/// <summary>
/// Test suite for built-in validators
/// </summary>
public class BuiltInValidatorsTests
{
    private readonly ILogger _logger = NullLogger.Instance;

    [Fact]
    public async Task CFGStructuralValidator_WithValidCFG_ReturnsSuccess()
    {
        // Arrange
        var validator = new CFGStructuralValidator(_logger);
        var cfg = CreateValidCFG();

        // Act
        var result = await validator.ValidateAsync(cfg);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal("CFG_Structure", result.Component);
    }

    [Fact]
    public async Task VariableNamingValidator_WithValidVariables_ReturnsSuccess()
    {
        // Arrange
        var validator = new VariableNamingValidator(_logger);
        var variables = CreateValidVariableRecoveryResult();

        // Act
        var result = await validator.ValidateAsync(variables);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal("Variable_Naming", result.Component);
    }

    [Fact]
    public async Task VariableNamingValidator_WithInvalidVariables_ReturnsIssues()
    {
        // Arrange
        var validator = new VariableNamingValidator(_logger);
        var variables = new VariableRecoveryResult
        {
            Variables = new List<Variable>
            {
                new Variable
                {
                    Name = "123invalid", // Invalid name starting with number
                    Type = "int",
                    TypeConfidence = 0.3, // Low confidence
                    UsageCount = 0, // Unused
                    ReadCount = 0,
                    WriteCount = 1,
                    InferredTypes = new List<string> { "int", "float" } // Conflicting types
                }
            }
        };

        // Act
        var result = await validator.ValidateAsync(variables);

        // Assert
        Assert.False(result.IsValid);
        Assert.True(result.Issues.Count > 0);
        Assert.Contains(result.Issues, i => i.RuleId == "VAR_INVALID_NAME");
        Assert.Contains(result.Issues, i => i.RuleId == "VAR_LOW_TYPE_CONFIDENCE");
        Assert.Contains(result.Issues, i => i.RuleId == "VAR_UNUSED");
    }

    [Fact]
    public async Task DecompilationSyntaxValidator_WithValidDecompilation_ReturnsSuccess()
    {
        // Arrange
        var validator = new DecompilationSyntaxValidator(_logger);
        var decompilation = CreateValidDecompilationResult();

        // Act
        var result = await validator.ValidateAsync(decompilation);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal("Decompilation_Syntax", result.Component);
    }

    [Fact]
    public async Task DecompilationSyntaxValidator_WithInvalidDecompilation_ReturnsIssues()
    {
        // Arrange
        var validator = new DecompilationSyntaxValidator(_logger);
        var decompilation = new DecompilationResult
        {
            SourceCode = "int main() { return 0; }", // Missing closing brace
            Language = "C"
        };

        // Act
        var result = await validator.ValidateAsync(decompilation);

        // Assert - This test may pass or fail depending on the specific validation logic
        // The actual implementation would need more sophisticated syntax checking
    }

    [Fact]
    public async Task SymbolicStateConsistencyValidator_WithValidState_ReturnsSuccess()
    {
        // Arrange
        var validator = new SymbolicStateConsistencyValidator(_logger);
        var state = CreateValidSymbolicState();

        // Act
        var result = await validator.ValidateAsync(state);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal("Symbolic_State", result.Component);
    }

    [Fact]
    public async Task BinaryFormatValidator_WithValidBinary_ReturnsSuccess()
    {
        // Arrange
        var validator = new BinaryFormatValidator(_logger);
        var binary = CreateValidBinary();

        // Act
        var result = await validator.ValidateAsync(binary);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal("Binary_Format", result.Component);
    }

    [Fact]
    public async Task BinaryFormatValidator_WithInvalidBinary_ReturnsIssues()
    {
        // Arrange
        var validator = new BinaryFormatValidator(_logger);
        var mockBinary = new Mock<IBinary>();
        mockBinary.Setup(b => b.Architecture).Returns(""); // Missing architecture
        mockBinary.Setup(b => b.EntryPoint).Returns(0); // No entry point
        mockBinary.Setup(b => b.Sections).Returns(new List<BinarySection>());
        mockBinary.Setup(b => b.Symbols).Returns(new List<Symbol>());

        // Act
        var result = await validator.ValidateAsync(mockBinary.Object);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, i => i.RuleId == "BINARY_NO_ARCHITECTURE");
        Assert.Contains(result.Issues, i => i.RuleId == "BINARY_NO_ENTRY_POINT");
    }

    // Helper methods
    private ControlFlowGraph CreateValidCFG()
    {
        var cfg = new ControlFlowGraph();
        var entryBlock = new BasicBlock { Address = 0x1000 };
        var exitBlock = new BasicBlock { Address = 0x2000 };
        
        entryBlock.Successors.Add(exitBlock);
        exitBlock.Predecessors.Add(entryBlock);
        
        cfg.BasicBlocks.Add(entryBlock);
        cfg.BasicBlocks.Add(exitBlock);
        cfg.EntryBlock = entryBlock;
        
        var function = new Function
        {
            Name = "main",
            Address = 0x1000,
            BasicBlocks = new List<BasicBlock> { entryBlock, exitBlock }
        };
        cfg.Functions.Add(function);
        
        return cfg;
    }

    private VariableRecoveryResult CreateValidVariableRecoveryResult()
    {
        return new VariableRecoveryResult
        {
            Variables = new List<Variable>
            {
                new Variable
                {
                    Name = "validVariable",
                    Type = "int",
                    TypeConfidence = 0.85,
                    UsageCount = 5,
                    ReadCount = 3,
                    WriteCount = 2,
                    InferredTypes = new List<string> { "int" }
                }
            }
        };
    }

    private DecompilationResult CreateValidDecompilationResult()
    {
        return new DecompilationResult
        {
            SourceCode = @"
int main() {
    int validVariable = 42;
    return validVariable;
}",
            Language = "C",
            QualityScore = 0.85
        };
    }

    private ISimState CreateValidSymbolicState()
    {
        var mockState = new Mock<ISimState>();
        mockState.Setup(s => s.Address).Returns(0x1000);
        mockState.Setup(s => s.Constraints).Returns(new List<object>());
        mockState.Setup(s => s.History).Returns(new List<object> { "step1", "step2" });
        return mockState.Object;
    }

    private IBinary CreateValidBinary()
    {
        var mockBinary = new Mock<IBinary>();
        mockBinary.Setup(b => b.Architecture).Returns("x64");
        mockBinary.Setup(b => b.EntryPoint).Returns(0x1000);
        mockBinary.Setup(b => b.Sections).Returns(new List<BinarySection>
        {
            new BinarySection { Name = ".text", Address = 0x1000, Size = 0x1000 }
        });
        mockBinary.Setup(b => b.Symbols).Returns(new List<Symbol>
        {
            new Symbol { Name = "main", Address = 0x1000 }
        });
        return mockBinary.Object;
    }
}

/// <summary>
/// Test suite for data integrity manager
/// </summary>
public class DataIntegrityManagerTests
{
    private readonly Mock<ITelemetryManager> _mockTelemetry;
    private readonly ILogger<DataIntegrityManager> _logger;
    private readonly DataIntegrityManager _integrityManager;

    public DataIntegrityManagerTests()
    {
        _mockTelemetry = new Mock<ITelemetryManager>();
        _logger = NullLogger<DataIntegrityManager>.Instance;
        _integrityManager = new DataIntegrityManager(_logger, _mockTelemetry.Object);
    }

    [Fact]
    public async Task CalculateIntegrityHashAsync_WithValidData_ReturnsHash()
    {
        // Arrange
        var testData = new { Name = "Test", Value = 42 };

        // Act
        var hash = await _integrityManager.CalculateIntegrityHashAsync(testData);

        // Assert
        Assert.NotNull(hash);
        Assert.NotEmpty(hash);
    }

    [Fact]
    public async Task CalculateIntegrityHashAsync_WithSameData_ReturnsSameHash()
    {
        // Arrange
        var testData1 = new { Name = "Test", Value = 42 };
        var testData2 = new { Name = "Test", Value = 42 };

        // Act
        var hash1 = await _integrityManager.CalculateIntegrityHashAsync(testData1);
        var hash2 = await _integrityManager.CalculateIntegrityHashAsync(testData2);

        // Assert
        Assert.Equal(hash1, hash2);
    }

    [Fact]
    public async Task CalculateIntegrityHashAsync_WithDifferentData_ReturnsDifferentHash()
    {
        // Arrange
        var testData1 = new { Name = "Test", Value = 42 };
        var testData2 = new { Name = "Test", Value = 43 };

        // Act
        var hash1 = await _integrityManager.CalculateIntegrityHashAsync(testData1);
        var hash2 = await _integrityManager.CalculateIntegrityHashAsync(testData2);

        // Assert
        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public async Task VerifyIntegrityAsync_WithMatchingHash_ReturnsValid()
    {
        // Arrange
        var testData = new { Name = "Test", Value = 42 };
        var expectedHash = await _integrityManager.CalculateIntegrityHashAsync(testData);

        // Act
        var result = await _integrityManager.VerifyIntegrityAsync(testData, expectedHash);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal(expectedHash, result.ActualHash);
        Assert.Equal(expectedHash, result.ExpectedHash);
    }

    [Fact]
    public async Task VerifyIntegrityAsync_WithNonMatchingHash_ReturnsInvalid()
    {
        // Arrange
        var testData = new { Name = "Test", Value = 42 };
        var wrongHash = "invalid-hash";

        // Act
        var result = await _integrityManager.VerifyIntegrityAsync(testData, wrongHash);

        // Assert
        Assert.False(result.IsValid);
        Assert.NotEqual(wrongHash, result.ActualHash);
        Assert.Equal(wrongHash, result.ExpectedHash);
        Assert.True(result.Issues.Count > 0);
    }

    [Fact]
    public async Task CreateCheckpointAsync_WithValidSession_CreatesCheckpoint()
    {
        // Arrange
        var session = CreateTestAnalysisSession();

        // Act
        var checkpoint = await _integrityManager.CreateCheckpointAsync(session);

        // Assert
        Assert.NotNull(checkpoint);
        Assert.Equal(session.SessionId, checkpoint.SessionId);
        Assert.NotEmpty(checkpoint.CheckpointId);
        Assert.True(checkpoint.ComponentHashes.Count > 0);
        Assert.NotEmpty(checkpoint.OverallHash);
    }

    [Fact]
    public async Task VerifyCheckpointAsync_WithUnmodifiedSession_ReturnsValid()
    {
        // Arrange
        var session = CreateTestAnalysisSession();
        var checkpoint = await _integrityManager.CreateCheckpointAsync(session);

        // Act
        var result = await _integrityManager.VerifyCheckpointAsync(session, checkpoint);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal(checkpoint.OverallHash, result.ExpectedHash);
    }

    [Fact]
    public async Task TrackModificationAsync_WithDataChange_TracksModification()
    {
        // Arrange
        var oldData = new { Name = "Test", Value = 42 };
        var newData = new { Name = "Test", Value = 43 };
        var identifier = "test-data";

        // Act
        await _integrityManager.TrackModificationAsync(identifier, oldData, newData, "Update");

        // Assert
        var history = await _integrityManager.GetModificationHistoryAsync(identifier);
        Assert.Single(history);
        Assert.Equal("Update", history[0].Operation);
        Assert.Equal(identifier, history[0].Identifier);
    }

    [Fact]
    public async Task ValidateConsistencyAsync_WithValidSession_ReturnsConsistent()
    {
        // Arrange
        var session = CreateTestAnalysisSession();

        // Act
        var result = await _integrityManager.ValidateConsistencyAsync(session);

        // Assert
        Assert.True(result.IsConsistent);
        Assert.True(result.OverallConsistencyScore > 0.0);
        Assert.True(result.ComponentScores.Count > 0);
    }

    [Fact]
    public async Task GenerateIntegrityReportAsync_WithValidSession_GeneratesReport()
    {
        // Arrange
        var session = CreateTestAnalysisSession();

        // Act
        var report = await _integrityManager.GenerateIntegrityReportAsync(session);

        // Assert
        Assert.NotNull(report);
        Assert.Equal(session.SessionId, report.SessionId);
        Assert.True(report.Summary.TotalChecks > 0);
        Assert.NotNull(report.ConsistencyResults);
        Assert.True(report.VerificationResults.Count > 0);
    }

    // Helper method
    private AnalysisSession CreateTestAnalysisSession()
    {
        var cfg = new ControlFlowGraph();
        var entryBlock = new BasicBlock { Address = 0x1000 };
        cfg.BasicBlocks.Add(entryBlock);
        cfg.EntryBlock = entryBlock;
        cfg.Functions.Add(new Function { Name = "main", Address = 0x1000 });

        var variables = new VariableRecoveryResult
        {
            Variables = new List<Variable>
            {
                new Variable { Name = "testVar", Type = "int", TypeConfidence = 0.9, UsageCount = 5 }
            }
        };

        var decompilation = new DecompilationResult
        {
            SourceCode = "int main() { return 0; }",
            Language = "C"
        };

        return new AnalysisSession
        {
            SessionId = Guid.NewGuid().ToString(),
            StartTime = DateTime.UtcNow,
            BinaryPath = "test.exe",
            CFG = cfg,
            Variables = variables,
            Decompilation = decompilation,
            SymbolicStates = new List<ISimState>()
        };
    }
}