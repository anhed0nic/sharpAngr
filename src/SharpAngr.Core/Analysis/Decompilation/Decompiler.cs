using System.Numerics;
using System.Text;
using SharpAngr.Core.Analysis;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.DataFlow;
using SharpAngr.Core.Analysis.Decompilation;
using SharpAngr.Core.Common;

namespace SharpAngr.Core.Analysis.Decompilation;

/// <summary>
/// Core decompiler engine that converts binary code to high-level C-like pseudocode.
/// Uses structural analysis, data flow analysis, and variable recovery for reconstruction.
/// </summary>
public class Decompiler : IAnalysis
{
    private readonly CFGFast _cfg;
    private readonly StructuralAnalysis _structuralAnalysis;
    private readonly VariableRecovery _variableRecovery;
    private readonly Dictionary<Function, DecompiledFunction> _decompiledFunctions;
    private readonly DecompilerOptions _options;
    
    public Decompiler(CFGFast cfg, StructuralAnalysis structuralAnalysis, VariableRecovery variableRecovery, 
        DecompilerOptions? options = null)
    {
        _cfg = cfg;
        _structuralAnalysis = structuralAnalysis;
        _variableRecovery = variableRecovery;
        _decompiledFunctions = new Dictionary<Function, DecompiledFunction>();
        _options = options ?? new DecompilerOptions();
    }
    
    // IAnalysis implementation
    public string Name => "Decompiler";
    public bool IsCompleted { get; private set; }
    public Exception? Error { get; private set; }

    public void Initialize(IServiceProvider serviceProvider)
    {
        // Decompiler initialization is handled in constructor
    }

    public void RunAnalysis()
    {
        try
        {
            DecompileAll();
            IsCompleted = true;
        }
        catch (Exception ex)
        {
            Error = ex;
            IsCompleted = false;
        }
    }

    public void Reset()
    {
        IsCompleted = false;
        Error = null;
        _decompiledFunctions.Clear();
    }
    
    /// <summary>
    /// Get all decompiled functions
    /// </summary>
    public IReadOnlyDictionary<Function, DecompiledFunction> DecompiledFunctions => _decompiledFunctions;
    
    /// <summary>
    /// Decompile all functions in the CFG
    /// </summary>
    public void DecompileAll()
    {
        foreach (var function in _cfg.Functions.Values)
        {
            DecompileFunction(function);
        }
    }
    
    /// <summary>
    /// Decompile a specific function
    /// </summary>
    public DecompiledFunction DecompileFunction(Function function)
    {
        if (_decompiledFunctions.TryGetValue(function, out var existing))
            return existing;
            
        var decompiled = new DecompiledFunction(function);
        _decompiledFunctions[function] = decompiled;
        
        // Get structural analysis results
        var structure = _structuralAnalysis.FunctionStructures.GetValueOrDefault(function);
        if (structure?.RootStructure == null)
        {
            decompiled.SourceCode = $"// Unable to decompile function at 0x{function.Address:X}";
            return decompiled;
        }
        
        // Get variable recovery results
        var context = _variableRecovery.GetFunctionContext(function);
        
        // Create decompilation context
        var decomContext = new DecompilationContext(function, structure, context, _options);
        
        // Generate high-level code
        var visitor = new CodeGenerationVisitor(decomContext);
        structure.RootStructure.Accept(visitor);
        
        decompiled.SourceCode = visitor.GetGeneratedCode();
        decompiled.Variables = decomContext.Variables.Values.ToList();
        decompiled.Statements = visitor.Statements;
        
        return decompiled;
    }
    
    /// <summary>
    /// Generate C-like pseudocode for a specific basic block
    /// </summary>
    public string DecompileBasicBlock(BasicBlock block)
    {
        var context = new DecompilationContext(null, null, null, _options);
        var visitor = new CodeGenerationVisitor(context);
        
        foreach (var instruction in block.Instructions)
        {
            var statement = ConvertInstructionToStatement(instruction, context);
            if (statement != null)
            {
                visitor.AddStatement(statement);
            }
        }
        
        return visitor.GetGeneratedCode();
    }
    
    private HighLevelStatement? ConvertInstructionToStatement(Instruction instruction, DecompilationContext context)
    {
        var converter = new InstructionConverter(context);
        return converter.Convert(instruction);
    }
}

/// <summary>
/// Visitor for generating high-level code from structural analysis results
/// </summary>
public class CodeGenerationVisitor : IStructureVisitor
{
    private readonly DecompilationContext _context;
    private readonly StringBuilder _code;
    private int _indentLevel;
    private readonly List<HighLevelStatement> _statements;
    
    public CodeGenerationVisitor(DecompilationContext context)
    {
        _context = context;
        _code = new StringBuilder();
        _indentLevel = 0;
        _statements = new List<HighLevelStatement>();
    }
    
    public List<HighLevelStatement> Statements => _statements;
    
    public string GetGeneratedCode()
    {
        return _code.ToString();
    }
    
    public void AddStatement(HighLevelStatement statement)
    {
        _statements.Add(statement);
        AppendLine(statement.ToString());
    }
    
    public void VisitBasicBlock(BasicBlockNode node)
    {
        var converter = new InstructionConverter(_context);
        
        foreach (var instruction in node.Block.Instructions)
        {
            var statement = converter.Convert(instruction);
            if (statement != null)
            {
                AddStatement(statement);
            }
        }
    }
    
    public void VisitSequence(SequenceNode node)
    {
        foreach (var child in node.Children)
        {
            child.Accept(this);
        }
    }
    
    public void VisitLoop(LoopNode node)
    {
        var loop = node.Loop;
        
        switch (loop.LoopType)
        {
            case LoopType.While:
                var condition = ExtractLoopCondition(loop.Header);
                AppendLine($"while ({condition})");
                AppendLine("{");
                _indentLevel++;
                node.Body.Accept(this);
                _indentLevel--;
                AppendLine("}");
                break;
                
            case LoopType.DoWhile:
                AppendLine("do");
                AppendLine("{");
                _indentLevel++;
                node.Body.Accept(this);
                _indentLevel--;
                var doCondition = ExtractLoopCondition(loop.Tail);
                AppendLine($"}} while ({doCondition});");
                break;
                
            case LoopType.For:
                var forParts = ExtractForLoopParts(loop);
                AppendLine($"for ({forParts.init}; {forParts.condition}; {forParts.increment})");
                AppendLine("{");
                _indentLevel++;
                node.Body.Accept(this);
                _indentLevel--;
                AppendLine("}");
                break;
                
            default:
                AppendLine("// Unknown loop type");
                AppendLine("while (true)");
                AppendLine("{");
                _indentLevel++;
                node.Body.Accept(this);
                _indentLevel--;
                AppendLine("}");
                break;
        }
    }
    
    public void VisitConditional(ConditionalNode node)
    {
        var condition = ExtractCondition(node.Conditional.ConditionBlock);
        
        AppendLine($"if ({condition})");
        AppendLine("{");
        _indentLevel++;
        node.ThenNode.Accept(this);
        _indentLevel--;
        
        if (node.ElseNode != null)
        {
            AppendLine("}");
            AppendLine("else");
            AppendLine("{");
            _indentLevel++;
            node.ElseNode.Accept(this);
            _indentLevel--;
        }
        
        AppendLine("}");
    }
    
    private string ExtractCondition(BasicBlock conditionBlock)
    {
        // Find the conditional instruction and convert it to high-level condition
        var condInstruction = conditionBlock.Instructions.LastOrDefault(i => IsConditionalInstruction(i));
        if (condInstruction == null)
            return "unknown_condition";
            
        return ConvertConditionalInstruction(condInstruction);
    }
    
    private string ExtractLoopCondition(BasicBlock block)
    {
        return ExtractCondition(block);
    }
    
    private (string init, string condition, string increment) ExtractForLoopParts(LoopStructure loop)
    {
        // Analyze loop for for-loop pattern (initialization, condition, increment)
        var init = "/* init */";
        var condition = ExtractLoopCondition(loop.Header);
        var increment = "/* increment */";
        
        // Look for increment pattern in loop body
        foreach (var block in loop.Blocks)
        {
            foreach (var instruction in block.Instructions)
            {
                if (IsIncrementInstruction(instruction))
                {
                    increment = ConvertIncrementInstruction(instruction);
                    break;
                }
            }
        }
        
        return (init, condition, increment);
    }
    
    private bool IsConditionalInstruction(Instruction instruction)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        return new[] { "je", "jne", "jl", "jle", "jg", "jge", "ja", "jae", "jb", "jbe", "jz", "jnz", "cmp", "test" }
            .Contains(mnemonic);
    }
    
    private bool IsIncrementInstruction(Instruction instruction)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        return new[] { "inc", "dec", "add", "sub" }.Contains(mnemonic);
    }
    
    private string ConvertConditionalInstruction(Instruction instruction)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        var operands = instruction.Operands ?? Array.Empty<string>();
        
        // Simple condition conversion
        if (mnemonic == "cmp" && operands.Length >= 2)
        {
            var left = ConvertOperandToVariable(operands[0]);
            var right = ConvertOperandToVariable(operands[1]);
            return $"{left} == {right}"; // Will be refined by subsequent conditional jump
        }
        
        if (mnemonic == "test" && operands.Length >= 2)
        {
            var operand = ConvertOperandToVariable(operands[0]);
            return $"{operand} != 0";
        }
        
        // Conditional jumps
        if (operands.Length >= 2)
        {
            var left = ConvertOperandToVariable(operands[0]);
            var right = ConvertOperandToVariable(operands[1]);
            
            return mnemonic switch
            {
                "je" or "jz" => $"{left} == {right}",
                "jne" or "jnz" => $"{left} != {right}",
                "jl" => $"{left} < {right}",
                "jle" => $"{left} <= {right}",
                "jg" => $"{left} > {right}",
                "jge" => $"{left} >= {right}",
                _ => "unknown_condition"
            };
        }
        
        return "unknown_condition";
    }
    
    private string ConvertIncrementInstruction(Instruction instruction)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        var operands = instruction.Operands ?? Array.Empty<string>();
        
        if (operands.Length >= 1)
        {
            var variable = ConvertOperandToVariable(operands[0]);
            
            return mnemonic switch
            {
                "inc" => $"{variable}++",
                "dec" => $"{variable}--",
                "add" when operands.Length >= 2 => $"{variable} += {ConvertOperandToVariable(operands[1])}",
                "sub" when operands.Length >= 2 => $"{variable} -= {ConvertOperandToVariable(operands[1])}",
                _ => $"{variable} /* unknown increment */"
            };
        }
        
        return "unknown_increment";
    }
    
    private string ConvertOperandToVariable(string operand)
    {
        if (string.IsNullOrEmpty(operand))
            return "unknown";
            
        // Check if it's a known variable
        var variable = _context.GetVariableForOperand(operand);
        if (variable != null)
            return variable.Name;
            
        // Handle immediate values
        if (operand.StartsWith("0x") || char.IsDigit(operand.FirstOrDefault()))
            return operand;
            
        // Handle memory references
        if (operand.StartsWith('[') && operand.EndsWith(']'))
        {
            var inner = operand[1..^1];
            var memVar = _context.GetVariableForOperand($"mem_{inner}");
            return memVar?.Name ?? $"*({inner})";
        }
        
        // Default to register name or operand as-is
        return operand;
    }
    
    private void AppendLine(string line)
    {
        var indent = new string(' ', _indentLevel * 4);
        _code.AppendLine($"{indent}{line}");
    }
}

/// <summary>
/// Converts low-level instructions to high-level statements
/// </summary>
public class InstructionConverter
{
    private readonly DecompilationContext _context;
    
    public InstructionConverter(DecompilationContext context)
    {
        _context = context;
    }
    
    public HighLevelStatement? Convert(Instruction instruction)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        var operands = instruction.Operands ?? Array.Empty<string>();
        
        return mnemonic switch
        {
            "mov" => ConvertMovement(instruction, operands),
            "add" or "sub" or "mul" or "div" => ConvertArithmetic(instruction, operands),
            "and" or "or" or "xor" => ConvertBitwise(instruction, operands),
            "push" or "pop" => ConvertStackOperation(instruction, operands),
            "call" => ConvertCall(instruction, operands),
            "ret" => ConvertReturn(instruction),
            "nop" => null, // Skip NOPs
            _ => new CommentStatement($"// {instruction.DisassemblyString}")
        };
    }
    
    private HighLevelStatement ConvertMovement(Instruction instruction, string[] operands)
    {
        if (operands.Length >= 2)
        {
            var dest = ConvertOperand(operands[0]);
            var src = ConvertOperand(operands[1]);
            return new AssignmentStatement(dest, src);
        }
        
        return new CommentStatement($"// {instruction.DisassemblyString}");
    }
    
    private HighLevelStatement ConvertArithmetic(Instruction instruction, string[] operands)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        
        if (operands.Length >= 2)
        {
            var dest = ConvertOperand(operands[0]);
            var src = ConvertOperand(operands[1]);
            
            var op = mnemonic switch
            {
                "add" => "+",
                "sub" => "-",
                "mul" => "*",
                "div" => "/",
                _ => "?"
            };
            
            return new AssignmentStatement(dest, $"{dest} {op} {src}");
        }
        
        return new CommentStatement($"// {instruction.DisassemblyString}");
    }
    
    private HighLevelStatement ConvertBitwise(Instruction instruction, string[] operands)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        
        if (operands.Length >= 2)
        {
            var dest = ConvertOperand(operands[0]);
            var src = ConvertOperand(operands[1]);
            
            var op = mnemonic switch
            {
                "and" => "&",
                "or" => "|",
                "xor" => "^",
                _ => "?"
            };
            
            return new AssignmentStatement(dest, $"{dest} {op} {src}");
        }
        
        return new CommentStatement($"// {instruction.DisassemblyString}");
    }
    
    private HighLevelStatement ConvertStackOperation(Instruction instruction, string[] operands)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        
        if (mnemonic == "push" && operands.Length >= 1)
        {
            var value = ConvertOperand(operands[0]);
            return new ExpressionStatement($"push({value})");
        }
        
        if (mnemonic == "pop" && operands.Length >= 1)
        {
            var dest = ConvertOperand(operands[0]);
            return new AssignmentStatement(dest, "pop()");
        }
        
        return new CommentStatement($"// {instruction.DisassemblyString}");
    }
    
    private HighLevelStatement ConvertCall(Instruction instruction, string[] operands)
    {
        if (operands.Length >= 1)
        {
            var target = ConvertOperand(operands[0]);
            
            // Try to resolve function name
            var functionName = ResolveFunctionName(target);
            
            return new ExpressionStatement($"{functionName}()");
        }
        
        return new ExpressionStatement("unknown_function()");
    }
    
    private HighLevelStatement ConvertReturn(Instruction instruction)
    {
        return new ReturnStatement("return");
    }
    
    private string ConvertOperand(string operand)
    {
        if (string.IsNullOrEmpty(operand))
            return "unknown";
            
        // Check for variable mapping
        var variable = _context.GetVariableForOperand(operand);
        if (variable != null)
            return variable.Name;
            
        // Handle immediate values
        if (operand.StartsWith("0x") || char.IsDigit(operand.FirstOrDefault()))
            return operand;
            
        // Handle memory references
        if (operand.StartsWith('[') && operand.EndsWith(']'))
        {
            var inner = operand[1..^1];
            return $"*({ConvertOperand(inner)})";
        }
        
        return operand;
    }
    
    private string ResolveFunctionName(string target)
    {
        // Try to resolve function name from target
        if (target.StartsWith("0x"))
        {
            // Try to find function at this address
            if (BigInteger.TryParse(target[2..], System.Globalization.NumberStyles.HexNumber, null, out var address))
            {
                // Look up function name (would be provided by symbol resolution)
                return $"func_{address:X}";
            }
        }
        
        return target;
    }
}

// Decompilation context and data structures

public class DecompilationContext
{
    public Function? Function { get; }
    public FunctionStructure? Structure { get; }
    public FunctionContext? VariableContext { get; }
    public DecompilerOptions Options { get; }
    public Dictionary<string, DecompiledVariable> Variables { get; }
    
    public DecompilationContext(Function? function, FunctionStructure? structure, 
        FunctionContext? variableContext, DecompilerOptions options)
    {
        Function = function;
        Structure = structure;
        VariableContext = variableContext;
        Options = options;
        Variables = new Dictionary<string, DecompiledVariable>();
        
        InitializeVariables();
    }
    
    private void InitializeVariables()
    {
        if (VariableContext == null) return;
        
        // Convert stack variables
        foreach (var stackVar in VariableContext.StackVariables)
        {
            var decompiledVar = new DecompiledVariable(
                stackVar.Name,
                InferType(stackVar),
                VariableScope.Local,
                stackVar.OffsetPattern
            );
            Variables[stackVar.OffsetPattern] = decompiledVar;
        }
        
        // Convert global variables
        foreach (var globalVar in VariableContext.GlobalVariables)
        {
            var decompiledVar = new DecompiledVariable(
                globalVar.Name,
                InferType(globalVar),
                VariableScope.Global,
                $"global_{globalVar.Address:X}"
            );
            Variables[$"global_{globalVar.Address:X}"] = decompiledVar;
        }
    }
    
    private string InferType(Variable variable)
    {
        return variable.InferredType switch
        {
            VariableType.Integer => variable.Size switch
            {
                1 => "uint8_t",
                2 => "uint16_t",
                4 => "uint32_t",
                8 => "uint64_t",
                _ => "int"
            },
            VariableType.Pointer => "void*",
            VariableType.Float => variable.Size == 4 ? "float" : "double",
            _ => "unknown_type"
        };
    }
    
    public DecompiledVariable? GetVariableForOperand(string operand)
    {
        return Variables.GetValueOrDefault(operand);
    }
}

public class DecompilerOptions
{
    public bool GenerateComments { get; set; } = true;
    public bool UseOriginalNames { get; set; } = false;
    public bool OptimizeExpressions { get; set; } = true;
    public int MaxFunctionSize { get; set; } = 10000;
}

public class DecompiledFunction
{
    public Function OriginalFunction { get; }
    public string SourceCode { get; set; } = string.Empty;
    public List<DecompiledVariable> Variables { get; set; } = new();
    public List<HighLevelStatement> Statements { get; set; } = new();
    
    public DecompiledFunction(Function originalFunction)
    {
        OriginalFunction = originalFunction;
    }
}

public class DecompiledVariable
{
    public string Name { get; }
    public string Type { get; }
    public VariableScope Scope { get; }
    public string OriginalReference { get; }
    
    public DecompiledVariable(string name, string type, VariableScope scope, string originalReference)
    {
        Name = name;
        Type = type;
        Scope = scope;
        OriginalReference = originalReference;
    }
}

// High-level statement types

public abstract class HighLevelStatement
{
    public abstract override string ToString();
}

public class AssignmentStatement : HighLevelStatement
{
    public string Target { get; }
    public string Value { get; }
    
    public AssignmentStatement(string target, string value)
    {
        Target = target;
        Value = value;
    }
    
    public override string ToString() => $"{Target} = {Value};";
}

public class ExpressionStatement : HighLevelStatement
{
    public string Expression { get; }
    
    public ExpressionStatement(string expression)
    {
        Expression = expression;
    }
    
    public override string ToString() => $"{Expression};";
}

public class ReturnStatement : HighLevelStatement
{
    public string Value { get; }
    
    public ReturnStatement(string value)
    {
        Value = value;
    }
    
    public override string ToString() => $"{Value};";
}

public class CommentStatement : HighLevelStatement
{
    public string Comment { get; }
    
    public CommentStatement(string comment)
    {
        Comment = comment;
    }
    
    public override string ToString() => Comment;
}

public enum VariableScope
{
    Local,
    Parameter,
    Global,
    Static
}