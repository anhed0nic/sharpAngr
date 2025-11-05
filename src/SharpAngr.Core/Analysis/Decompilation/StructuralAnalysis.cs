using System.Numerics;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.DataFlow;
using SharpAngr.Core.Common;

namespace SharpAngr.Core.Analysis.Decompilation;

/// <summary>
/// Structural analysis for code structure recovery in decompilation.
/// Identifies high-level control flow patterns like loops, conditionals, and sequences.
/// </summary>
public class StructuralAnalysis
{
    private readonly CFGFast _cfg;
    private readonly Dictionary<BasicBlock, StructureNode> _blockStructures;
    private readonly Dictionary<Function, FunctionStructure> _functionStructures;
    private readonly List<ControlFlowPattern> _detectedPatterns;
    
    public StructuralAnalysis(CFGFast cfg)
    {
        _cfg = cfg;
        _blockStructures = new Dictionary<BasicBlock, StructureNode>();
        _functionStructures = new Dictionary<Function, FunctionStructure>();
        _detectedPatterns = new List<ControlFlowPattern>();
    }
    
    /// <summary>
    /// Get the structural analysis results for all functions
    /// </summary>
    public IReadOnlyDictionary<Function, FunctionStructure> FunctionStructures => _functionStructures;
    
    /// <summary>
    /// Get detected control flow patterns
    /// </summary>
    public IReadOnlyList<ControlFlowPattern> DetectedPatterns => _detectedPatterns;
    
    /// <summary>
    /// Get the structure node for a specific basic block
    /// </summary>
    public StructureNode? GetStructureNode(BasicBlock block)
    {
        return _blockStructures.GetValueOrDefault(block);
    }
    
    /// <summary>
    /// Perform structural analysis on all functions
    /// </summary>
    public void Analyze()
    {
        foreach (var function in _cfg.Functions.Values)
        {
            AnalyzeFunction(function);
        }
        
        // Post-analysis optimization and pattern refinement
        RefinePatterns();
    }
    
    /// <summary>
    /// Analyze a single function for structural patterns
    /// </summary>
    public void AnalyzeFunction(Function function)
    {
        if (function.EntryBlock == null)
            return;
            
        var structure = new FunctionStructure(function);
        _functionStructures[function] = structure;
        
        // Build dominator tree for structural analysis
        var dominators = BuildDominatorTree(function);
        
        // Identify natural loops
        var loops = IdentifyNaturalLoops(function, dominators);
        structure.Loops.AddRange(loops);
        
        // Identify conditional structures
        var conditionals = IdentifyConditionals(function, dominators);
        structure.Conditionals.AddRange(conditionals);
        
        // Build hierarchical structure tree
        var rootStructure = BuildStructureTree(function, dominators, loops, conditionals);
        structure.RootStructure = rootStructure;
        
        // Record all detected patterns
        foreach (var loop in loops)
        {
            _detectedPatterns.Add(new ControlFlowPattern(
                ControlFlowPatternType.Loop, 
                loop.Header, 
                loop.Blocks.ToList()));
        }
        
        foreach (var conditional in conditionals)
        {
            _detectedPatterns.Add(new ControlFlowPattern(
                ControlFlowPatternType.Conditional, 
                conditional.ConditionBlock, 
                new List<BasicBlock> { conditional.ThenBlock, conditional.ElseBlock }.Where(b => b != null).ToList()!));
        }
    }
    
    private DominatorTree BuildDominatorTree(Function function)
    {
        if (function.EntryBlock == null)
            return new DominatorTree(new Dictionary<BasicBlock, BasicBlock>(), new Dictionary<BasicBlock, HashSet<BasicBlock>>());
            
        var dominators = new Dictionary<BasicBlock, BasicBlock>();
        var dominanceFrontier = new Dictionary<BasicBlock, HashSet<BasicBlock>>();
        var blocks = function.BasicBlocks.ToList();
        
        // Initialize dominator computation
        foreach (var block in blocks)
        {
            dominanceFrontier[block] = new HashSet<BasicBlock>();
        }
        
        // Compute immediate dominators using iterative algorithm
        var changed = true;
        var immediateDOM = new Dictionary<BasicBlock, BasicBlock?>();
        
        // Entry block dominates itself
        immediateDOM[function.EntryBlock] = function.EntryBlock;
        
        // Initialize other blocks to undefined
        foreach (var block in blocks)
        {
            if (block != function.EntryBlock)
                immediateDOM[block] = null;
        }
        
        while (changed)
        {
            changed = false;
            
            foreach (var block in blocks)
            {
                if (block == function.EntryBlock)
                    continue;
                    
                BasicBlock? newIDom = null;
                
                // Find first processed predecessor
                foreach (var pred in block.Predecessors)
                {
                    if (immediateDOM[pred] != null)
                    {
                        newIDom = pred;
                        break;
                    }
                }
                
                if (newIDom != null)
                {
                    // Intersect with other processed predecessors
                    foreach (var pred in block.Predecessors)
                    {
                        if (pred != newIDom && immediateDOM[pred] != null)
                        {
                            newIDom = FindCommonDominator(newIDom, pred, immediateDOM);
                        }
                    }
                }
                
                if (immediateDOM[block] != newIDom)
                {
                    immediateDOM[block] = newIDom;
                    changed = true;
                }
            }
        }
        
        // Build dominator relationships
        foreach (var kvp in immediateDOM)
        {
            if (kvp.Value != null && kvp.Key != kvp.Value)
            {
                dominators[kvp.Key] = kvp.Value;
            }
        }
        
        return new DominatorTree(dominators, dominanceFrontier);
    }
    
    private BasicBlock? FindCommonDominator(BasicBlock block1, BasicBlock block2, 
        Dictionary<BasicBlock, BasicBlock?> immediateDOM)
    {
        var path1 = GetDominatorPath(block1, immediateDOM);
        var path2 = GetDominatorPath(block2, immediateDOM);
        
        // Find intersection of paths
        var common = path1.Intersect(path2).FirstOrDefault();
        return common;
    }
    
    private List<BasicBlock> GetDominatorPath(BasicBlock block, Dictionary<BasicBlock, BasicBlock?> immediateDOM)
    {
        var path = new List<BasicBlock>();
        var current = block;
        
        while (current != null && !path.Contains(current))
        {
            path.Add(current);
            current = immediateDOM.GetValueOrDefault(current);
        }
        
        return path;
    }
    
    private List<LoopStructure> IdentifyNaturalLoops(Function function, DominatorTree dominators)
    {
        var loops = new List<LoopStructure>();
        var backEdges = new List<(BasicBlock from, BasicBlock to)>();
        
        // Find back edges (edges to dominators)
        foreach (var block in function.BasicBlocks)
        {
            foreach (var successor in block.Successors)
            {
                if (dominators.Dominators.ContainsKey(block) && 
                    dominators.Dominators[block] == successor)
                {
                    backEdges.Add((block, successor));
                }
            }
        }
        
        // For each back edge, identify the natural loop
        foreach (var (tail, header) in backEdges)
        {
            var loopBlocks = FindLoopBlocks(header, tail, function);
            var loopStructure = new LoopStructure(header, tail, loopBlocks);
            
            // Classify loop type
            loopStructure.LoopType = ClassifyLoopType(loopStructure);
            
            loops.Add(loopStructure);
        }
        
        return loops;
    }
    
    private HashSet<BasicBlock> FindLoopBlocks(BasicBlock header, BasicBlock tail, Function function)
    {
        var loopBlocks = new HashSet<BasicBlock> { header };
        var worklist = new Stack<BasicBlock>();
        worklist.Push(tail);
        
        while (worklist.Count > 0)
        {
            var block = worklist.Pop();
            
            if (!loopBlocks.Contains(block))
            {
                loopBlocks.Add(block);
                
                foreach (var pred in block.Predecessors)
                {
                    if (function.BasicBlocks.Contains(pred))
                    {
                        worklist.Push(pred);
                    }
                }
            }
        }
        
        return loopBlocks;
    }
    
    private LoopType ClassifyLoopType(LoopStructure loop)
    {
        // Analyze the loop structure to determine type
        var header = loop.Header;
        var exitCondition = AnalyzeExitCondition(loop);
        
        if (exitCondition.HasValue)
        {
            switch (exitCondition.Value)
            {
                case ExitConditionType.PreTest:
                    return LoopType.While;
                case ExitConditionType.PostTest:
                    return LoopType.DoWhile;
                case ExitConditionType.CounterBased:
                    return LoopType.For;
                default:
                    return LoopType.Unknown;
            }
        }
        
        return LoopType.Unknown;
    }
    
    private ExitConditionType? AnalyzeExitCondition(LoopStructure loop)
    {
        // Simplified exit condition analysis
        var header = loop.Header;
        
        // Check if header has conditional branch
        if (header.Instructions.Any(i => IsConditionalBranch(i)))
        {
            return ExitConditionType.PreTest;
        }
        
        // Check if any block in loop has exit condition
        foreach (var block in loop.Blocks)
        {
            if (block.Instructions.Any(i => IsConditionalBranch(i)))
            {
                // If exit is at the end, it's post-test
                if (block == loop.Tail)
                    return ExitConditionType.PostTest;
                    
                // Check for counter patterns
                if (HasCounterPattern(block))
                    return ExitConditionType.CounterBased;
            }
        }
        
        return null;
    }
    
    private bool IsConditionalBranch(Instruction instruction)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        return new[] { "je", "jne", "jl", "jle", "jg", "jge", "ja", "jae", "jb", "jbe", "jz", "jnz" }
            .Contains(mnemonic);
    }
    
    private bool HasCounterPattern(BasicBlock block)
    {
        // Look for increment/decrement patterns
        return block.Instructions.Any(i =>
        {
            var mnemonic = i.Mnemonic.ToLowerInvariant();
            return mnemonic == "inc" || mnemonic == "dec" || 
                   (mnemonic == "add" && HasConstantOperand(i)) ||
                   (mnemonic == "sub" && HasConstantOperand(i));
        });
    }
    
    private bool HasConstantOperand(Instruction instruction)
    {
        var operands = instruction.Operands ?? Array.Empty<string>();
        return operands.Any(op => op.StartsWith("0x") || char.IsDigit(op.FirstOrDefault()));
    }
    
    private List<ConditionalStructure> IdentifyConditionals(Function function, DominatorTree dominators)
    {
        var conditionals = new List<ConditionalStructure>();
        
        foreach (var block in function.BasicBlocks)
        {
            if (IsConditionalBlock(block))
            {
                var conditional = AnalyzeConditional(block, function);
                if (conditional != null)
                {
                    conditionals.Add(conditional);
                }
            }
        }
        
        return conditionals;
    }
    
    private bool IsConditionalBlock(BasicBlock block)
    {
        return block.Successors.Count == 2 && 
               block.Instructions.Any(i => IsConditionalBranch(i));
    }
    
    private ConditionalStructure? AnalyzeConditional(BasicBlock conditionBlock, Function function)
    {
        if (conditionBlock.Successors.Count != 2)
            return null;
            
        var successors = conditionBlock.Successors.ToArray();
        var thenBlock = successors[0];
        var elseBlock = successors[1];
        
        // Determine which is then and which is else based on branch analysis
        var conditionInstruction = conditionBlock.Instructions.LastOrDefault(i => IsConditionalBranch(i));
        if (conditionInstruction != null)
        {
            // Analyze the condition to determine taken/not-taken paths
            var isReversedCondition = IsReversedCondition(conditionInstruction);
            if (isReversedCondition)
            {
                (thenBlock, elseBlock) = (elseBlock, thenBlock);
            }
        }
        
        return new ConditionalStructure(conditionBlock, thenBlock, elseBlock);
    }
    
    private bool IsReversedCondition(Instruction instruction)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        
        // These are "negative" conditions that would typically jump on false
        return new[] { "jne", "jl", "jle", "jb", "jbe", "jnz" }.Contains(mnemonic);
    }
    
    private StructureNode BuildStructureTree(Function function, DominatorTree dominators,
        List<LoopStructure> loops, List<ConditionalStructure> conditionals)
    {
        if (function.EntryBlock == null)
            return new SequenceNode(new List<StructureNode>());
            
        // Start with entry block and build tree recursively
        var rootNode = BuildStructureNode(function.EntryBlock, function, loops, conditionals, new HashSet<BasicBlock>());
        
        return rootNode;
    }
    
    private StructureNode BuildStructureNode(BasicBlock block, Function function,
        List<LoopStructure> loops, List<ConditionalStructure> conditionals, HashSet<BasicBlock> visited)
    {
        if (visited.Contains(block))
            return new BasicBlockNode(block);
            
        visited.Add(block);
        
        // Check if this block is part of a loop
        var containingLoop = loops.FirstOrDefault(l => l.Blocks.Contains(block));
        if (containingLoop != null && containingLoop.Header == block)
        {
            var loopBody = BuildStructureNode(GetLoopBody(containingLoop), function, loops, conditionals, visited);
            return new LoopNode(containingLoop, loopBody);
        }
        
        // Check if this block is a conditional
        var conditional = conditionals.FirstOrDefault(c => c.ConditionBlock == block);
        if (conditional != null)
        {
            var thenNode = BuildStructureNode(conditional.ThenBlock, function, loops, conditionals, visited);
            var elseNode = conditional.ElseBlock != null ? 
                BuildStructureNode(conditional.ElseBlock, function, loops, conditionals, visited) : null;
            return new ConditionalNode(conditional, thenNode, elseNode);
        }
        
        // Default to basic block node
        _blockStructures[block] = new BasicBlockNode(block);
        return _blockStructures[block];
    }
    
    private BasicBlock GetLoopBody(LoopStructure loop)
    {
        // Find the first block after the header that's in the loop
        return loop.Blocks.FirstOrDefault(b => b != loop.Header) ?? loop.Header;
    }
    
    private void RefinePatterns()
    {
        // Post-processing to refine detected patterns
        // Remove overlapping patterns, merge similar patterns, etc.
        
        var refinedPatterns = new List<ControlFlowPattern>();
        
        foreach (var pattern in _detectedPatterns)
        {
            if (!IsOverlappingPattern(pattern, refinedPatterns))
            {
                refinedPatterns.Add(pattern);
            }
        }
        
        _detectedPatterns.Clear();
        _detectedPatterns.AddRange(refinedPatterns);
    }
    
    private bool IsOverlappingPattern(ControlFlowPattern pattern, List<ControlFlowPattern> existingPatterns)
    {
        return existingPatterns.Any(existing => 
            existing.Blocks.Intersect(pattern.Blocks).Any());
    }
}

// Data structures for structural analysis

public class FunctionStructure
{
    public Function Function { get; }
    public List<LoopStructure> Loops { get; }
    public List<ConditionalStructure> Conditionals { get; }
    public StructureNode? RootStructure { get; set; }
    
    public FunctionStructure(Function function)
    {
        Function = function;
        Loops = new List<LoopStructure>();
        Conditionals = new List<ConditionalStructure>();
    }
}

public class LoopStructure
{
    public BasicBlock Header { get; }
    public BasicBlock Tail { get; }
    public HashSet<BasicBlock> Blocks { get; }
    public LoopType LoopType { get; set; }
    
    public LoopStructure(BasicBlock header, BasicBlock tail, HashSet<BasicBlock> blocks)
    {
        Header = header;
        Tail = tail;
        Blocks = blocks;
        LoopType = LoopType.Unknown;
    }
}

public class ConditionalStructure
{
    public BasicBlock ConditionBlock { get; }
    public BasicBlock ThenBlock { get; }
    public BasicBlock? ElseBlock { get; }
    
    public ConditionalStructure(BasicBlock conditionBlock, BasicBlock thenBlock, BasicBlock? elseBlock)
    {
        ConditionBlock = conditionBlock;
        ThenBlock = thenBlock;
        ElseBlock = elseBlock;
    }
}

public class DominatorTree
{
    public Dictionary<BasicBlock, BasicBlock> Dominators { get; }
    public Dictionary<BasicBlock, HashSet<BasicBlock>> DominanceFrontier { get; }
    
    public DominatorTree(Dictionary<BasicBlock, BasicBlock> dominators, 
        Dictionary<BasicBlock, HashSet<BasicBlock>> dominanceFrontier)
    {
        Dominators = dominators;
        DominanceFrontier = dominanceFrontier;
    }
}

public class ControlFlowPattern
{
    public ControlFlowPatternType Type { get; }
    public BasicBlock RootBlock { get; }
    public List<BasicBlock> Blocks { get; }
    
    public ControlFlowPattern(ControlFlowPatternType type, BasicBlock rootBlock, List<BasicBlock> blocks)
    {
        Type = type;
        RootBlock = rootBlock;
        Blocks = blocks;
    }
}

// Abstract structure nodes for AST-like representation

public abstract class StructureNode
{
    public abstract void Accept(IStructureVisitor visitor);
}

public class BasicBlockNode : StructureNode
{
    public BasicBlock Block { get; }
    
    public BasicBlockNode(BasicBlock block)
    {
        Block = block;
    }
    
    public override void Accept(IStructureVisitor visitor)
    {
        visitor.VisitBasicBlock(this);
    }
}

public class SequenceNode : StructureNode
{
    public List<StructureNode> Children { get; }
    
    public SequenceNode(List<StructureNode> children)
    {
        Children = children;
    }
    
    public override void Accept(IStructureVisitor visitor)
    {
        visitor.VisitSequence(this);
    }
}

public class LoopNode : StructureNode
{
    public LoopStructure Loop { get; }
    public StructureNode Body { get; }
    
    public LoopNode(LoopStructure loop, StructureNode body)
    {
        Loop = loop;
        Body = body;
    }
    
    public override void Accept(IStructureVisitor visitor)
    {
        visitor.VisitLoop(this);
    }
}

public class ConditionalNode : StructureNode
{
    public ConditionalStructure Conditional { get; }
    public StructureNode ThenNode { get; }
    public StructureNode? ElseNode { get; }
    
    public ConditionalNode(ConditionalStructure conditional, StructureNode thenNode, StructureNode? elseNode)
    {
        Conditional = conditional;
        ThenNode = thenNode;
        ElseNode = elseNode;
    }
    
    public override void Accept(IStructureVisitor visitor)
    {
        visitor.VisitConditional(this);
    }
}

// Visitor pattern for structure traversal

public interface IStructureVisitor
{
    void VisitBasicBlock(BasicBlockNode node);
    void VisitSequence(SequenceNode node);
    void VisitLoop(LoopNode node);
    void VisitConditional(ConditionalNode node);
}

// Enums

public enum LoopType
{
    Unknown,
    While,
    DoWhile,
    For,
    Infinite
}

public enum ControlFlowPatternType
{
    Sequence,
    Conditional,
    Loop,
    Switch,
    TryCatch
}

public enum ExitConditionType
{
    PreTest,
    PostTest,
    CounterBased
}