using Microsoft.Extensions.Logging;
using SharpAngr.Core.Loading;

namespace SharpAngr.Core.Analysis;

/// <summary>
/// Interface for managing analysis tasks and coordination
/// </summary>
public interface IAnalysisManager
{
    /// <summary>
    /// Get or create an analysis of the specified type
    /// </summary>
    T GetOrCreateAnalysis<T>() where T : class, IAnalysis, new();
    
    /// <summary>
    /// Register a custom analysis instance
    /// </summary>
    void RegisterAnalysis<T>(T analysis) where T : class, IAnalysis;
    
    /// <summary>
    /// Get an existing analysis of the specified type
    /// </summary>
    T? GetAnalysis<T>() where T : class, IAnalysis;
    
    /// <summary>
    /// Clear all cached analyses
    /// </summary>
    void ClearCache();
    
    /// <summary>
    /// Check if an analysis of the specified type exists
    /// </summary>
    bool HasAnalysis<T>() where T : class, IAnalysis;
}

/// <summary>
/// Default implementation of analysis manager
/// </summary>
public class AnalysisManager : IAnalysisManager
{
    private readonly ILogger<AnalysisManager>? _logger;
    private readonly Dictionary<Type, IAnalysis> _analyses;
    private readonly object _lock = new object();

    public AnalysisManager(ILogger<AnalysisManager>? logger = null)
    {
        _logger = logger;
        _analyses = new Dictionary<Type, IAnalysis>();
    }

    public T GetOrCreateAnalysis<T>() where T : class, IAnalysis, new()
    {
        lock (_lock)
        {
            var type = typeof(T);
            if (_analyses.TryGetValue(type, out var existing))
            {
                return (T)existing;
            }

            var newAnalysis = new T();
            _analyses[type] = newAnalysis;
            if (_logger != null)
                _logger.LogDebug("Created new analysis: {AnalysisType}", type.Name);
            return newAnalysis;
        }
    }

    public void RegisterAnalysis<T>(T analysis) where T : class, IAnalysis
    {
        if (analysis == null)
            throw new ArgumentNullException(nameof(analysis));

        lock (_lock)
        {
            var type = typeof(T);
            _analyses[type] = analysis;
            if (_logger != null)
                _logger.LogDebug("Registered analysis: {AnalysisType}", type.Name);
        }
    }

    public T? GetAnalysis<T>() where T : class, IAnalysis
    {
        lock (_lock)
        {
            var type = typeof(T);
            return _analyses.TryGetValue(type, out var analysis) ? (T)analysis : null;
        }
    }

    public void ClearCache()
    {
        lock (_lock)
        {
            _analyses.Clear();
            Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(_logger, "Cleared analysis cache");
        }
    }

    public bool HasAnalysis<T>() where T : class, IAnalysis
    {
        lock (_lock)
        {
            return _analyses.ContainsKey(typeof(T));
        }
    }
}