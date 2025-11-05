using System.Numerics;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.DataFlow;
using SharpAngr.Core.Analysis.Decompilation;
using SharpAngr.Core.Common;

namespace SharpAngr.Core.Analysis.DataFlow;

/// <summary>
/// Enhanced variable recovery that improves upon the basic variable recovery
/// with better type inference, scope analysis, and semantic naming conventions.
/// </summary>
public class EnhancedVariableRecovery
{
    private readonly CFGFast _cfg;
    private readonly DataDependencyGraph _ddg;
    private readonly VariableRecovery _baseRecovery;
    private readonly Dictionary<Variable, EnhancedVariableInfo> _enhancedVariables;
    private readonly TypeInferenceEngine _typeInference;
    private readonly ScopeAnalyzer _scopeAnalyzer;
    private readonly VariableNamer _variableNamer;
    
    public EnhancedVariableRecovery(CFGFast cfg, DataDependencyGraph ddg, VariableRecovery baseRecovery)
    {
        _cfg = cfg;
        _ddg = ddg;
        _baseRecovery = baseRecovery;
        _enhancedVariables = new Dictionary<Variable, EnhancedVariableInfo>();
        _typeInference = new TypeInferenceEngine();
        _scopeAnalyzer = new ScopeAnalyzer();
        _variableNamer = new VariableNamer();
    }
    
    /// <summary>
    /// Get all enhanced variable information
    /// </summary>
    public IReadOnlyDictionary<Variable, EnhancedVariableInfo> EnhancedVariables => _enhancedVariables;
    
    /// <summary>
    /// Perform enhanced variable recovery analysis
    /// </summary>
    public void Analyze()
    {
        // Start with base variable recovery results
        foreach (var variable in _baseRecovery.Variables)
        {
            var enhancedInfo = new EnhancedVariableInfo(variable);
            _enhancedVariables[variable] = enhancedInfo;
        }
        
        // Perform enhanced analysis phases
        PerformTypeInference();
        AnalyzeVariableScopes();
        AssignSemanticNames();
        AnalyzeVariableLifetimes();
        DetectVariableRelationships();
        OptimizeVariableUsage();
    }
    
    /// <summary>
    /// Get enhanced information for a specific variable
    /// </summary>
    public EnhancedVariableInfo? GetEnhancedInfo(Variable variable)
    {
        return _enhancedVariables.GetValueOrDefault(variable);
    }
    
    private void PerformTypeInference()
    {
        foreach (var kvp in _enhancedVariables)
        {
            var variable = kvp.Key;
            var info = kvp.Value;
            
            // Enhanced type inference using multiple sources
            var inferredType = _typeInference.InferType(variable, _ddg, _cfg);
            info.EnhancedType = inferredType;
            
            // Confidence scoring
            info.TypeConfidence = _typeInference.CalculateConfidence(inferredType, variable);
        }
    }
    
    private void AnalyzeVariableScopes()
    {
        foreach (var function in _cfg.Functions.Values)
        {
            var functionContext = _baseRecovery.GetFunctionContext(function);
            if (functionContext == null) continue;
            
            foreach (var variable in functionContext.StackVariables)
            {
                if (_enhancedVariables.TryGetValue(variable, out var info))
                {
                    info.Scope = _scopeAnalyzer.AnalyzeScope(variable, function, _ddg);
                    info.LivenessInfo = _scopeAnalyzer.AnalyzeLiveness(variable, function, _ddg);
                }
            }
        }
    }
    
    private void AssignSemanticNames()
    {
        foreach (var kvp in _enhancedVariables)
        {
            var variable = kvp.Key;
            var info = kvp.Value;
            
            var semanticName = _variableNamer.GenerateSemanticName(variable, info, _ddg);
            info.SemanticName = semanticName;
            info.NameConfidence = _variableNamer.CalculateNameConfidence(semanticName, variable);
        }
    }
    
    private void AnalyzeVariableLifetimes()
    {
        foreach (var kvp in _enhancedVariables)
        {
            var variable = kvp.Key;
            var info = kvp.Value;
            
            var lifetime = CalculateVariableLifetime(variable);
            info.Lifetime = lifetime;
            
            // Detect if variable might be a parameter or return value
            info.IsLikelyParameter = IsLikelyParameter(variable);
            info.IsLikelyReturnValue = IsLikelyReturnValue(variable);
        }
    }
    
    private void DetectVariableRelationships()
    {
        var relationships = new List<VariableRelationship>();
        
        foreach (var variable1 in _enhancedVariables.Keys)
        {
            foreach (var variable2 in _enhancedVariables.Keys)
            {
                if (variable1 == variable2) continue;
                
                var relationship = AnalyzeRelationship(variable1, variable2);
                if (relationship != null)
                {
                    relationships.Add(relationship);
                    _enhancedVariables[variable1].Relationships.Add(relationship);
                }
            }
        }
    }
    
    private void OptimizeVariableUsage()
    {
        foreach (var kvp in _enhancedVariables)
        {
            var variable = kvp.Key;
            var info = kvp.Value;
            
            // Analyze usage patterns for optimization hints
            info.UsagePattern = AnalyzeUsagePattern(variable);
            info.OptimizationHints = GenerateOptimizationHints(variable, info);
        }
    }
    
    private VariableLifetime CalculateVariableLifetime(Variable variable)
    {
        var firstAccess = variable.Accesses.MinBy(a => a.Instruction.Address);
        var lastAccess = variable.Accesses.MaxBy(a => a.Instruction.Address);
        
        if (firstAccess == null || lastAccess == null)
            return new VariableLifetime(BigInteger.Zero, BigInteger.Zero);
            
        return new VariableLifetime(firstAccess.Instruction.Address, lastAccess.Instruction.Address);
    }
    
    private bool IsLikelyParameter(Variable variable)
    {
        // Check if variable is accessed early in function and matches parameter conventions
        var firstAccess = variable.Accesses.FirstOrDefault();
        if (firstAccess == null) return false;
        
        // Check if it's a stack variable with positive offset (typical for parameters)
        if (variable is StackVariable stackVar)
        {
            return stackVar.Offset > 0; // Parameters typically have positive offsets from base pointer
        }
        
        // Check if it's accessed in parameter registers
        return IsParameterRegisterAccess(firstAccess);
    }
    
    private bool IsLikelyReturnValue(Variable variable)
    {
        // Check if variable is written near function returns and in return registers
        var lastWrite = variable.Accesses.LastOrDefault(a => a.IsWrite);
        if (lastWrite == null) return false;
        
        return IsReturnRegisterAccess(lastWrite);
    }
    
    private bool IsParameterRegisterAccess(VariableAccess access)
    {
        // Check common parameter registers for x64 calling convention
        var parameterRegisters = new[] { "rdi", "rsi", "rdx", "rcx", "r8", "r9" };
        var instruction = access.Instruction;
        var operands = instruction.Operands ?? Array.Empty<string>();
        
        return operands.Any(op => parameterRegisters.Contains(op.ToLowerInvariant()));
    }
    
    private bool IsReturnRegisterAccess(VariableAccess access)
    {
        // Check common return registers
        var returnRegisters = new[] { "rax", "eax", "al" };
        var instruction = access.Instruction;
        var operands = instruction.Operands ?? Array.Empty<string>();
        
        return operands.Any(op => returnRegisters.Contains(op.ToLowerInvariant()));
    }
    
    private VariableRelationship? AnalyzeRelationship(Variable var1, Variable var2)
    {
        // Check for array/pointer relationships
        if (IsArrayRelationship(var1, var2))
        {
            return new VariableRelationship(var1, var2, RelationshipType.ArrayAccess, 0.8);
        }
        
        // Check for struct member relationships
        if (IsStructMemberRelationship(var1, var2))
        {
            return new VariableRelationship(var1, var2, RelationshipType.StructMember, 0.7);
        }
        
        // Check for data flow relationships
        if (HasDataFlowRelationship(var1, var2))
        {
            return new VariableRelationship(var1, var2, RelationshipType.DataFlow, 0.6);
        }
        
        return null;
    }
    
    private bool IsArrayRelationship(Variable var1, Variable var2)
    {
        // Check if variables have similar access patterns with offset differences
        if (var1 is StackVariable stack1 && var2 is StackVariable stack2)
        {
            var offsetDiff = Math.Abs(stack1.Offset - stack2.Offset);
            return offsetDiff > 0 && offsetDiff <= 64; // Reasonable array element spacing
        }
        
        return false;
    }
    
    private bool IsStructMemberRelationship(Variable var1, Variable var2)
    {
        // Similar to array but with specific member-like access patterns
        if (var1 is StackVariable stack1 && var2 is StackVariable stack2)
        {
            var offsetDiff = Math.Abs(stack1.Offset - stack2.Offset);
            // Struct members typically have small, specific offsets
            return offsetDiff > 0 && offsetDiff <= 16 && (offsetDiff % 4 == 0 || offsetDiff % 8 == 0);
        }
        
        return false;
    }
    
    private bool HasDataFlowRelationship(Variable var1, Variable var2)
    {
        // Check if there's a data dependency between the variables
        foreach (var access1 in var1.Accesses)
        {
            foreach (var access2 in var2.Accesses)
            {
                if (_ddg.HasDependencyPath(access1.Instruction, access2.Instruction))
                {
                    return true;
                }
            }
        }
        
        return false;
    }
    
    private UsagePattern AnalyzeUsagePattern(Variable variable)
    {
        var readCount = variable.Accesses.Count(a => !a.IsWrite);
        var writeCount = variable.Accesses.Count(a => a.IsWrite);
        
        if (writeCount == 1 && readCount > 5)
            return UsagePattern.WriteOnceReadMany;
        
        if (writeCount > 1 && readCount == 0)
            return UsagePattern.WriteOnly;
        
        if (writeCount == 0 && readCount > 0)
            return UsagePattern.ReadOnly;
        
        if (HasLoopAccess(variable))
            return UsagePattern.LoopVariable;
            
        return UsagePattern.Normal;
    }
    
    private bool HasLoopAccess(Variable variable)
    {
        // Check if variable is accessed within a loop
        foreach (var function in _cfg.Functions.Values)
        {
            var functionContext = _baseRecovery.GetFunctionContext(function);
            if (functionContext?.StackVariables.Contains(variable as StackVariable) == true)
            {
                // Simplified loop detection - would use structural analysis in practice
                return variable.Accesses.Count > 10; // High access count suggests loop usage
            }
        }
        
        return false;
    }
    
    private List<OptimizationHint> GenerateOptimizationHints(Variable variable, EnhancedVariableInfo info)
    {
        var hints = new List<OptimizationHint>();
        
        switch (info.UsagePattern)
        {
            case UsagePattern.WriteOnceReadMany:
                hints.Add(new OptimizationHint(OptimizationType.Const, "Variable could be const"));
                break;
                
            case UsagePattern.WriteOnly:
                hints.Add(new OptimizationHint(OptimizationType.DeadCode, "Variable written but never read"));
                break;
                
            case UsagePattern.LoopVariable:
                hints.Add(new OptimizationHint(OptimizationType.LoopOptimization, "Loop variable candidate"));
                break;
        }
        
        if (info.Lifetime.Duration < 10) // Short lifetime
        {
            hints.Add(new OptimizationHint(OptimizationType.RegisterCandidate, "Good register allocation candidate"));
        }
        
        return hints;
    }
}

/// <summary>
/// Advanced type inference engine using multiple analysis techniques
/// </summary>
public class TypeInferenceEngine
{
    public EnhancedType InferType(Variable variable, DataDependencyGraph ddg, CFGFast cfg)
    {
        var candidates = new List<TypeCandidate>();
        
        // Analyze usage patterns
        candidates.AddRange(InferFromUsagePatterns(variable));
        
        // Analyze arithmetic operations
        candidates.AddRange(InferFromArithmetic(variable, ddg));
        
        // Analyze memory access patterns
        candidates.AddRange(InferFromMemoryAccess(variable));
        
        // Analyze API calls
        candidates.AddRange(InferFromApiCalls(variable, ddg));
        
        // Select best candidate
        var bestCandidate = candidates.OrderByDescending(c => c.Confidence).FirstOrDefault();
        
        return bestCandidate?.Type ?? new EnhancedType(BaseType.Unknown, 0, false, "unknown");
    }
    
    public double CalculateConfidence(EnhancedType type, Variable variable)
    {
        // Calculate confidence based on multiple factors
        var baseConfidence = type.BaseType == BaseType.Unknown ? 0.1 : 0.5;
        
        // Adjust based on variable size consistency
        if (type.SizeInBytes == variable.Size)
            baseConfidence += 0.3;
            
        // Adjust based on access pattern consistency
        var accessConsistency = CalculateAccessConsistency(variable, type);
        baseConfidence += accessConsistency * 0.2;
        
        return Math.Min(baseConfidence, 1.0);
    }
    
    private List<TypeCandidate> InferFromUsagePatterns(Variable variable)
    {
        var candidates = new List<TypeCandidate>();
        
        var hasArithmetic = variable.Accesses.Any(a => IsArithmeticInstruction(a.Instruction));
        var hasPointerDeref = variable.Accesses.Any(a => IsPointerDereference(a.Instruction));
        var hasComparison = variable.Accesses.Any(a => IsComparisonInstruction(a.Instruction));
        
        if (hasPointerDeref)
        {
            candidates.Add(new TypeCandidate(
                new EnhancedType(BaseType.Pointer, 8, false, "void*"), 0.8));
        }
        
        if (hasArithmetic && !hasPointerDeref)
        {
            var intType = variable.Size switch
            {
                1 => new EnhancedType(BaseType.Integer, 1, false, "uint8_t"),
                2 => new EnhancedType(BaseType.Integer, 2, false, "uint16_t"),
                4 => new EnhancedType(BaseType.Integer, 4, false, "uint32_t"),
                8 => new EnhancedType(BaseType.Integer, 8, false, "uint64_t"),
                _ => new EnhancedType(BaseType.Integer, variable.Size, false, "int")
            };
            candidates.Add(new TypeCandidate(intType, 0.7));
        }
        
        return candidates;
    }
    
    private List<TypeCandidate> InferFromArithmetic(Variable variable, DataDependencyGraph ddg)
    {
        var candidates = new List<TypeCandidate>();
        
        foreach (var access in variable.Accesses)
        {
            var analysis = ddg.GetInstructionAnalysis(access.Instruction);
            var mnemonic = access.Instruction.Mnemonic.ToLowerInvariant();
            
            if (new[] { "fadd", "fsub", "fmul", "fdiv" }.Contains(mnemonic))
            {
                var floatType = variable.Size == 4 ? 
                    new EnhancedType(BaseType.Float, 4, false, "float") :
                    new EnhancedType(BaseType.Float, 8, false, "double");
                candidates.Add(new TypeCandidate(floatType, 0.9));
            }
        }
        
        return candidates;
    }
    
    private List<TypeCandidate> InferFromMemoryAccess(Variable variable)
    {
        var candidates = new List<TypeCandidate>();
        
        // Analyze memory access patterns for array/struct hints
        if (variable is StackVariable stackVar)
        {
            // Look for array-like access patterns
            var accesses = variable.Accesses.ToList();
            if (accesses.Count > 3)
            {
                var arrayType = new EnhancedType(BaseType.Array, variable.Size, false, 
                    $"array[{accesses.Count}]");
                candidates.Add(new TypeCandidate(arrayType, 0.6));
            }
        }
        
        return candidates;
    }
    
    private List<TypeCandidate> InferFromApiCalls(Variable variable, DataDependencyGraph ddg)
    {
        var candidates = new List<TypeCandidate>();
        
        // Analyze API calls that use this variable
        foreach (var access in variable.Accesses)
        {
            var dependencies = ddg.GetDependents(access.Instruction);
            foreach (var dep in dependencies)
            {
                if (IsApiCall(dep))
                {
                    var apiType = InferTypeFromApiCall(dep, variable);
                    if (apiType != null)
                    {
                        candidates.Add(new TypeCandidate(apiType, 0.8));
                    }
                }
            }
        }
        
        return candidates;
    }
    
    private bool IsArithmeticInstruction(Instruction instruction)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        return new[] { "add", "sub", "mul", "div", "inc", "dec" }.Contains(mnemonic);
    }
    
    private bool IsPointerDereference(Instruction instruction)
    {
        var operands = instruction.Operands ?? Array.Empty<string>();
        return operands.Any(op => op.Contains('[') && op.Contains(']'));
    }
    
    private bool IsComparisonInstruction(Instruction instruction)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        return new[] { "cmp", "test" }.Contains(mnemonic);
    }
    
    private bool IsApiCall(Instruction instruction)
    {
        return instruction.Mnemonic.ToLowerInvariant() == "call";
    }
    
    private EnhancedType? InferTypeFromApiCall(Instruction callInstruction, Variable variable)
    {
        // Simplified API analysis - would use symbol information in practice
        var operands = callInstruction.Operands ?? Array.Empty<string>();
        if (operands.Length > 0)
        {
            var target = operands[0];
            
            // Example: if calling string functions, variable might be string
            if (target.Contains("str") || target.Contains("String"))
            {
                return new EnhancedType(BaseType.Pointer, 8, false, "char*");
            }
            
            // Example: if calling file functions, might be file handle
            if (target.Contains("file") || target.Contains("File"))
            {
                return new EnhancedType(BaseType.Handle, 8, false, "FILE*");
            }
        }
        
        return null;
    }
    
    private double CalculateAccessConsistency(Variable variable, EnhancedType type)
    {
        // Calculate how consistently the variable is used according to the inferred type
        var consistentAccesses = 0;
        var totalAccesses = variable.Accesses.Count;
        
        foreach (var access in variable.Accesses)
        {
            if (IsAccessConsistentWithType(access, type))
                consistentAccesses++;
        }
        
        return totalAccesses > 0 ? (double)consistentAccesses / totalAccesses : 0.0;
    }
    
    private bool IsAccessConsistentWithType(VariableAccess access, EnhancedType type)
    {
        // Check if the access pattern matches the inferred type
        var instruction = access.Instruction;
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        
        return type.BaseType switch
        {
            BaseType.Integer => IsArithmeticInstruction(instruction) || IsComparisonInstruction(instruction),
            BaseType.Float => mnemonic.StartsWith('f'), // Floating point instructions
            BaseType.Pointer => IsPointerDereference(instruction),
            _ => true // Unknown types are consistent with anything
        };
    }
}

// Data structures for enhanced variable recovery

public class EnhancedVariableInfo
{
    public Variable BaseVariable { get; }
    public EnhancedType EnhancedType { get; set; }
    public double TypeConfidence { get; set; }
    public VariableScope Scope { get; set; }
    public LivenessInfo LivenessInfo { get; set; }
    public string SemanticName { get; set; }
    public double NameConfidence { get; set; }
    public VariableLifetime Lifetime { get; set; }
    public bool IsLikelyParameter { get; set; }
    public bool IsLikelyReturnValue { get; set; }
    public List<VariableRelationship> Relationships { get; set; }
    public UsagePattern UsagePattern { get; set; }
    public List<OptimizationHint> OptimizationHints { get; set; }
    
    public EnhancedVariableInfo(Variable baseVariable)
    {
        BaseVariable = baseVariable;
        EnhancedType = new EnhancedType(BaseType.Unknown, baseVariable.Size, false, "unknown");
        TypeConfidence = 0.0;
        Scope = VariableScope.Local;
        LivenessInfo = new LivenessInfo();
        SemanticName = baseVariable.Name;
        NameConfidence = 0.0;
        Lifetime = new VariableLifetime(BigInteger.Zero, BigInteger.Zero);
        IsLikelyParameter = false;
        IsLikelyReturnValue = false;
        Relationships = new List<VariableRelationship>();
        UsagePattern = UsagePattern.Normal;
        OptimizationHints = new List<OptimizationHint>();
    }
}

public class EnhancedType
{
    public BaseType BaseType { get; }
    public int SizeInBytes { get; }
    public bool IsSigned { get; }
    public string TypeName { get; }
    public List<TypeModifier> Modifiers { get; }
    
    public EnhancedType(BaseType baseType, int sizeInBytes, bool isSigned, string typeName)
    {
        BaseType = baseType;
        SizeInBytes = sizeInBytes;
        IsSigned = isSigned;
        TypeName = typeName;
        Modifiers = new List<TypeModifier>();
    }
}

public class TypeCandidate
{
    public EnhancedType Type { get; }
    public double Confidence { get; }
    
    public TypeCandidate(EnhancedType type, double confidence)
    {
        Type = type;
        Confidence = confidence;
    }
}

public class VariableLifetime
{
    public BigInteger StartAddress { get; }
    public BigInteger EndAddress { get; }
    public BigInteger Duration => EndAddress - StartAddress;
    
    public VariableLifetime(BigInteger startAddress, BigInteger endAddress)
    {
        StartAddress = startAddress;
        EndAddress = endAddress;
    }
}

public class VariableRelationship
{
    public Variable Variable1 { get; }
    public Variable Variable2 { get; }
    public RelationshipType Type { get; }
    public double Confidence { get; }
    
    public VariableRelationship(Variable variable1, Variable variable2, RelationshipType type, double confidence)
    {
        Variable1 = variable1;
        Variable2 = variable2;
        Type = type;
        Confidence = confidence;
    }
}

public class LivenessInfo
{
    public List<(BigInteger start, BigInteger end)> LiveRanges { get; set; } = new();
    public bool IsLiveAtEntry { get; set; }
    public bool IsLiveAtExit { get; set; }
}

public class OptimizationHint
{
    public OptimizationType Type { get; }
    public string Description { get; }
    
    public OptimizationHint(OptimizationType type, string description)
    {
        Type = type;
        Description = description;
    }
}

// Supporting classes (simplified versions)

public class ScopeAnalyzer
{
    public VariableScope AnalyzeScope(Variable variable, Function function, DataDependencyGraph ddg)
    {
        // Simplified scope analysis
        if (variable is StackVariable)
            return VariableScope.Local;
        if (variable is GlobalVariable)
            return VariableScope.Global;
        return VariableScope.Local;
    }
    
    public LivenessInfo AnalyzeLiveness(Variable variable, Function function, DataDependencyGraph ddg)
    {
        return new LivenessInfo(); // Simplified
    }
}

public class VariableNamer
{
    public string GenerateSemanticName(Variable variable, EnhancedVariableInfo info, DataDependencyGraph ddg)
    {
        // Generate semantic names based on usage patterns and types
        if (info.IsLikelyParameter)
            return $"param_{variable.Name}";
        if (info.IsLikelyReturnValue)
            return "result";
            
        return info.EnhancedType.BaseType switch
        {
            BaseType.Integer => $"int_{variable.Name}",
            BaseType.Float => $"float_{variable.Name}",
            BaseType.Pointer => $"ptr_{variable.Name}",
            BaseType.Array => $"array_{variable.Name}",
            _ => variable.Name
        };
    }
    
    public double CalculateNameConfidence(string name, Variable variable)
    {
        return name.Contains("_") ? 0.7 : 0.3; // Simplified confidence
    }
}

// Enums

public enum BaseType
{
    Unknown,
    Integer,
    Float,
    Pointer,
    Array,
    Struct,
    Union,
    Handle,
    String
}

public enum RelationshipType
{
    ArrayAccess,
    StructMember,
    DataFlow,
    Alias,
    TypeCast
}

public enum UsagePattern
{
    Normal,
    WriteOnceReadMany,
    WriteOnly,
    ReadOnly,
    LoopVariable,
    Temporary
}

public enum OptimizationType
{
    Const,
    RegisterCandidate,
    DeadCode,
    LoopOptimization,
    Inlining
}

public enum TypeModifier
{
    Const,
    Volatile,
    Static,
    Extern
}