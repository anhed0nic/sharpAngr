using Microsoft.Extensions.Logging;

namespace SharpAngr.Core.Analysis;

/// <summary>
/// Base interface for all analyses in SharpAngr
/// </summary>
public interface IAnalysis
{
    /// <summary>
    /// Name of this analysis
    /// </summary>
    string Name { get; }
    
    /// <summary>
    /// Whether this analysis has completed successfully
    /// </summary>
    bool IsCompleted { get; }
    
    /// <summary>
    /// Any error that occurred during analysis
    /// </summary>
    Exception? Error { get; }
    
    /// <summary>
    /// Initialize the analysis with required dependencies
    /// </summary>
    void Initialize(IServiceProvider serviceProvider);
    
    /// <summary>
    /// Reset the analysis to initial state
    /// </summary>
    void Reset();
}

/// <summary>
/// Base implementation for analyses
/// </summary>
public abstract class BaseAnalysis : IAnalysis
{
    protected ILogger? Logger { get; private set; }
    protected IServiceProvider? ServiceProvider { get; private set; }

    public virtual string Name => GetType().Name;
    public bool IsCompleted { get; protected set; }
    public Exception? Error { get; protected set; }

    public virtual void Initialize(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
        Logger = serviceProvider.GetService(typeof(ILogger<>).MakeGenericType(GetType())) as ILogger;
    }

    public virtual void Reset()
    {
        IsCompleted = false;
        Error = null;
    }

    protected void SetCompleted()
    {
        IsCompleted = true;
        Error = null;
    }

    protected void SetError(Exception error)
    {
        IsCompleted = false;
        Error = error;
        Logger?.LogError(error, "Analysis {AnalysisName} failed", Name);
    }
}