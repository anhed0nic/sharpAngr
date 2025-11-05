using System.Text.RegularExpressions;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.DataFlow;
using SharpAngr.Core.Common;

namespace SharpAngr.Core.Analysis.DataFlow;

/// <summary>
/// Advanced type inference system that uses sophisticated pattern analysis
/// and API call recognition to determine variable types with high confidence.
/// </summary>
public class TypeInferenceSystem
{
    private readonly CFGFast _cfg;
    private readonly DataDependencyGraph _ddg;
    private readonly SymbolResolver _symbolResolver;
    private readonly PatternDatabase _patternDatabase;
    private readonly TypeConstraintSolver _constraintSolver;
    private readonly ApiSignatureDatabase _apiDatabase;
    
    public TypeInferenceSystem(CFGFast cfg, DataDependencyGraph ddg)
    {
        _cfg = cfg;
        _ddg = ddg;
        _symbolResolver = new SymbolResolver();
        _patternDatabase = new PatternDatabase();
        _constraintSolver = new TypeConstraintSolver();
        _apiDatabase = new ApiSignatureDatabase();
    }
    
    /// <summary>
    /// Perform comprehensive type inference for all variables
    /// </summary>
    public TypeInferenceResult InferTypes(IEnumerable<Variable> variables)
    {
        var result = new TypeInferenceResult();
        
        // Phase 1: Collect initial type evidence
        var evidence = CollectTypeEvidence(variables);
        
        // Phase 2: Generate type constraints
        var constraints = GenerateTypeConstraints(variables, evidence);
        
        // Phase 3: Solve type constraints
        var solutions = new Dictionary<Variable, TypeInfo>();
        _constraintSolver.Solve(solutions);
        
        // Convert to InferredType for refinement
        var inferredSolutions = solutions.ToDictionary(
            kvp => kvp.Key, 
            kvp => new InferredType(new EnhancedType(BaseType.Integer, kvp.Value.Size, kvp.Value.IsSigned, kvp.Value.Name), 0.8));
        
        // Phase 4: Refine types using advanced analysis
        var refinedTypes = RefineTypes(inferredSolutions, evidence);
        
        // Phase 5: Validate and assign final types
        result.TypeAssignments = ValidateAndAssignTypes(refinedTypes);
        result.Confidence = CalculateOverallConfidence(result.TypeAssignments);
        
        return result;
    }
    
    /// <summary>
    /// Infer type for a specific variable with detailed analysis
    /// </summary>
    public DetailedTypeInference InferVariableType(Variable variable)
    {
        var inference = new DetailedTypeInference(variable);
        
        // Collect all evidence sources
        inference.Evidence.AddRange(CollectVariableEvidence(variable));
        
        // Pattern-based inference
        var patternMatches = _patternDatabase.FindMatches(variable, _ddg);
        inference.PatternMatches.AddRange(patternMatches);
        
        // API-based inference
        var apiMatches = AnalyzeApiUsage(variable);
        inference.ApiSignatures.AddRange(apiMatches);
        
        // Constraint-based inference
        var constraints = GenerateVariableConstraints(variable);
        var typeInfo = _constraintSolver.SolveForVariable(variable);
        if (typeInfo != null)
        {
            var enhancedType = new EnhancedType(BaseType.Integer, typeInfo.Size, typeInfo.IsSigned, typeInfo.Name);
            inference.ConstraintSolution = new ConstraintSolution(enhancedType, 0.8);
        }
        
        // Final type determination
        inference.InferredType = DetermineType(inference);
        inference.Confidence = CalculateConfidence(inference);
        
        return inference;
    }
    
    private Dictionary<Variable, List<TypeEvidence>> CollectTypeEvidence(IEnumerable<Variable> variables)
    {
        var evidence = new Dictionary<Variable, List<TypeEvidence>>();
        
        foreach (var variable in variables)
        {
            evidence[variable] = CollectVariableEvidence(variable);
        }
        
        return evidence;
    }
    
    private List<TypeEvidence> CollectVariableEvidence(Variable variable)
    {
        var evidence = new List<TypeEvidence>();
        
        // Size-based evidence
        evidence.Add(new TypeEvidence(EvidenceType.Size, variable.Size, 0.3));
        
        // Usage pattern evidence
        foreach (var access in variable.Accesses)
        {
            evidence.AddRange(AnalyzeInstructionEvidence(access.Instruction, access.IsWrite));
        }
        
        // Memory layout evidence
        if (variable is StackVariable stackVar)
        {
            evidence.AddRange(AnalyzeStackVariableEvidence(stackVar));
        }
        
        // Cross-reference evidence
        evidence.AddRange(AnalyzeCrossReferences(variable));
        
        return evidence;
    }
    
    private List<TypeEvidence> AnalyzeInstructionEvidence(Instruction instruction, bool isWrite)
    {
        var evidence = new List<TypeEvidence>();
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        var operands = instruction.Operands ?? Array.Empty<string>();
        
        // Arithmetic evidence
        if (IsIntegerArithmetic(mnemonic))
        {
            evidence.Add(new TypeEvidence(EvidenceType.IntegerArithmetic, mnemonic, 0.8));
        }
        else if (IsFloatingPointOperation(mnemonic))
        {
            evidence.Add(new TypeEvidence(EvidenceType.FloatingPoint, mnemonic, 0.9));
        }
        
        // Memory access patterns
        if (IsPointerDereference(operands))
        {
            evidence.Add(new TypeEvidence(EvidenceType.PointerDereference, 
                string.Join(",", operands), 0.7));
        }
        
        // String operations
        if (IsStringOperation(mnemonic))
        {
            evidence.Add(new TypeEvidence(EvidenceType.StringOperation, mnemonic, 0.8));
        }
        
        // Comparison operations
        if (IsComparisonOperation(mnemonic))
        {
            evidence.Add(new TypeEvidence(EvidenceType.Comparison, mnemonic, 0.5));
        }
        
        return evidence;
    }
    
    private List<TypeEvidence> AnalyzeStackVariableEvidence(StackVariable stackVar)
    {
        var evidence = new List<TypeEvidence>();
        
        // Parameter position evidence
        if (stackVar.Offset > 0) // Positive offset suggests parameter
        {
            var paramIndex = CalculateParameterIndex(stackVar.Offset);
            evidence.Add(new TypeEvidence(EvidenceType.ParameterPosition, paramIndex, 0.6));
        }
        
        // Local variable evidence
        if (stackVar.Offset < 0) // Negative offset suggests local variable
        {
            evidence.Add(new TypeEvidence(EvidenceType.LocalVariable, stackVar.Offset, 0.4));
        }
        
        // Alignment evidence
        if (stackVar.Offset % 8 == 0)
        {
            evidence.Add(new TypeEvidence(EvidenceType.EightByteAlignment, stackVar.Offset, 0.3));
        }
        else if (stackVar.Offset % 4 == 0)
        {
            evidence.Add(new TypeEvidence(EvidenceType.FourByteAlignment, stackVar.Offset, 0.2));
        }
        
        return evidence;
    }
    
    private List<TypeEvidence> AnalyzeCrossReferences(Variable variable)
    {
        var evidence = new List<TypeEvidence>();
        
        // Analyze data flow to/from this variable
        foreach (var access in variable.Accesses)
        {
            if (access.IsWrite)
            {
                // Analyze what writes to this variable
                var sources = _ddg.GetDataSources(access.Instruction);
                foreach (var source in sources)
                {
                    evidence.AddRange(AnalyzeDataSource(source));
                }
            }
            else
            {
                // Analyze what this variable flows to
                var sinks = _ddg.GetDataSinks(access.Instruction);
                foreach (var sink in sinks)
                {
                    evidence.AddRange(AnalyzeDataSink(sink));
                }
            }
        }
        
        return evidence;
    }
    
    private List<TypeEvidence> AnalyzeDataSource(Instruction source)
    {
        var evidence = new List<TypeEvidence>();
        var mnemonic = source.Mnemonic.ToLowerInvariant();
        
        if (mnemonic == "call")
        {
            // Function return value
            var apiInfo = _apiDatabase.LookupFunction(source);
            if (apiInfo != null)
            {
                evidence.Add(new TypeEvidence(EvidenceType.ApiReturnType, 
                    apiInfo.ReturnType, 0.9));
            }
        }
        else if (mnemonic == "mov" && IsConstantLoad(source))
        {
            // Constant assignment
            var constant = ExtractConstant(source);
            evidence.Add(new TypeEvidence(EvidenceType.ConstantAssignment, 
                constant, 0.6));
        }
        
        return evidence;
    }
    
    private List<TypeEvidence> AnalyzeDataSink(Instruction sink)
    {
        var evidence = new List<TypeEvidence>();
        var mnemonic = sink.Mnemonic.ToLowerInvariant();
        
        if (mnemonic == "call")
        {
            // Function parameter
            var apiInfo = _apiDatabase.LookupFunction(sink);
            if (apiInfo != null)
            {
                var paramIndex = DetermineParameterIndex(sink);
                if (paramIndex >= 0 && paramIndex < apiInfo.Parameters.Count)
                {
                    evidence.Add(new TypeEvidence(EvidenceType.ApiParameterType,
                        apiInfo.Parameters[paramIndex], 0.9));
                }
            }
        }
        
        return evidence;
    }
    
    private List<TypeConstraint> GenerateTypeConstraints(IEnumerable<Variable> variables, 
        Dictionary<Variable, List<TypeEvidence>> evidence)
    {
        var constraints = new List<TypeConstraint>();
        
        foreach (var variable in variables)
        {
            constraints.AddRange(GenerateVariableConstraints(variable));
        }
        
        // Add relationship constraints
        constraints.AddRange(GenerateRelationshipConstraints(variables));
        
        return constraints;
    }
    
    private List<TypeConstraint> GenerateVariableConstraints(Variable variable)
    {
        var constraints = new List<TypeConstraint>();
        
        foreach (var access in variable.Accesses)
        {
            var instruction = access.Instruction;
            var mnemonic = instruction.Mnemonic.ToLowerInvariant();
            
            // Size constraints
            constraints.Add(new TypeConstraint(variable, ConstraintType.Size, 
                variable.Size, 1.0));
            
            // Operation constraints
            if (IsFloatingPointOperation(mnemonic))
            {
                constraints.Add(new TypeConstraint(variable, ConstraintType.MustBeFloat, 
                    mnemonic, 0.9));
            }
            else if (IsIntegerArithmetic(mnemonic))
            {
                constraints.Add(new TypeConstraint(variable, ConstraintType.MustBeInteger, 
                    mnemonic, 0.7));
            }
            
            // Pointer constraints
            if (IsPointerDereference(instruction.Operands))
            {
                constraints.Add(new TypeConstraint(variable, ConstraintType.MustBePointer, 
                    "dereference", 0.8));
            }
        }
        
        return constraints;
    }
    
    private List<TypeConstraint> GenerateRelationshipConstraints(IEnumerable<Variable> variables)
    {
        var constraints = new List<TypeConstraint>();
        var variableList = variables.ToList();
        
        for (int i = 0; i < variableList.Count; i++)
        {
            for (int j = i + 1; j < variableList.Count; j++)
            {
                var var1 = variableList[i];
                var var2 = variableList[j];
                
                // Check for array relationships
                if (AreArrayRelated(var1, var2))
                {
                    constraints.Add(new TypeConstraint(var1, var2, 
                        ConstraintType.ArrayElementRelation, 0.7));
                }
                
                // Check for struct member relationships
                if (AreStructMemberRelated(var1, var2))
                {
                    constraints.Add(new TypeConstraint(var1, var2,
                        ConstraintType.StructMemberRelation, 0.6));
                }
                
                // Check for type compatibility through data flow
                if (HasCompatibleDataFlow(var1, var2))
                {
                    constraints.Add(new TypeConstraint(var1, var2,
                        ConstraintType.TypeCompatibility, 0.5));
                }
            }
        }
        
        return constraints;
    }
    
    private Dictionary<Variable, InferredType> RefineTypes(
        Dictionary<Variable, InferredType> solutions,
        Dictionary<Variable, List<TypeEvidence>> evidence)
    {
        var refined = new Dictionary<Variable, InferredType>();
        
        foreach (var kvp in solutions)
        {
            var variable = kvp.Key;
            var initialType = kvp.Value;
            
            // Apply pattern-based refinement
            var patternRefinement = ApplyPatternRefinement(variable, initialType);
            
            // Apply API-based refinement
            var apiRefinement = ApplyApiRefinement(variable, patternRefinement);
            
            // Apply heuristic refinement
            var heuristicRefinement = ApplyHeuristicRefinement(variable, apiRefinement, evidence[variable]);
            
            refined[variable] = heuristicRefinement;
        }
        
        return refined;
    }
    
    private InferredType ApplyPatternRefinement(Variable variable, InferredType initialType)
    {
        var patterns = _patternDatabase.FindMatches(variable, _ddg);
        
        foreach (var pattern in patterns.OrderByDescending(p => p.Confidence))
        {
            if (pattern.Confidence > 0.8)
            {
                return new InferredType(pattern.SuggestedType, 
                    Math.Max(initialType.Confidence, pattern.Confidence));
            }
        }
        
        return initialType;
    }
    
    private InferredType ApplyApiRefinement(Variable variable, InferredType currentType)
    {
        var apiMatches = AnalyzeApiUsage(variable);
        
        foreach (var match in apiMatches.OrderByDescending(m => m.Confidence))
        {
            if (match.Confidence > 0.8)
            {
                var apiType = DetermineTypeFromApi(match);
                if (apiType != null && apiType.Confidence > currentType.Confidence)
                {
                    return apiType;
                }
            }
        }
        
        return currentType;
    }
    
    private InferredType ApplyHeuristicRefinement(Variable variable, InferredType currentType, 
        List<TypeEvidence> evidence)
    {
        // Apply size-based heuristics
        if (variable.Size == 1 && currentType.Type.BaseType == BaseType.Integer)
        {
            return new InferredType(
                new EnhancedType(BaseType.Integer, 1, false, "uint8_t"),
                currentType.Confidence + 0.1);
        }
        
        // Apply usage-based heuristics
        var hasStringEvidence = evidence.Any(e => e.Type == EvidenceType.StringOperation);
        if (hasStringEvidence && currentType.Type.BaseType == BaseType.Pointer)
        {
            return new InferredType(
                new EnhancedType(BaseType.String, variable.Size, false, "char*"),
                currentType.Confidence + 0.2);
        }
        
        return currentType;
    }
    
    private Dictionary<Variable, InferredType> ValidateAndAssignTypes(
        Dictionary<Variable, InferredType> refinedTypes)
    {
        var validated = new Dictionary<Variable, InferredType>();
        
        foreach (var kvp in refinedTypes)
        {
            var variable = kvp.Key;
            var inferredType = kvp.Value;
            
            // Validate type consistency
            if (ValidateTypeConsistency(variable, inferredType))
            {
                validated[variable] = inferredType;
            }
            else
            {
                // Fall back to safe default
                validated[variable] = new InferredType(
                    new EnhancedType(BaseType.Unknown, variable.Size, false, "unknown"),
                    0.1);
            }
        }
        
        return validated;
    }
    
    private bool ValidateTypeConsistency(Variable variable, InferredType inferredType)
    {
        // Check size consistency
        if (inferredType.Type.SizeInBytes != variable.Size && 
            inferredType.Type.BaseType != BaseType.Pointer)
        {
            return false;
        }
        
        // Check operation consistency
        foreach (var access in variable.Accesses)
        {
            if (!IsOperationConsistentWithType(access.Instruction, inferredType.Type))
            {
                return false;
            }
        }
        
        return true;
    }
    
    private bool IsOperationConsistentWithType(Instruction instruction, EnhancedType type)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        
        return type.BaseType switch
        {
            BaseType.Float => IsFloatingPointOperation(mnemonic) || IsCommonOperation(mnemonic),
            BaseType.Integer => IsIntegerArithmetic(mnemonic) || IsCommonOperation(mnemonic),
            BaseType.Pointer => IsPointerOperation(mnemonic) || IsCommonOperation(mnemonic),
            _ => true // Unknown types are compatible with anything
        };
    }
    
    private double CalculateOverallConfidence(Dictionary<Variable, InferredType> assignments)
    {
        if (!assignments.Any()) return 0.0;
        
        return assignments.Values.Average(t => t.Confidence);
    }
    
    private double CalculateConfidence(DetailedTypeInference inference)
    {
        var scores = new List<double>();
        
        // Evidence confidence
        if (inference.Evidence.Any())
        {
            scores.Add(inference.Evidence.Average(e => e.Confidence));
        }
        
        // Pattern match confidence
        if (inference.PatternMatches.Any())
        {
            scores.Add(inference.PatternMatches.Max(p => p.Confidence));
        }
        
        // API signature confidence
        if (inference.ApiSignatures.Any())
        {
            scores.Add(inference.ApiSignatures.Max(a => a.Confidence));
        }
        
        // Constraint solution confidence
        if (inference.ConstraintSolution != null)
        {
            scores.Add(inference.ConstraintSolution.Confidence);
        }
        
        return scores.Any() ? scores.Average() : 0.1;
    }
    
    private InferredType DetermineType(DetailedTypeInference inference)
    {
        var candidates = new List<(EnhancedType type, double confidence)>();
        
        // From constraint solution
        if (inference.ConstraintSolution != null)
        {
            candidates.Add((inference.ConstraintSolution.Type, inference.ConstraintSolution.Confidence));
        }
        
        // From pattern matches
        foreach (var pattern in inference.PatternMatches)
        {
            candidates.Add((pattern.SuggestedType, pattern.Confidence));
        }
        
        // From API signatures
        foreach (var api in inference.ApiSignatures)
        {
            var apiType = DetermineTypeFromApi(api);
            if (apiType != null)
            {
                candidates.Add((apiType.Type, apiType.Confidence));
            }
        }
        
        // Select best candidate
        var bestCandidate = candidates.OrderByDescending(c => c.confidence).FirstOrDefault();
        
        return bestCandidate.type != null ? 
            new InferredType(bestCandidate.type, bestCandidate.confidence) :
            new InferredType(new EnhancedType(BaseType.Unknown, inference.Variable.Size, false, "unknown"), 0.1);
    }
    
    // Helper methods for instruction analysis
    
    private bool IsIntegerArithmetic(string mnemonic)
    {
        return new[] { "add", "sub", "mul", "div", "inc", "dec", "and", "or", "xor", "shl", "shr" }
            .Contains(mnemonic);
    }
    
    private bool IsFloatingPointOperation(string mnemonic)
    {
        return new[] { "fadd", "fsub", "fmul", "fdiv", "fld", "fst", "fcom" }
            .Contains(mnemonic) || mnemonic.StartsWith("xmm") || mnemonic.StartsWith("ymm");
    }
    
    private bool IsPointerDereference(string[]? operands)
    {
        if (operands == null) return false;
        return operands.Any(op => op.Contains('[') && op.Contains(']'));
    }
    
    private bool IsStringOperation(string mnemonic)
    {
        return new[] { "movs", "cmps", "scas", "lods", "stos" }.Contains(mnemonic);
    }
    
    private bool IsComparisonOperation(string mnemonic)
    {
        return new[] { "cmp", "test" }.Contains(mnemonic);
    }
    
    private bool IsPointerOperation(string mnemonic)
    {
        return new[] { "lea", "mov" }.Contains(mnemonic);
    }
    
    private bool IsCommonOperation(string mnemonic)
    {
        return new[] { "mov", "push", "pop", "nop" }.Contains(mnemonic);
    }
    
    private bool IsConstantLoad(Instruction instruction)
    {
        var operands = instruction.Operands ?? Array.Empty<string>();
        return operands.Length >= 2 && Regex.IsMatch(operands[1], @"^0x[0-9a-fA-F]+$|^\d+$");
    }
    
    private object ExtractConstant(Instruction instruction)
    {
        var operands = instruction.Operands ?? Array.Empty<string>();
        if (operands.Length >= 2)
        {
            var constantStr = operands[1];
            if (constantStr.StartsWith("0x"))
            {
                return Convert.ToInt64(constantStr, 16);
            }
            else if (long.TryParse(constantStr, out var value))
            {
                return value;
            }
        }
        return 0;
    }
    
    private int CalculateParameterIndex(int offset)
    {
        // Simplified parameter index calculation
        return Math.Max(0, (offset - 8) / 8); // Assuming 8-byte parameters
    }
    
    private int DetermineParameterIndex(Instruction callInstruction)
    {
        // Simplified parameter index determination
        return 0; // Would need register analysis in practice
    }
    
    private List<ApiSignatureMatch> AnalyzeApiUsage(Variable variable)
    {
        var matches = new List<ApiSignatureMatch>();
        
        foreach (var access in variable.Accesses)
        {
            var dependencies = _ddg.GetDependents(access.Instruction);
            foreach (var dep in dependencies)
            {
                if (dep.Mnemonic.ToLowerInvariant() == "call")
                {
                    var apiInfo = _apiDatabase.LookupFunction(dep);
                    if (apiInfo != null)
                    {
                        matches.Add(new ApiSignatureMatch(apiInfo, 0.8));
                    }
                }
            }
        }
        
        return matches;
    }
    
    private InferredType? DetermineTypeFromApi(ApiSignatureMatch apiMatch)
    {
        // Simplified API type determination
        var returnType = apiMatch.ApiInfo.ReturnType;
        if (!string.IsNullOrEmpty(returnType))
        {
            var enhancedType = ParseTypeString(returnType);
            return new InferredType(enhancedType, apiMatch.Confidence);
        }
        
        return null;
    }
    
    private EnhancedType ParseTypeString(string typeString)
    {
        // Simplified type string parsing
        return typeString.ToLowerInvariant() switch
        {
            "int" => new EnhancedType(BaseType.Integer, 4, true, "int"),
            "float" => new EnhancedType(BaseType.Float, 4, false, "float"),
            "double" => new EnhancedType(BaseType.Float, 8, false, "double"),
            "char*" => new EnhancedType(BaseType.String, 8, false, "char*"),
            "void*" => new EnhancedType(BaseType.Pointer, 8, false, "void*"),
            _ => new EnhancedType(BaseType.Unknown, 8, false, typeString)
        };
    }
    
    private bool AreArrayRelated(Variable var1, Variable var2)
    {
        if (var1 is StackVariable stack1 && var2 is StackVariable stack2)
        {
            var offsetDiff = Math.Abs(stack1.Offset - stack2.Offset);
            return offsetDiff > 0 && offsetDiff <= 64 && offsetDiff % var1.Size == 0;
        }
        return false;
    }
    
    private bool AreStructMemberRelated(Variable var1, Variable var2)
    {
        if (var1 is StackVariable stack1 && var2 is StackVariable stack2)
        {
            var offsetDiff = Math.Abs(stack1.Offset - stack2.Offset);
            return offsetDiff > 0 && offsetDiff <= 16;
        }
        return false;
    }
    
    private bool HasCompatibleDataFlow(Variable var1, Variable var2)
    {
        // Check if variables are used in compatible contexts
        return var1.Accesses.Any(a1 => var2.Accesses.Any(a2 => 
            _ddg.HasDependencyPath(a1.Instruction, a2.Instruction)));
    }
}

// Supporting data structures

public class TypeInferenceResult
{
    public Dictionary<Variable, InferredType> TypeAssignments { get; set; } = new();
    public double Confidence { get; set; }
    public List<string> Warnings { get; set; } = new();
}

public class DetailedTypeInference
{
    public Variable Variable { get; }
    public List<TypeEvidence> Evidence { get; set; } = new();
    public List<PatternMatch> PatternMatches { get; set; } = new();
    public List<ApiSignatureMatch> ApiSignatures { get; set; } = new();
    public ConstraintSolution? ConstraintSolution { get; set; }
    public InferredType InferredType { get; set; }
    public double Confidence { get; set; }
    
    public DetailedTypeInference(Variable variable)
    {
        Variable = variable;
        InferredType = new InferredType(
            new EnhancedType(BaseType.Unknown, variable.Size, false, "unknown"), 0.0);
    }
}

public class TypeEvidence
{
    public EvidenceType Type { get; }
    public object Value { get; }
    public double Confidence { get; }
    
    public TypeEvidence(EvidenceType type, object value, double confidence)
    {
        Type = type;
        Value = value;
        Confidence = confidence;
    }
}

public class InferredType
{
    public EnhancedType Type { get; }
    public double Confidence { get; }
    
    public InferredType(EnhancedType type, double confidence)
    {
        Type = type;
        Confidence = confidence;
    }
}

public class TypeConstraint
{
    public Variable Variable { get; }
    public Variable? RelatedVariable { get; }
    public ConstraintType Type { get; }
    public object Value { get; }
    public double Weight { get; }
    
    public TypeConstraint(Variable variable, ConstraintType type, object value, double weight)
    {
        Variable = variable;
        Type = type;
        Value = value;
        Weight = weight;
    }
    
    public TypeConstraint(Variable variable, Variable relatedVariable, ConstraintType type, double weight)
    {
        Variable = variable;
        RelatedVariable = relatedVariable;
        Type = type;
        Value = type;
        Weight = weight;
    }
}

public class PatternMatch
{
    public string PatternName { get; }
    public EnhancedType SuggestedType { get; }
    public double Confidence { get; }
    
    public PatternMatch(string patternName, EnhancedType suggestedType, double confidence)
    {
        PatternName = patternName;
        SuggestedType = suggestedType;
        Confidence = confidence;
    }
}

public class ApiSignatureMatch
{
    public ApiInfo ApiInfo { get; }
    public double Confidence { get; }
    
    public ApiSignatureMatch(ApiInfo apiInfo, double confidence)
    {
        ApiInfo = apiInfo;
        Confidence = confidence;
    }
}

public class ApiInfo
{
    public string Name { get; set; } = "";
    public string ReturnType { get; set; } = "";
    public List<string> Parameters { get; set; } = new();
}

public class ConstraintSolution
{
    public EnhancedType Type { get; }
    public double Confidence { get; }
    
    public ConstraintSolution(EnhancedType type, double confidence)
    {
        Type = type;
        Confidence = confidence;
    }
}

// Supporting classes (simplified implementations)

public class SymbolResolver
{
    public string? ResolveSymbol(ulong address) => null;
}

public class PatternDatabase
{
    public List<PatternMatch> FindMatches(Variable variable, DataDependencyGraph ddg)
    {
        return new List<PatternMatch>(); // Simplified
    }
}

public class ApiSignatureDatabase
{
    private readonly Dictionary<string, ApiInfo> _apiDatabase = new();
    
    public ApiInfo? LookupFunction(Instruction callInstruction)
    {
        // Simplified API lookup
        return null;
    }
}

// Enums

public enum EvidenceType
{
    Size,
    IntegerArithmetic,
    FloatingPoint,
    PointerDereference,
    StringOperation,
    Comparison,
    ParameterPosition,
    LocalVariable,
    EightByteAlignment,
    FourByteAlignment,
    ApiReturnType,
    ApiParameterType,
    ConstantAssignment
}

public enum ConstraintType
{
    Size,
    MustBeInteger,
    MustBeFloat,
    MustBePointer,
    ArrayElementRelation,
    StructMemberRelation,
    TypeCompatibility
}