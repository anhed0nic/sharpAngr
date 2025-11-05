using System.Numerics;
using Microsoft.Extensions.DependencyInjection;
using SharpAngr.Core.Analysis;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.DataFlow;
using SharpAngr.Core.Common;
using SharpAngr.Core.Loading;

namespace SharpAngr.Core.Analysis.DataFlow;

/// <summary>
/// Variable recovery identifies and tracks variables in the program,
/// including stack variables, global variables, and register usage patterns.
/// </summary>
public class VariableRecovery : IAnalysis
{
    private readonly CFGFast _cfg;
    private readonly DataDependencyGraph _ddg;
    private readonly Dictionary<BigInteger, Variable> _variables;
    private readonly Dictionary<string, StackVariable> _stackVariables;
    private readonly Dictionary<BigInteger, GlobalVariable> _globalVariables;
    private readonly Dictionary<Function, FunctionContext> _functionContexts;
    
    public VariableRecovery(CFGFast cfg, DataDependencyGraph ddg)
    {
        _cfg = cfg;
        _ddg = ddg;
        _variables = new Dictionary<BigInteger, Variable>();
        _stackVariables = new Dictionary<string, StackVariable>();
        _globalVariables = new Dictionary<BigInteger, GlobalVariable>();
        _functionContexts = new Dictionary<Function, FunctionContext>();
    }
    
    /// <summary>
    /// Constructor with CFG and service provider (compatibility)
    /// </summary>
    public VariableRecovery(CFGFast cfg, IServiceProvider serviceProvider)
    {
        _cfg = cfg;
        // Create a basic DDG for this context
        _ddg = new DataDependencyGraph(cfg);
        _variables = new Dictionary<BigInteger, Variable>();
        _stackVariables = new Dictionary<string, StackVariable>();
        _globalVariables = new Dictionary<BigInteger, GlobalVariable>();
        _functionContexts = new Dictionary<Function, FunctionContext>();
    }
    
    /// <summary>
    /// Constructor with binary, CFG and function (compatibility)
    /// </summary>
    public VariableRecovery(LoadedBinary binary, CFGFast cfg, Function function)
    {
        _cfg = cfg;
        _ddg = new DataDependencyGraph(cfg);
        _variables = new Dictionary<BigInteger, Variable>();
        _stackVariables = new Dictionary<string, StackVariable>();
        _globalVariables = new Dictionary<BigInteger, GlobalVariable>();
        _functionContexts = new Dictionary<Function, FunctionContext>();
    }
    
    /// <summary>
    /// Get all recovered variables
    /// </summary>
    public IReadOnlyCollection<Variable> Variables => _variables.Values;
    
    /// <summary>
    /// Get all stack variables
    /// </summary>
    public IReadOnlyCollection<StackVariable> StackVariables => _stackVariables.Values;
    
    /// <summary>
    /// Get all global variables
    /// </summary>
    public IReadOnlyCollection<GlobalVariable> GlobalVariables => _globalVariables.Values;
    
    // IAnalysis implementation
    public string Name => "VariableRecovery";
    public bool IsCompleted { get; private set; }
    public Exception? Error { get; private set; }

    public void Initialize(IServiceProvider serviceProvider)
    {
        // VariableRecovery initialization is handled in constructor
    }

    public void RunAnalysis()
    {
        try
        {
            Analyze();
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
        _variables.Clear();
        _stackVariables.Clear();
        _globalVariables.Clear();
        _functionContexts.Clear();
    }
    
    /// <summary>
    /// Get variable at a specific address
    /// </summary>
    public Variable? GetVariable(BigInteger address)
    {
        return _variables.GetValueOrDefault(address);
    }
    
    /// <summary>
    /// Get stack variable by offset pattern
    /// </summary>
    public StackVariable? GetStackVariable(string offsetPattern)
    {
        return _stackVariables.GetValueOrDefault(offsetPattern);
    }
    
    /// <summary>
    /// Get global variable at address
    /// </summary>
    public GlobalVariable? GetGlobalVariable(BigInteger address)
    {
        return _globalVariables.GetValueOrDefault(address);
    }
    
    /// <summary>
    /// Get function context information
    /// </summary>
    public FunctionContext? GetFunctionContext(Function function)
    {
        return _functionContexts.GetValueOrDefault(function);
    }
    
    /// <summary>
    /// Perform variable recovery analysis
    /// </summary>
    public void Analyze()
    {
        // Analyze each function
        foreach (var function in _cfg.Functions.Values)
        {
            AnalyzeFunction(function);
        }
        
        // Perform cross-function analysis
        PerformGlobalAnalysis();
        
        // Infer variable types and relationships
        InferVariableTypes();
    }
    
    /// <summary>
    /// Recover variables for a specific function
    /// </summary>
    /// <param name="function">Function to analyze for variable recovery</param>
    /// <returns>Collection of recovered variables for the function</returns>
    public IReadOnlyCollection<Variable> RecoverVariables(Function function)
    {
        // Analyze this specific function if not already done
        if (!_functionContexts.ContainsKey(function))
        {
            AnalyzeFunction(function);
        }
        
        var context = _functionContexts[function];
        var functionVariables = new List<Variable>();
        
        // Collect all variables for this function
        foreach (var variable in _variables.Values)
        {
            if (variable.Function == function)
            {
                functionVariables.Add(variable);
            }
        }
        
        // Add stack variables specific to this function
        foreach (var stackVar in context.StackVariables)
        {
            if (stackVar.Function == function)
            {
                functionVariables.Add(stackVar);
            }
        }
        
        return functionVariables.AsReadOnly();
    }
    
    /// <summary>
    /// Recover variables for all analyzed functions
    /// </summary>
    /// <returns>All variables recovered from all functions</returns>
    public IReadOnlyCollection<Variable> RecoverVariables()
    {
        var allVariables = new List<Variable>();
        
        // Recover variables from all analyzed functions
        foreach (var function in _functionContexts.Keys)
        {
            var functionVars = RecoverVariables(function);
            allVariables.AddRange(functionVars);
        }
        
        return allVariables.AsReadOnly();
    }
    
    private void AnalyzeFunction(Function function)
    {
        var context = new FunctionContext(function);
        _functionContexts[function] = context;
        
        var stackFrameAnalyzer = new StackFrameAnalyzer();
        var registerTracker = new RegisterUsageTracker();
        
        // Analyze each basic block in the function
        foreach (var block in function.BasicBlocks)
        {
            AnalyzeBasicBlock(block, context, stackFrameAnalyzer, registerTracker);
        }
        
        // Finalize stack frame analysis
        FinalizeStackFrame(function, context, stackFrameAnalyzer);
        
        // Analyze register usage patterns
        AnalyzeRegisterPatterns(function, context, registerTracker);
    }
    
    private void AnalyzeBasicBlock(BasicBlock block, FunctionContext context, 
        StackFrameAnalyzer stackAnalyzer, RegisterUsageTracker registerTracker)
    {
        foreach (var instruction in block.Instructions)
        {
            var analysis = _ddg.GetInstructionAnalysis(instruction);
            
            // Track stack operations
            stackAnalyzer.ProcessInstruction(instruction, analysis);
            
            // Track register usage
            registerTracker.ProcessInstruction(instruction, analysis);
            
            // Look for memory access patterns
            AnalyzeMemoryAccess(instruction, analysis, context);
            
            // Track function calls and returns
            AnalyzeFunctionCalls(instruction, analysis, context);
        }
    }
    
    private void AnalyzeMemoryAccess(Instruction instruction, InstructionAnalysis analysis, 
        FunctionContext context)
    {
        var operands = instruction.Operands ?? Array.Empty<string>();
        foreach (var operand in operands)
        {
            if (IsMemoryOperand(operand))
            {
                var memInfo = ParseMemoryOperand(operand);
                if (memInfo != null)
                {
                    if (memInfo.IsStackAccess)
                    {
                        RecordStackAccess(memInfo, instruction, context);
                    }
                    else if (memInfo.IsGlobalAccess)
                    {
                        RecordGlobalAccess(memInfo, instruction, context);
                    }
                }
            }
        }
    }
    
    private void AnalyzeFunctionCalls(Instruction instruction, InstructionAnalysis analysis, 
        FunctionContext context)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        
        if (mnemonic == "call")
        {
            context.AddCall(instruction);
            
            // Analyze argument passing
            // This is a simplified version - real analysis would track calling conventions
            foreach (var argReg in new[] { "rdi", "rsi", "rdx", "rcx", "r8", "r9" })
            {
                if (analysis.Uses.Contains(argReg))
                {
                    context.AddArgumentRegister(argReg, instruction);
                }
            }
        }
        else if (mnemonic == "ret")
        {
            context.AddReturn(instruction);
            
            // Analyze return value
            if (analysis.Uses.Contains("rax"))
            {
                context.AddReturnRegister("rax", instruction);
            }
        }
    }
    
    private void RecordStackAccess(MemoryAccessInfo memInfo, Instruction instruction, 
        FunctionContext context)
    {
        var offsetPattern = memInfo.OffsetPattern;
        
        if (!_stackVariables.TryGetValue(offsetPattern, out var stackVar))
        {
            stackVar = new StackVariable(
                offsetPattern,
                memInfo.Offset,
                context.Function,
                InferSizeFromInstruction(instruction)
            );
            _stackVariables[offsetPattern] = stackVar;
        }
        
        stackVar.AddAccess(instruction, memInfo.IsWrite);
        context.AddStackVariable(stackVar);
    }
    
    private void RecordGlobalAccess(MemoryAccessInfo memInfo, Instruction instruction, 
        FunctionContext context)
    {
        if (memInfo.Address.HasValue)
        {
            var address = memInfo.Address.Value;
            
            if (!_globalVariables.TryGetValue(address, out var globalVar))
            {
                globalVar = new GlobalVariable(
                    address,
                    $"global_{address:X}",
                    InferSizeFromInstruction(instruction)
                );
                _globalVariables[address] = globalVar;
            }
            
            globalVar.AddAccess(instruction, memInfo.IsWrite);
            context.AddGlobalVariable(globalVar);
        }
    }
    
    private void FinalizeStackFrame(Function function, FunctionContext context, 
        StackFrameAnalyzer stackAnalyzer)
    {
        context.StackFrameSize = stackAnalyzer.GetFrameSize();
        context.LocalVariableCount = stackAnalyzer.GetLocalVariableCount();
        context.ParameterCount = stackAnalyzer.GetParameterCount();
    }
    
    private void AnalyzeRegisterPatterns(Function function, FunctionContext context, 
        RegisterUsageTracker registerTracker)
    {
        context.RegisterUsage = registerTracker.GetUsageStatistics();
        context.CalleeSavedRegisters = registerTracker.GetCalleeSavedRegisters();
    }
    
    private void PerformGlobalAnalysis()
    {
        // Analyze cross-function variable usage
        // Connect variables used across multiple functions
        // This is a placeholder for more sophisticated global analysis
    }
    
    private void InferVariableTypes()
    {
        // Infer types based on usage patterns
        foreach (var stackVar in _stackVariables.Values)
        {
            stackVar.InferredType = InferTypeFromUsage(stackVar.Accesses);
        }
        
        foreach (var globalVar in _globalVariables.Values)
        {
            globalVar.InferredType = InferTypeFromUsage(globalVar.Accesses);
        }
    }
    
    private bool IsMemoryOperand(string operand)
    {
        return operand.Trim().StartsWith('[') && operand.Trim().EndsWith(']');
    }
    
    private MemoryAccessInfo? ParseMemoryOperand(string operand)
    {
        if (!IsMemoryOperand(operand))
            return null;
            
        var inner = operand.Trim()[1..^1]; // Remove [ ]
        
        // Parse patterns like:
        // rsp+8, rbp-4, rax, 0x401000, rax+rbx*2+8
        
        if (inner.Contains("rsp") || inner.Contains("rbp"))
        {
            // Stack access
            var offset = ExtractOffset(inner);
            return new MemoryAccessInfo
            {
                IsStackAccess = true,
                BaseRegister = inner.Contains("rsp") ? "rsp" : "rbp",
                Offset = offset,
                OffsetPattern = inner,
                IsWrite = false // Will be determined by instruction analysis
            };
        }
        
        // Try to parse as global address
        if (TryParseGlobalAddress(inner, out var address))
        {
            return new MemoryAccessInfo
            {
                IsGlobalAccess = true,
                Address = address,
                OffsetPattern = inner,
                IsWrite = false
            };
        }
        
        // General memory access through register
        return new MemoryAccessInfo
        {
            BaseRegister = ExtractBaseRegister(inner),
            OffsetPattern = inner,
            IsWrite = false
        };
    }
    
    private int ExtractOffset(string pattern)
    {
        // Simple offset extraction for patterns like "rsp+8" or "rbp-4"
        if (pattern.Contains('+'))
        {
            var parts = pattern.Split('+');
            if (parts.Length > 1 && int.TryParse(parts[1], out var offset))
                return offset;
        }
        else if (pattern.Contains('-'))
        {
            var parts = pattern.Split('-');
            if (parts.Length > 1 && int.TryParse(parts[1], out var offset))
                return -offset;
        }
        
        return 0;
    }
    
    private bool TryParseGlobalAddress(string pattern, out BigInteger address)
    {
        address = BigInteger.Zero;
        
        if (pattern.StartsWith("0x"))
        {
            try
            {
                address = BigInteger.Parse(pattern[2..], System.Globalization.NumberStyles.HexNumber);
                return true;
            }
            catch
            {
                return false;
            }
        }
        
        if (int.TryParse(pattern, out var intAddr))
        {
            address = new BigInteger(intAddr);
            return true;
        }
        
        return false;
    }
    
    private string ExtractBaseRegister(string pattern)
    {
        // Extract the primary register from complex patterns
        var registers = new[] { "rax", "rbx", "rcx", "rdx", "rsi", "rdi", "rsp", "rbp", 
                               "r8", "r9", "r10", "r11", "r12", "r13", "r14", "r15" };
        
        foreach (var reg in registers)
        {
            if (pattern.Contains(reg))
                return reg;
        }
        
        return "unknown";
    }
    
    private int InferSizeFromInstruction(Instruction instruction)
    {
        // Infer variable size from instruction mnemonic and operands
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        
        if (mnemonic.Contains("byte") || mnemonic.EndsWith("b"))
            return 1;
        if (mnemonic.Contains("word") || mnemonic.EndsWith("w"))
            return 2;
        if (mnemonic.Contains("dword") || mnemonic.EndsWith("d"))
            return 4;
        if (mnemonic.Contains("qword") || mnemonic.EndsWith("q"))
            return 8;
            
        // Default assumption for x64
        return 8;
    }
    
    private VariableType InferTypeFromUsage(List<VariableAccess> accesses)
    {
        // Simplified type inference based on usage patterns
        bool hasArithmetic = accesses.Any(a => IsArithmeticInstruction(a.Instruction));
        bool hasPointerUse = accesses.Any(a => IsPointerInstruction(a.Instruction));
        bool hasComparison = accesses.Any(a => IsComparisonInstruction(a.Instruction));
        
        if (hasPointerUse)
            return VariableType.Pointer;
        if (hasArithmetic)
            return VariableType.Integer;
        if (hasComparison)
            return VariableType.Integer;
            
        return VariableType.Unknown;
    }
    
    private bool IsArithmeticInstruction(Instruction instruction)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        return new[] { "add", "sub", "mul", "div", "inc", "dec" }.Contains(mnemonic);
    }
    
    private bool IsPointerInstruction(Instruction instruction)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        var operands = instruction.Operands ?? Array.Empty<string>();
        return new[] { "lea", "mov" }.Contains(mnemonic) && 
               operands.Any(op => op.Contains('['));
    }
    
    private bool IsComparisonInstruction(Instruction instruction)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        return new[] { "cmp", "test" }.Contains(mnemonic);
    }
}

// Supporting classes for variable recovery

public class StackFrameAnalyzer
{
    private int _maxStackOffset = 0;
    private int _minStackOffset = 0;
    private HashSet<string> _localVariables = new();
    private HashSet<string> _parameters = new();
    
    public void ProcessInstruction(Instruction instruction, InstructionAnalysis analysis)
    {
        // Track stack pointer modifications and frame setup
        var operands = instruction.Operands ?? Array.Empty<string>();
        foreach (var operand in operands)
        {
            if (operand.Contains("rsp") || operand.Contains("rbp"))
            {
                var offset = ExtractStackOffset(operand);
                if (offset > 0)
                    _maxStackOffset = Math.Max(_maxStackOffset, offset);
                else if (offset < 0)
                    _minStackOffset = Math.Min(_minStackOffset, offset);
            }
        }
    }
    
    private int ExtractStackOffset(string operand)
    {
        // Extract offset from stack operands
        if (operand.Contains('+'))
        {
            var parts = operand.Split('+');
            if (parts.Length > 1 && int.TryParse(parts[1].Trim(']'), out var offset))
                return offset;
        }
        else if (operand.Contains('-'))
        {
            var parts = operand.Split('-');
            if (parts.Length > 1 && int.TryParse(parts[1].Trim(']'), out var offset))
                return -offset;
        }
        return 0;
    }
    
    public int GetFrameSize() => _maxStackOffset - _minStackOffset;
    public int GetLocalVariableCount() => _localVariables.Count;
    public int GetParameterCount() => _parameters.Count;
}

public class RegisterUsageTracker
{
    private Dictionary<string, int> _usageCounts = new();
    private HashSet<string> _calleeSaved = new();
    
    public void ProcessInstruction(Instruction instruction, InstructionAnalysis analysis)
    {
        foreach (var reg in analysis.Uses.Concat(analysis.Definitions))
        {
            _usageCounts[reg] = _usageCounts.GetValueOrDefault(reg, 0) + 1;
        }
    }
    
    public Dictionary<string, int> GetUsageStatistics() => _usageCounts;
    public HashSet<string> GetCalleeSavedRegisters() => _calleeSaved;
}

// Data structures

public abstract class Variable
{
    public string Name { get; set; }
    public int Size { get; set; }
    public VariableType InferredType { get; set; }
    public List<VariableAccess> Accesses { get; set; } = new();
    public Function? Function { get; set; }
    
    /// <summary>
    /// Alias for InferredType for compatibility
    /// </summary>
    public VariableType? Type => InferredType;
    
    /// <summary>
    /// Location of the variable (stack, register, memory)
    /// </summary>
    public abstract VariableLocation Location { get; }
    
    /// <summary>
    /// Stack offset for stack variables (0 for non-stack variables)
    /// </summary>
    public virtual int StackOffset => 0;
    
    protected Variable(string name, int size)
    {
        Name = name;
        Size = size;
        InferredType = VariableType.Unknown;
    }
    
    public void AddAccess(Instruction instruction, bool isWrite)
    {
        Accesses.Add(new VariableAccess(instruction, isWrite));
    }
}

public class StackVariable : Variable
{
    public string OffsetPattern { get; }
    public int Offset { get; }
    public Function Function { get; }
    
    public override VariableLocation Location => VariableLocation.Stack;
    public override int StackOffset => Offset;
    
    public StackVariable(string offsetPattern, int offset, Function function, int size) 
        : base($"stack_{Math.Abs(offset)}", size)
    {
        OffsetPattern = offsetPattern;
        Offset = offset;
        Function = function;
    }
}

public class GlobalVariable : Variable
{
    public BigInteger Address { get; }
    
    public override VariableLocation Location => VariableLocation.Memory;
    
    public GlobalVariable(BigInteger address, string name, int size) : base(name, size)
    {
        Address = address;
    }
}

public class FunctionContext
{
    public Function Function { get; }
    public int StackFrameSize { get; set; }
    public int LocalVariableCount { get; set; }
    public int ParameterCount { get; set; }
    public Dictionary<string, int> RegisterUsage { get; set; } = new();
    public HashSet<string> CalleeSavedRegisters { get; set; } = new();
    public List<Instruction> Calls { get; set; } = new();
    public List<Instruction> Returns { get; set; } = new();
    public HashSet<StackVariable> StackVariables { get; set; } = new();
    public HashSet<GlobalVariable> GlobalVariables { get; set; } = new();
    
    public FunctionContext(Function function)
    {
        Function = function;
    }
    
    public void AddCall(Instruction instruction) => Calls.Add(instruction);
    public void AddReturn(Instruction instruction) => Returns.Add(instruction);
    public void AddArgumentRegister(string register, Instruction instruction) { }
    public void AddReturnRegister(string register, Instruction instruction) { }
    public void AddStackVariable(StackVariable variable) => StackVariables.Add(variable);
    public void AddGlobalVariable(GlobalVariable variable) => GlobalVariables.Add(variable);
}

public record VariableAccess(Instruction Instruction, bool IsWrite);

public class MemoryAccessInfo
{
    public bool IsStackAccess { get; set; }
    public bool IsGlobalAccess { get; set; }
    public bool IsWrite { get; set; }
    public string? BaseRegister { get; set; }
    public int Offset { get; set; }
    public string OffsetPattern { get; set; } = string.Empty;
    public BigInteger? Address { get; set; }
}

public enum VariableType
{
    Unknown,
    Integer,
    Pointer,
    Float,
    Array,
    Structure
}