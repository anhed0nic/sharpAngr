using System.Numerics;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Common;

namespace SharpAngr.Core.Analysis.DataFlow;

/// <summary>
/// Data dependency graph tracks dependencies between instructions based on
/// data flow. This is used for optimization and understanding program semantics.
/// </summary>
public class DataDependencyGraph
{
    private readonly CFGFast _cfg;
    private readonly ReachingDefinitions _reachingDefinitions;
    private readonly Dictionary<Instruction, HashSet<Instruction>> _dependencies;
    private readonly Dictionary<Instruction, HashSet<Instruction>> _dependents;
    private readonly Dictionary<Instruction, InstructionAnalysis> _instructionAnalysis;
    
    public DataDependencyGraph(CFGFast cfg)
    {
        _cfg = cfg;
        _reachingDefinitions = new ReachingDefinitions(cfg);
        _dependencies = new Dictionary<Instruction, HashSet<Instruction>>();
        _dependents = new Dictionary<Instruction, HashSet<Instruction>>();
        _instructionAnalysis = new Dictionary<Instruction, InstructionAnalysis>();
    }
    
    /// <summary>
    /// Get all instructions that this instruction depends on
    /// </summary>
    public IReadOnlySet<Instruction> GetDependencies(Instruction instruction)
    {
        return _dependencies.GetValueOrDefault(instruction, new HashSet<Instruction>());
    }
    
    /// <summary>
    /// Get all instructions that depend on this instruction
    /// </summary>
    public IReadOnlySet<Instruction> GetDependents(Instruction instruction)
    {
        return _dependents.GetValueOrDefault(instruction, new HashSet<Instruction>());
    }
    
    /// <summary>
    /// Get instructions that provide data to this instruction
    /// </summary>
    public IReadOnlySet<Instruction> GetDataSources(Instruction instruction)
    {
        return GetDependencies(instruction);
    }
    
    /// <summary>
    /// Get instructions that consume data from this instruction
    /// </summary>
    public IReadOnlySet<Instruction> GetDataSinks(Instruction instruction)
    {
        return GetDependents(instruction);
    }
    
    /// <summary>
    /// Get the analysis results for an instruction
    /// </summary>
    public InstructionAnalysis GetInstructionAnalysis(Instruction instruction)
    {
        return _instructionAnalysis.GetValueOrDefault(instruction, 
            new InstructionAnalysis(new List<string>(), new List<string>()));
    }
    
    /// <summary>
    /// Check if there's a data dependency path between two instructions
    /// </summary>
    public bool HasDependencyPath(Instruction from, Instruction to)
    {
        var visited = new HashSet<Instruction>();
        var queue = new Queue<Instruction>();
        
        queue.Enqueue(from);
        visited.Add(from);
        
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            
            if (current == to)
                return true;
                
            foreach (var dependent in GetDependents(current))
            {
                if (!visited.Contains(dependent))
                {
                    visited.Add(dependent);
                    queue.Enqueue(dependent);
                }
            }
        }
        
        return false;
    }
    
    /// <summary>
    /// Get all instructions in the dependency chain starting from the given instruction
    /// </summary>
    public IReadOnlySet<Instruction> GetDependencyChain(Instruction instruction)
    {
        var chain = new HashSet<Instruction>();
        var visited = new HashSet<Instruction>();
        var stack = new Stack<Instruction>();
        
        stack.Push(instruction);
        
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            
            if (visited.Contains(current))
                continue;
                
            visited.Add(current);
            chain.Add(current);
            
            foreach (var dependency in GetDependencies(current))
            {
                if (!visited.Contains(dependency))
                {
                    stack.Push(dependency);
                }
            }
        }
        
        return chain;
    }
    
    /// <summary>
    /// Analyze the CFG and build the data dependency graph
    /// </summary>
    public void Analyze()
    {
        // First run reaching definitions analysis
        _reachingDefinitions.Analyze();
        
        // Analyze each instruction for definitions and uses
        foreach (var block in _cfg.BasicBlocks.Values)
        {
            foreach (var instruction in block.Instructions)
            {
                _instructionAnalysis[instruction] = AnalyzeInstruction(instruction);
                _dependencies[instruction] = new HashSet<Instruction>();
                _dependents[instruction] = new HashSet<Instruction>();
            }
        }
        
        // Build dependency edges
        foreach (var block in _cfg.BasicBlocks.Values)
        {
            BuildBlockDependencies(block);
        }
    }
    
    private void BuildBlockDependencies(BasicBlock block)
    {
        var currentDefs = new Dictionary<string, Instruction>();
        
        // Get reaching definitions at the start of this block
        var reachingIn = _reachingDefinitions.GetReachingIn(block);
        foreach (var def in reachingIn)
        {
            currentDefs[def.Variable] = def.Instruction;
        }
        
        // Process each instruction in the block
        foreach (var instruction in block.Instructions)
        {
            var analysis = _instructionAnalysis[instruction];
            
            // For each variable used by this instruction
            foreach (var usedVar in analysis.Uses)
            {
                if (currentDefs.TryGetValue(usedVar, out var definingInstruction))
                {
                    // Create dependency edge: instruction depends on definingInstruction
                    _dependencies[instruction].Add(definingInstruction);
                    _dependents[definingInstruction].Add(instruction);
                }
            }
            
            // Update current definitions for variables defined by this instruction
            foreach (var definedVar in analysis.Definitions)
            {
                currentDefs[definedVar] = instruction;
            }
        }
    }
    
    private InstructionAnalysis AnalyzeInstruction(Instruction instruction)
    {
        // This uses the same analysis logic as ReachingDefinitions
        // In a real implementation, this could be refactored to share code
        var definitions = new List<string>();
        var uses = new List<string>();
        
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        var operands = instruction.Operands ?? Array.Empty<string>();
        
        switch (mnemonic)
        {
            case "mov":
                if (operands.Length >= 2)
                {
                    definitions.Add(ExtractRegisterOrMemory(operands[0]));
                    uses.Add(ExtractRegisterOrMemory(operands[1]));
                }
                break;
                
            case "add":
            case "sub":
            case "mul":
            case "div":
            case "and":
            case "or":
            case "xor":
                if (operands.Length >= 2)
                {
                    var target = ExtractRegisterOrMemory(operands[0]);
                    definitions.Add(target);
                    uses.Add(target); // Also uses the target
                    uses.Add(ExtractRegisterOrMemory(operands[1]));
                }
                break;
                
            case "push":
                if (operands.Length >= 1)
                {
                    uses.Add(ExtractRegisterOrMemory(operands[0]));
                    uses.Add("rsp");
                    definitions.Add("rsp");
                }
                break;
                
            case "pop":
                if (operands.Length >= 1)
                {
                    definitions.Add(ExtractRegisterOrMemory(operands[0]));
                    uses.Add("rsp");
                    definitions.Add("rsp");
                }
                break;
                
            case "call":
                definitions.Add("rax");
                uses.AddRange(new[] { "rdi", "rsi", "rdx", "rcx", "r8", "r9" });
                break;
                
            case "ret":
                uses.Add("rax");
                uses.Add("rsp");
                break;
                
            case "cmp":
            case "test":
                if (operands.Length >= 2)
                {
                    uses.Add(ExtractRegisterOrMemory(operands[0]));
                    uses.Add(ExtractRegisterOrMemory(operands[1]));
                    definitions.Add("rflags"); // Comparison sets flags
                }
                break;
                
            case "jmp":
            case "je":
            case "jne":
            case "jl":
            case "jle":
            case "jg":
            case "jge":
            case "ja":
            case "jae":
            case "jb":
            case "jbe":
                if (mnemonic != "jmp") // Conditional jumps use flags
                {
                    uses.Add("rflags");
                }
                if (operands.Length >= 1)
                {
                    var target = ExtractRegisterOrMemory(operands[0]);
                    if (!string.IsNullOrEmpty(target) && !target.StartsWith("0x"))
                    {
                        uses.Add(target); // Indirect jumps use the target register
                    }
                }
                break;
                
            case "lea": // Load effective address
                if (operands.Length >= 2)
                {
                    definitions.Add(ExtractRegisterOrMemory(operands[0]));
                    // LEA doesn't actually read memory, but uses the address calculation
                    // We need to parse the memory operand to extract used registers
                    var memOperand = operands[1];
                    if (memOperand.Contains('[') && memOperand.Contains(']'))
                    {
                        // Simple parsing for [reg+offset] patterns
                        var inner = memOperand.Trim('[', ']');
                        if (inner.Contains('+'))
                        {
                            var parts = inner.Split('+');
                            foreach (var part in parts)
                            {
                                var trimmed = part.Trim();
                                if (!char.IsDigit(trimmed[0]) && !trimmed.StartsWith("0x"))
                                {
                                    uses.Add(trimmed.ToLowerInvariant());
                                }
                            }
                        }
                        else if (!char.IsDigit(inner[0]) && !inner.StartsWith("0x"))
                        {
                            uses.Add(inner.ToLowerInvariant());
                        }
                    }
                }
                break;
        }
        
        // Filter out null/empty values
        definitions = definitions.Where(d => !string.IsNullOrEmpty(d)).ToList();
        uses = uses.Where(u => !string.IsNullOrEmpty(u)).ToList();
        
        return new InstructionAnalysis(definitions, uses);
    }
    
    private string ExtractRegisterOrMemory(string operand)
    {
        if (string.IsNullOrEmpty(operand))
            return string.Empty;
            
        operand = operand.Trim();
        
        // Handle memory references
        if (operand.StartsWith('[') && operand.EndsWith(']'))
        {
            var inner = operand[1..^1];
            return $"mem_{inner}";
        }
        
        // Handle immediate values
        if (operand.StartsWith("0x") || char.IsDigit(operand[0]) || operand.StartsWith('-'))
        {
            return string.Empty;
        }
        
        // Register names
        return operand.ToLowerInvariant();
    }
    
    /// <summary>
    /// Get statistics about the dependency graph
    /// </summary>
    public DependencyGraphStats GetStatistics()
    {
        var totalInstructions = _dependencies.Count;
        var totalEdges = _dependencies.Values.Sum(deps => deps.Count);
        var maxDependencies = _dependencies.Values.Any() ? 
            _dependencies.Values.Max(deps => deps.Count) : 0;
        var maxDependents = _dependents.Values.Any() ? 
            _dependents.Values.Max(deps => deps.Count) : 0;
        
        var avgDependencies = totalInstructions > 0 ? 
            (double)totalEdges / totalInstructions : 0.0;
            
        return new DependencyGraphStats(
            totalInstructions,
            totalEdges,
            maxDependencies,
            maxDependents,
            avgDependencies
        );
    }
}

/// <summary>
/// Statistics about the data dependency graph
/// </summary>
public record DependencyGraphStats(
    int TotalInstructions,
    int TotalEdges,
    int MaxDependencies,
    int MaxDependents,
    double AverageDependencies
);