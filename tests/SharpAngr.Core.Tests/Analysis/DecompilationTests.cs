using System.Numerics;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.DataFlow;
using SharpAngr.Core.Analysis.Decompilation;
using SharpAngr.Core.Loading;
using SharpAngr.Core.Common;
using SharpAngr.Core;
using Microsoft.Extensions.Logging;
using Xunit;

namespace SharpAngr.Core.Tests.Analysis;

public class DecompilationTests
{
    [Fact]
    public void StructuralAnalysis_BasicFunction_DetectsStructures()
    {
        // Arrange
        var project = CreateMockProject();
        var cfg = new CFGFast(project);
        cfg.Analyze(new[] { new BigInteger(0x1000) });
        
        var structuralAnalysis = new StructuralAnalysis(cfg);
        
        // Act
        structuralAnalysis.Analyze();
        
        // Assert
        Assert.NotEmpty(structuralAnalysis.FunctionStructures);
        
        var function = cfg.Functions.Values.FirstOrDefault();
        if (function != null)
        {
            var structure = structuralAnalysis.FunctionStructures.GetValueOrDefault(function);
            Assert.NotNull(structure);
            Assert.NotNull(structure.RootStructure);
        }
    }
    
    [Fact]
    public void StructuralAnalysis_LoopDetection_IdentifiesLoops()
    {
        // Arrange
        var project = CreateMockProjectWithLoop();
        var cfg = new CFGFast(project);
        cfg.Analyze(new[] { new BigInteger(0x1000) });
        
        var structuralAnalysis = new StructuralAnalysis(cfg);
        
        // Act
        structuralAnalysis.Analyze();
        
        // Assert
        var patterns = structuralAnalysis.DetectedPatterns;
        Assert.Contains(patterns, p => p.Type == ControlFlowPatternType.Loop);
    }
    
    [Fact]
    public void StructuralAnalysis_ConditionalDetection_IdentifiesConditionals()
    {
        // Arrange
        var project = CreateMockProjectWithConditional();
        var cfg = new CFGFast(project);
        cfg.Analyze(new[] { new BigInteger(0x1000) });
        
        var structuralAnalysis = new StructuralAnalysis(cfg);
        
        // Act
        structuralAnalysis.Analyze();
        
        // Assert
        var patterns = structuralAnalysis.DetectedPatterns;
        Assert.Contains(patterns, p => p.Type == ControlFlowPatternType.Conditional);
    }
    
    [Fact]
    public void Decompiler_BasicFunction_GeneratesCode()
    {
        // Arrange
        var project = CreateMockProject();
        var cfg = new CFGFast(project);
        cfg.Analyze(new[] { new BigInteger(0x1000) });
        
        var structuralAnalysis = new StructuralAnalysis(cfg);
        structuralAnalysis.Analyze();
        
        var ddg = new DataDependencyGraph(cfg);
        ddg.Analyze();
        
        var variableRecovery = new VariableRecovery(cfg, ddg);
        variableRecovery.Analyze();
        
        var decompiler = new Decompiler(cfg, structuralAnalysis, variableRecovery);
        
        // Act
        decompiler.DecompileAll();
        
        // Assert
        Assert.NotEmpty(decompiler.DecompiledFunctions);
        
        var function = cfg.Functions.Values.FirstOrDefault();
        if (function != null)
        {
            var decompiled = decompiler.DecompiledFunctions.GetValueOrDefault(function);
            Assert.NotNull(decompiled);
            Assert.NotEmpty(decompiled.SourceCode);
        }
    }
    
    [Fact]
    public void Decompiler_BasicBlock_GeneratesPseudocode()
    {
        // Arrange
        var project = CreateMockProject();
        var cfg = new CFGFast(project);
        cfg.Analyze(new[] { new BigInteger(0x1000) });
        
        var structuralAnalysis = new StructuralAnalysis(cfg);
        var ddg = new DataDependencyGraph(cfg);
        var variableRecovery = new VariableRecovery(cfg, ddg);
        
        var decompiler = new Decompiler(cfg, structuralAnalysis, variableRecovery);
        
        var block = cfg.BasicBlocks.Values.FirstOrDefault();
        
        // Act
        var pseudocode = block != null ? decompiler.DecompileBasicBlock(block) : string.Empty;
        
        // Assert
        Assert.NotEmpty(pseudocode);
    }
    
    [Fact]
    public void CodeGenerationVisitor_Assignment_GeneratesCorrectCode()
    {
        // Arrange
        var context = new DecompilationContext(null, null, null, new DecompilerOptions());
        var visitor = new CodeGenerationVisitor(context);
        
        var assignment = new AssignmentStatement("var1", "42");
        
        // Act
        visitor.AddStatement(assignment);
        var code = visitor.GetGeneratedCode();
        
        // Assert
        Assert.Contains("var1 = 42;", code);
    }
    
    [Fact]
    public void InstructionConverter_MovInstruction_GeneratesAssignment()
    {
        // Arrange
        var context = new DecompilationContext(null, null, null, new DecompilerOptions());
        var converter = new InstructionConverter(context);
        
        var instruction = new Instruction(
            new BigInteger(0x1000),
            3,
            new byte[] { 0x48, 0x89, 0xD8 },
            "mov",
            new[] { "rax", "rbx" }
        );
        
        // Act
        var statement = converter.Convert(instruction);
        
        // Assert
        Assert.NotNull(statement);
        Assert.IsType<AssignmentStatement>(statement);
        
        var assignment = (AssignmentStatement)statement;
        Assert.Equal("rax", assignment.Target);
        Assert.Equal("rbx", assignment.Value);
    }
    
    [Fact]
    public void InstructionConverter_ArithmeticInstruction_GeneratesArithmetic()
    {
        // Arrange
        var context = new DecompilationContext(null, null, null, new DecompilerOptions());
        var converter = new InstructionConverter(context);
        
        var instruction = new Instruction(
            new BigInteger(0x1000),
            3,
            new byte[] { 0x48, 0x01, 0xD8 },
            "add",
            new[] { "rax", "rbx" }
        );
        
        // Act
        var statement = converter.Convert(instruction);
        
        // Assert
        Assert.NotNull(statement);
        Assert.IsType<AssignmentStatement>(statement);
        
        var assignment = (AssignmentStatement)statement;
        Assert.Equal("rax", assignment.Target);
        Assert.Contains("+", assignment.Value);
    }
    
    [Fact]
    public void StructureVisitor_BasicBlock_ProcessesInstructions()
    {
        // Arrange
        var block = CreateMockBasicBlock();
        var context = new DecompilationContext(null, null, null, new DecompilerOptions());
        var visitor = new CodeGenerationVisitor(context);
        var blockNode = new BasicBlockNode(block);
        
        // Act
        visitor.VisitBasicBlock(blockNode);
        var code = visitor.GetGeneratedCode();
        
        // Assert
        Assert.NotEmpty(code);
        Assert.NotEmpty(visitor.Statements);
    }
    
    [Fact]
    public void DecompiledVariable_Initialization_SetsCorrectProperties()
    {
        // Arrange & Act
        var variable = new DecompiledVariable("test_var", "int32_t", VariableScope.Local, "rsp+8");
        
        // Assert
        Assert.Equal("test_var", variable.Name);
        Assert.Equal("int32_t", variable.Type);
        Assert.Equal(VariableScope.Local, variable.Scope);
        Assert.Equal("rsp+8", variable.OriginalReference);
    }
    
    [Fact]
    public void DecompilerOptions_DefaultValues_AreCorrect()
    {
        // Arrange & Act
        var options = new DecompilerOptions();
        
        // Assert
        Assert.True(options.GenerateComments);
        Assert.False(options.UseOriginalNames);
        Assert.True(options.OptimizeExpressions);
        Assert.Equal(10000, options.MaxFunctionSize);
    }
    
    private static Project CreateMockProject()
    {
        return new Project();
    }
    
    private static Project CreateMockProjectWithLoop()
    {
        // Create a project with a simple loop structure
        // This would need actual binary data with loop instructions
        return new Project();
    }
    
    private static Project CreateMockProjectWithConditional()
    {
        // Create a project with conditional structure
        // This would need actual binary data with conditional instructions
        return new Project();
    }
    
    private static BasicBlock CreateMockBasicBlock()
    {
        var block = new BasicBlock(new BigInteger(0x1000));
        
        // Add some mock instructions
        var mov = new Instruction(
            new BigInteger(0x1000),
            3,
            new byte[] { 0x48, 0x89, 0xD8 },
            "mov",
            new[] { "rax", "rbx" }
        );
        
        var add = new Instruction(
            new BigInteger(0x1003),
            3,
            new byte[] { 0x48, 0x01, 0xC8 },
            "add",
            new[] { "rax", "rcx" }
        );
        
        block.AddInstruction(mov);
        block.AddInstruction(add);
        
        return block;
    }
}

public class StructuralAnalysisUnitTests
{
    [Fact]
    public void LoopStructure_Construction_SetsCorrectProperties()
    {
        // Arrange
        var header = new BasicBlock(new BigInteger(0x1000));
        var tail = new BasicBlock(new BigInteger(0x2000));
        var blocks = new HashSet<BasicBlock> { header, tail };
        
        // Act
        var loop = new LoopStructure(header, tail, blocks);
        
        // Assert
        Assert.Equal(header, loop.Header);
        Assert.Equal(tail, loop.Tail);
        Assert.Equal(blocks, loop.Blocks);
        Assert.Equal(LoopType.Unknown, loop.LoopType);
    }
    
    [Fact]
    public void ConditionalStructure_Construction_SetsCorrectProperties()
    {
        // Arrange
        var condition = new BasicBlock(new BigInteger(0x1000));
        var thenBlock = new BasicBlock(new BigInteger(0x2000));
        var elseBlock = new BasicBlock(new BigInteger(0x3000));
        
        // Act
        var conditional = new ConditionalStructure(condition, thenBlock, elseBlock);
        
        // Assert
        Assert.Equal(condition, conditional.ConditionBlock);
        Assert.Equal(thenBlock, conditional.ThenBlock);
        Assert.Equal(elseBlock, conditional.ElseBlock);
    }
    
    [Fact]
    public void ControlFlowPattern_Construction_SetsCorrectProperties()
    {
        // Arrange
        var rootBlock = new BasicBlock(new BigInteger(0x1000));
        var blocks = new List<BasicBlock> { rootBlock };
        
        // Act
        var pattern = new ControlFlowPattern(ControlFlowPatternType.Loop, rootBlock, blocks);
        
        // Assert
        Assert.Equal(ControlFlowPatternType.Loop, pattern.Type);
        Assert.Equal(rootBlock, pattern.RootBlock);
        Assert.Equal(blocks, pattern.Blocks);
    }
    
    [Fact]
    public void BasicBlockNode_AcceptVisitor_CallsCorrectMethod()
    {
        // Arrange
        var block = new BasicBlock(new BigInteger(0x1000));
        var node = new BasicBlockNode(block);
        var visitor = new TestStructureVisitor();
        
        // Act
        node.Accept(visitor);
        
        // Assert
        Assert.True(visitor.BasicBlockVisited);
    }
    
    [Fact]
    public void SequenceNode_AcceptVisitor_CallsCorrectMethod()
    {
        // Arrange
        var children = new List<StructureNode>();
        var node = new SequenceNode(children);
        var visitor = new TestStructureVisitor();
        
        // Act
        node.Accept(visitor);
        
        // Assert
        Assert.True(visitor.SequenceVisited);
    }
    
    private class TestStructureVisitor : IStructureVisitor
    {
        public bool BasicBlockVisited { get; private set; }
        public bool SequenceVisited { get; private set; }
        public bool LoopVisited { get; private set; }
        public bool ConditionalVisited { get; private set; }
        
        public void VisitBasicBlock(BasicBlockNode node)
        {
            BasicBlockVisited = true;
        }
        
        public void VisitSequence(SequenceNode node)
        {
            SequenceVisited = true;
        }
        
        public void VisitLoop(LoopNode node)
        {
            LoopVisited = true;
        }
        
        public void VisitConditional(ConditionalNode node)
        {
            ConditionalVisited = true;
        }
    }
}