using SharpAngr.Core;
using SharpAngr.Core.Execution;
using Microsoft.Extensions.Logging;
using Xunit;

namespace SharpAngr.Core.Tests;

/// <summary>
/// Integration tests for the complete SharpAngr system
/// </summary>
public class IntegrationTests
{
    private readonly ILogger<SharpAngr> _logger;

    public IntegrationTests()
    {
        var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
        _logger = loggerFactory.CreateLogger<SharpAngr>();
    }

    [Fact]
    public void SharpAngr_CreateInstance_Succeeds()
    {
        // Arrange & Act
        var sharpAngr = new SharpAngr(_logger);
        
        // Assert
        Assert.NotNull(sharpAngr);
    }

    [Fact]
    public void SharpAngr_CreateState_WithoutBinary_ThrowsException()
    {
        // Arrange
        var sharpAngr = new SharpAngr(_logger);
        
        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => sharpAngr.CreateEntryState());
        Assert.Throws<InvalidOperationException>(() => sharpAngr.CreateState(0x1000));
    }

    [Fact]
    public void ExplorationStrategy_AllValues_CreateValidExplorers()
    {
        // Arrange
        var sharpAngr = new SharpAngr(_logger);
        
        // Act & Assert - Test that all exploration strategies can be created
        var strategies = new[]
        {
            ExplorationStrategy.DepthFirst,
            ExplorationStrategy.BreadthFirst,
            ExplorationStrategy.Priority
        };

        foreach (var strategy in strategies)
        {
            // This should not throw
            var explorer = sharpAngr.GetType()
                .GetMethod("CreatePathExplorer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.Invoke(sharpAngr, new object[] { strategy });
            
            Assert.NotNull(explorer);
        }
    }

    [Fact]
    public void AnalysisOptions_DefaultValues_AreCorrect()
    {
        // Arrange & Act
        var options = new AnalysisOptions();
        
        // Assert
        Assert.Null(options.InitialStackPointer);
        Assert.True(options.InitializeMemoryFromBinary);
        Assert.Equal(1000, options.MaxConstraints);
        Assert.False(options.VerboseLogging);
    }

    [Fact]
    public void AnalysisOptions_SetValues_AreCorrect()
    {
        // Arrange & Act
        var options = new AnalysisOptions
        {
            InitialStackPointer = 0x7FFF_0000,
            InitializeMemoryFromBinary = false,
            MaxConstraints = 500,
            VerboseLogging = true
        };
        
        // Assert
        Assert.Equal(0x7FFF_0000UL, options.InitialStackPointer);
        Assert.False(options.InitializeMemoryFromBinary);
        Assert.Equal(500, options.MaxConstraints);
        Assert.True(options.VerboseLogging);
    }

    [Fact]
    public void SharpAngr_GetFunctions_WithoutBinary_ReturnsEmpty()
    {
        // Arrange
        var sharpAngr = new SharpAngr(_logger);
        
        // Act
        var functions = sharpAngr.GetFunctions().ToList();
        
        // Assert
        Assert.Empty(functions);
    }

    [Fact]
    public void SharpAngr_GetFunction_WithoutBinary_ReturnsNull()
    {
        // Arrange
        var sharpAngr = new SharpAngr(_logger);
        
        // Act
        var function = sharpAngr.GetFunction("main");
        
        // Assert
        Assert.Null(function);
    }

    [Fact]
    public void SharpAngr_GetFunctionAt_WithoutBinary_ReturnsNull()
    {
        // Arrange
        var sharpAngr = new SharpAngr(_logger);
        
        // Act
        var function = sharpAngr.GetFunctionAt(0x1000);
        
        // Assert
        Assert.Null(function);
    }

    // TODO: Add tests with actual binaries when we have test data available
    // These would test:
    // - Loading PE files
    // - Creating states from entry points
    // - Basic symbolic execution
    // - Path exploration
    // - Finding paths to specific addresses
}