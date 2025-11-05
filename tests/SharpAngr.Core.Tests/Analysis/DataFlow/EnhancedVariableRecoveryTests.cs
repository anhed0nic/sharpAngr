using System.Numerics;
using SharpAngr.Core.Analysis.DataFlow;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.Decompilation;
using SharpAngr.Core.Common;
using Xunit;

namespace SharpAngr.Core.Tests.Analysis.DataFlow;

public class EnhancedVariableRecoveryTests
{
    [Fact]
    public void EnhancedVariableInfo_Constructor_ShouldInitializeCorrectly()
    {
        // Arrange
        var function = new Function(0x1000, "test_function");
        var stackVar = new StackVariable("var1", -8, function, 4);
        
        // Act
        var info = new EnhancedVariableInfo(stackVar);
        
        // Assert
        Assert.Equal(stackVar, info.BaseVariable);
        Assert.NotNull(info.EnhancedType);
        Assert.Equal(BaseType.Unknown, info.EnhancedType.BaseType);
        Assert.Equal(0.0, info.TypeConfidence);
        Assert.Equal(stackVar.Name, info.SemanticName);
        Assert.False(info.IsLikelyParameter);
        Assert.False(info.IsLikelyReturnValue);
        Assert.NotNull(info.Relationships);
        Assert.Empty(info.Relationships);
        Assert.NotNull(info.OptimizationHints);
        Assert.Empty(info.OptimizationHints);
    }
    
    [Fact]
    public void TypeInferenceEngine_CalculateConfidence_WithMatchingSize_ShouldReturnHigherConfidence()
    {
        // Arrange
        var engine = new TypeInferenceEngine();
        var function = new Function(0x1000, "test_function");
        var variable = new StackVariable("test", -8, function, 4);
        var type = new EnhancedType(BaseType.Integer, 4, true, "int32_t"); // Matching size
        
        // Act
        var confidence = engine.CalculateConfidence(type, variable);
        
        // Assert
        Assert.True(confidence > 0.3); // Should have some confidence due to size match
        Assert.True(confidence <= 1.0);
    }
    
    [Fact]
    public void TypeInferenceEngine_CalculateConfidence_WithMismatchedSize_ShouldReturnLowerConfidence()
    {
        // Arrange
        var engine = new TypeInferenceEngine();
        var function = new Function(0x1000, "test_function");
        var variable = new StackVariable("test", -8, function, 4);
        var type = new EnhancedType(BaseType.Integer, 8, true, "int64_t"); // Mismatched size
        
        // Act
        var confidence = engine.CalculateConfidence(type, variable);
        
        // Assert
        Assert.True(confidence < 0.8); // Should have lower confidence due to size mismatch
        Assert.True(confidence >= 0.0);
    }
    
    [Fact]
    public void EnhancedType_Constructor_ShouldSetProperties()
    {
        // Arrange & Act
        var type = new EnhancedType(BaseType.Float, 8, false, "double");
        
        // Assert
        Assert.Equal(BaseType.Float, type.BaseType);
        Assert.Equal(8, type.SizeInBytes);
        Assert.False(type.IsSigned);
        Assert.Equal("double", type.TypeName);
        Assert.NotNull(type.Modifiers);
        Assert.Empty(type.Modifiers);
    }
    
    [Fact]
    public void VariableLifetime_Constructor_ShouldCalculateDuration()
    {
        // Arrange & Act
        var lifetime = new VariableLifetime(new BigInteger(0x1000), new BigInteger(0x1100));
        
        // Assert
        Assert.Equal(new BigInteger(0x1000), lifetime.StartAddress);
        Assert.Equal(new BigInteger(0x1100), lifetime.EndAddress);
        Assert.Equal(new BigInteger(0x100), lifetime.Duration);
    }
    
    [Fact]
    public void VariableLifetime_WithSameStartAndEnd_ShouldReturnZeroDuration()
    {
        // Arrange & Act
        var lifetime = new VariableLifetime(new BigInteger(0x1000), new BigInteger(0x1000));
        
        // Assert
        Assert.Equal(BigInteger.Zero, lifetime.Duration);
    }
    
    [Fact]
    public void TypeInferenceResult_DefaultConstructor_ShouldInitializeCollections()
    {
        // Arrange & Act
        var result = new TypeInferenceResult();
        
        // Assert
        Assert.NotNull(result.TypeAssignments);
        Assert.Empty(result.TypeAssignments);
        Assert.Equal(0.0, result.Confidence);
        Assert.NotNull(result.Warnings);
        Assert.Empty(result.Warnings);
    }
    
    [Fact]
    public void DetailedTypeInference_Constructor_ShouldInitializeCorrectly()
    {
        // Arrange
        var function = new Function(0x1000, "test_function");
        var variable = new StackVariable("test", -8, function, 4);
        
        // Act
        var inference = new DetailedTypeInference(variable);
        
        // Assert
        Assert.Equal(variable, inference.Variable);
        Assert.NotNull(inference.Evidence);
        Assert.Empty(inference.Evidence);
        Assert.NotNull(inference.PatternMatches);
        Assert.Empty(inference.PatternMatches);
        Assert.NotNull(inference.ApiSignatures);
        Assert.Empty(inference.ApiSignatures);
        Assert.NotNull(inference.InferredType);
        Assert.Equal(BaseType.Unknown, inference.InferredType.Type.BaseType);
        Assert.Equal(0.0, inference.Confidence);
    }
    
    [Fact]
    public void TypeEvidence_Constructor_ShouldSetProperties()
    {
        // Arrange & Act
        var evidence = new TypeEvidence(EvidenceType.IntegerArithmetic, "add", 0.8);
        
        // Assert
        Assert.Equal(EvidenceType.IntegerArithmetic, evidence.Type);
        Assert.Equal("add", evidence.Value);
        Assert.Equal(0.8, evidence.Confidence);
    }
    
    [Fact]
    public void InferredType_Constructor_ShouldSetProperties()
    {
        // Arrange
        var enhancedType = new EnhancedType(BaseType.Integer, 4, true, "int32_t");
        
        // Act
        var inferredType = new InferredType(enhancedType, 0.9);
        
        // Assert
        Assert.Equal(enhancedType, inferredType.Type);
        Assert.Equal(0.9, inferredType.Confidence);
    }
}