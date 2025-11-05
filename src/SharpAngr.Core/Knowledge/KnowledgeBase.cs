using Microsoft.Extensions.Logging;
using SharpAngr.Core.Loading;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.DataFlow;

namespace SharpAngr.Core.Knowledge;

/// <summary>
/// Central repository for analysis information and facts about the binary.
/// Similar to angr's KnowledgeBase, this stores accumulated knowledge from various analyses.
/// </summary>
public class KnowledgeBase : IDisposable
{
    private readonly ILogger<KnowledgeBase>? _logger;
    private readonly Dictionary<string, object> _facts;
    private readonly Dictionary<ulong, FunctionMetadata> _functions;
    private readonly Dictionary<ulong, VariableMetadata> _variables;
    private readonly Dictionary<string, AnalysisMetadata> _analyses;

    public KnowledgeBase(ILogger<KnowledgeBase>? logger = null)
    {
        _logger = logger;
        _facts = new Dictionary<string, object>();
        _functions = new Dictionary<ulong, FunctionMetadata>();
        _variables = new Dictionary<ulong, VariableMetadata>();
        _analyses = new Dictionary<string, AnalysisMetadata>();
    }

    /// <summary>
    /// All known functions indexed by address
    /// </summary>
    public IReadOnlyDictionary<ulong, FunctionMetadata> Functions => _functions;

    /// <summary>
    /// All known variables indexed by address
    /// </summary>
    public IReadOnlyDictionary<ulong, VariableMetadata> Variables => _variables;

    /// <summary>
    /// Analysis metadata indexed by analysis name
    /// </summary>
    public IReadOnlyDictionary<string, AnalysisMetadata> Analyses => _analyses;

    /// <summary>
    /// Store a fact in the knowledge base
    /// </summary>
    public void SetFact<T>(string key, T value) where T : notnull
    {
        _facts[key] = value;
        if (_logger != null) Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(_logger, "Stored fact: {Key} = {Value}", key, value);
    }

    /// <summary>
    /// Retrieve a fact from the knowledge base
    /// </summary>
    public T? GetFact<T>(string key) where T : class
    {
        if (_facts.TryGetValue(key, out var value) && value is T typedValue)
        {
            return typedValue;
        }
        return null;
    }

    /// <summary>
    /// Check if a fact exists
    /// </summary>
    public bool HasFact(string key)
    {
        return _facts.ContainsKey(key);
    }

    /// <summary>
    /// Add or update function metadata
    /// </summary>
    public void AddFunction(ulong address, FunctionMetadata metadata)
    {
        _functions[address] = metadata;
        if (_logger != null) Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(_logger, "Added function metadata for 0x{Address:X}", address);
    }

    /// <summary>
    /// Get function metadata by address
    /// </summary>
    public FunctionMetadata? GetFunction(ulong address)
    {
        return _functions.TryGetValue(address, out var metadata) ? metadata : null;
    }

    /// <summary>
    /// Add or update variable metadata
    /// </summary>
    public void AddVariable(ulong address, VariableMetadata metadata)
    {
        _variables[address] = metadata;
        if (_logger != null) Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(_logger, "Added variable metadata for 0x{Address:X}", address);
    }

    /// <summary>
    /// Get variable metadata by address
    /// </summary>
    public VariableMetadata? GetVariable(ulong address)
    {
        return _variables.TryGetValue(address, out var metadata) ? metadata : null;
    }

    /// <summary>
    /// Record analysis metadata
    /// </summary>
    public void RecordAnalysis(string analysisName, AnalysisMetadata metadata)
    {
        _analyses[analysisName] = metadata;
        if (_logger != null) Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(_logger, "Recorded analysis metadata for {AnalysisName}", analysisName);
    }

    /// <summary>
    /// Get analysis metadata
    /// </summary>
    public AnalysisMetadata? GetAnalysis(string analysisName)
    {
        return _analyses.TryGetValue(analysisName, out var metadata) ? metadata : null;
    }

    /// <summary>
    /// Clear all stored knowledge
    /// </summary>
    public void Clear()
    {
        _facts.Clear();
        _functions.Clear();
        _variables.Clear();
        _analyses.Clear();
        if (_logger != null) Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(_logger, "Cleared all knowledge base data");
    }

    /// <summary>
    /// Get all fact keys
    /// </summary>
    public IEnumerable<string> GetFactKeys()
    {
        return _facts.Keys;
    }

    /// <summary>
    /// Export knowledge base to dictionary for serialization
    /// </summary>
    public Dictionary<string, object> Export()
    {
        return new Dictionary<string, object>
        {
            ["facts"] = new Dictionary<string, object>(_facts),
            ["functions"] = _functions.ToDictionary(kvp => kvp.Key.ToString("X"), kvp => kvp.Value),
            ["variables"] = _variables.ToDictionary(kvp => kvp.Key.ToString("X"), kvp => kvp.Value),
            ["analyses"] = new Dictionary<string, AnalysisMetadata>(_analyses)
        };
    }

    public void Dispose()
    {
        Clear();
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// Metadata about a function stored in the knowledge base
/// </summary>
public record FunctionMetadata(
    ulong Address,
    string? Name,
    ulong Size,
    int BasicBlockCount,
    int ParameterCount,
    string? ReturnType,
    List<string> ParameterTypes,
    bool IsLibraryFunction,
    DateTime AnalyzedAt)
{
    /// <summary>
    /// Function signature as a string
    /// </summary>
    public string Signature => $"{ReturnType ?? "void"} {Name ?? $"sub_{Address:X}"}({string.Join(", ", ParameterTypes)})";
}

/// <summary>
/// Metadata about a variable stored in the knowledge base
/// </summary>
public record VariableMetadata(
    ulong Address,
    string? Name,
    string Type,
    int Size,
    bool IsGlobal,
    bool IsPointer,
    ulong? PointsTo,
    DateTime AnalyzedAt)
{
    /// <summary>
    /// Variable declaration as a string
    /// </summary>
    public string Declaration => $"{Type} {Name ?? $"var_{Address:X}"}";
}

/// <summary>
/// Metadata about an analysis run stored in the knowledge base
/// </summary>
public record AnalysisMetadata(
    string Name,
    TimeSpan Duration,
    bool Success,
    string? ErrorMessage,
    Dictionary<string, object> Results,
    DateTime StartTime,
    DateTime EndTime)
{
    /// <summary>
    /// Whether the analysis completed successfully
    /// </summary>
    public bool IsComplete => Success && ErrorMessage == null;
}