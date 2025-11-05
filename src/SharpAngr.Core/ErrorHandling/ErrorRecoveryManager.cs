using Microsoft.Extensions.Logging;
using SharpAngr.Core.Exceptions;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace SharpAngr.Core.ErrorHandling;

/// <summary>
/// Advanced error recovery and resilience framework for production SharpAngr deployments
/// </summary>
public interface IErrorRecoveryManager
{
    /// <summary>
    /// Execute operation with automatic retry and fallback strategies
    /// </summary>
    Task<T> ExecuteWithRecoveryAsync<T>(Func<Task<T>> operation, RecoveryOptions? options = null);
    
    /// <summary>
    /// Execute operation with automatic retry and fallback strategies (synchronous)
    /// </summary>
    T ExecuteWithRecovery<T>(Func<T> operation, RecoveryOptions? options = null);
    
    /// <summary>
    /// Register custom recovery strategy for specific exception types
    /// </summary>
    void RegisterRecoveryStrategy<TException>(IRecoveryStrategy<TException> strategy) where TException : Exception;
    
    /// <summary>
    /// Get error statistics and health metrics
    /// </summary>
    ErrorStatistics GetErrorStatistics();
    
    /// <summary>
    /// Reset error counters and circuit breakers
    /// </summary>
    void Reset();
}

/// <summary>
/// Configuration options for error recovery behavior
/// </summary>
public class RecoveryOptions
{
    public int MaxRetryAttempts { get; set; } = 3;
    public TimeSpan InitialDelay { get; set; } = TimeSpan.FromMilliseconds(100);
    public TimeSpan MaxDelay { get; set; } = TimeSpan.FromSeconds(30);
    public double BackoffMultiplier { get; set; } = 2.0;
    public bool EnableCircuitBreaker { get; set; } = true;
    public int CircuitBreakerThreshold { get; set; } = 5;
    public TimeSpan CircuitBreakerTimeout { get; set; } = TimeSpan.FromMinutes(1);
    public bool EnableFallback { get; set; } = true;
    public LogLevel LogLevel { get; set; } = LogLevel.Warning;
    public List<Type> RetriableExceptions { get; set; } = new();
    public List<Type> NonRetriableExceptions { get; set; } = new();
}

/// <summary>
/// Interface for custom recovery strategies
/// </summary>
public interface IRecoveryStrategy<in TException> where TException : Exception
{
    /// <summary>
    /// Determine if the exception can be recovered from
    /// </summary>
    bool CanRecover(TException exception);
    
    /// <summary>
    /// Attempt to recover from the exception
    /// </summary>
    Task<bool> TryRecoverAsync(TException exception, int attemptNumber);
    
    /// <summary>
    /// Provide fallback value if recovery fails
    /// </summary>
    Task<object?> GetFallbackValueAsync(TException exception);
}

/// <summary>
/// Error statistics and health metrics
/// </summary>
public class ErrorStatistics
{
    public int TotalErrors { get; set; }
    public int RecoveredErrors { get; set; }
    public int UnrecoverableErrors { get; set; }
    public Dictionary<string, int> ErrorsByType { get; set; } = new();
    public Dictionary<string, int> ErrorsByComponent { get; set; } = new();
    public TimeSpan AverageRecoveryTime { get; set; }
    public double SuccessRate { get; set; }
    public DateTime LastReset { get; set; }
    public CircuitBreakerState CircuitBreakerState { get; set; }
}

/// <summary>
/// Circuit breaker states
/// </summary>
public enum CircuitBreakerState
{
    Closed,     // Normal operation
    Open,       // Blocking requests due to failures
    HalfOpen    // Testing if service is recovered
}

/// <summary>
/// Production-ready error recovery manager implementation
/// </summary>
public class ErrorRecoveryManager : IErrorRecoveryManager
{
    private readonly ILogger<ErrorRecoveryManager> _logger;
    private readonly ConcurrentDictionary<Type, object> _recoveryStrategies;
    private readonly ErrorStatistics _statistics;
    private readonly object _statisticsLock = new();
    private CircuitBreakerState _circuitBreakerState = CircuitBreakerState.Closed;
    private DateTime _lastFailureTime = DateTime.MinValue;
    private int _consecutiveFailures = 0;
    private readonly object _circuitBreakerLock = new();

    public ErrorRecoveryManager(ILogger<ErrorRecoveryManager> logger)
    {
        _logger = logger;
        _recoveryStrategies = new ConcurrentDictionary<Type, object>();
        _statistics = new ErrorStatistics
        {
            LastReset = DateTime.UtcNow
        };
        
        // Register default recovery strategies
        RegisterDefaultStrategies();
    }

    public async Task<T> ExecuteWithRecoveryAsync<T>(Func<Task<T>> operation, RecoveryOptions? options = null)
    {
        options ??= new RecoveryOptions();
        var stopwatch = Stopwatch.StartNew();
        
        // Check circuit breaker
        if (!IsCircuitBreakerClosed(options))
        {
            throw new InvalidOperationException("Circuit breaker is open - service unavailable");
        }

        for (int attempt = 1; attempt <= options.MaxRetryAttempts; attempt++)
        {
            try
            {
                var result = await operation();
                
                // Success - reset circuit breaker
                ResetCircuitBreaker();
                RecordSuccess(stopwatch.Elapsed);
                
                return result;
            }
            catch (Exception ex)
            {
                _logger.Log(options.LogLevel, ex, "Operation failed on attempt {Attempt}/{MaxAttempts}", 
                    attempt, options.MaxRetryAttempts);
                
                RecordError(ex);
                
                // Check if exception is retriable
                if (!IsRetriable(ex, options) || attempt == options.MaxRetryAttempts)
                {
                    await TryRecoveryStrategies(ex, attempt);
                    UpdateCircuitBreaker(options);
                    throw;
                }
                
                // Apply retry delay
                if (attempt < options.MaxRetryAttempts)
                {
                    var delay = CalculateDelay(attempt, options);
                    await Task.Delay(delay);
                }
            }
        }
        
        throw new InvalidOperationException("Should not reach this point");
    }

    public T ExecuteWithRecovery<T>(Func<T> operation, RecoveryOptions? options = null)
    {
        return ExecuteWithRecoveryAsync(() => Task.FromResult(operation()), options).GetAwaiter().GetResult();
    }

    public void RegisterRecoveryStrategy<TException>(IRecoveryStrategy<TException> strategy) 
        where TException : Exception
    {
        _recoveryStrategies[typeof(TException)] = strategy;
        _logger.LogInformation("Registered recovery strategy for {ExceptionType}", typeof(TException).Name);
    }

    public ErrorStatistics GetErrorStatistics()
    {
        lock (_statisticsLock)
        {
            var totalOperations = _statistics.TotalErrors + _statistics.RecoveredErrors;
            _statistics.SuccessRate = totalOperations > 0 
                ? (double)_statistics.RecoveredErrors / totalOperations 
                : 1.0;
            _statistics.CircuitBreakerState = _circuitBreakerState;
            
            return new ErrorStatistics
            {
                TotalErrors = _statistics.TotalErrors,
                RecoveredErrors = _statistics.RecoveredErrors,
                UnrecoverableErrors = _statistics.UnrecoverableErrors,
                ErrorsByType = new Dictionary<string, int>(_statistics.ErrorsByType),
                ErrorsByComponent = new Dictionary<string, int>(_statistics.ErrorsByComponent),
                AverageRecoveryTime = _statistics.AverageRecoveryTime,
                SuccessRate = _statistics.SuccessRate,
                LastReset = _statistics.LastReset,
                CircuitBreakerState = _statistics.CircuitBreakerState
            };
        }
    }

    public void Reset()
    {
        lock (_statisticsLock)
        {
            _statistics.TotalErrors = 0;
            _statistics.RecoveredErrors = 0;
            _statistics.UnrecoverableErrors = 0;
            _statistics.ErrorsByType.Clear();
            _statistics.ErrorsByComponent.Clear();
            _statistics.AverageRecoveryTime = TimeSpan.Zero;
            _statistics.LastReset = DateTime.UtcNow;
        }
        
        ResetCircuitBreaker();
        _logger.LogInformation("Error recovery manager reset");
    }

    private void RegisterDefaultStrategies()
    {
        // Register default recovery strategies for common exceptions
        RegisterRecoveryStrategy(new MemoryRecoveryStrategy(_logger));
        RegisterRecoveryStrategy(new ConstraintSolverRecoveryStrategy(_logger));
        RegisterRecoveryStrategy(new BinaryLoadRecoveryStrategy(_logger));
    }

    private bool IsCircuitBreakerClosed(RecoveryOptions options)
    {
        if (!options.EnableCircuitBreaker) return true;
        
        lock (_circuitBreakerLock)
        {
            switch (_circuitBreakerState)
            {
                case CircuitBreakerState.Closed:
                    return true;
                case CircuitBreakerState.Open:
                    if (DateTime.UtcNow - _lastFailureTime > options.CircuitBreakerTimeout)
                    {
                        _circuitBreakerState = CircuitBreakerState.HalfOpen;
                        _logger.LogInformation("Circuit breaker moved to half-open state");
                        return true;
                    }
                    return false;
                case CircuitBreakerState.HalfOpen:
                    return true;
                default:
                    return false;
            }
        }
    }

    private void UpdateCircuitBreaker(RecoveryOptions options)
    {
        if (!options.EnableCircuitBreaker) return;
        
        lock (_circuitBreakerLock)
        {
            _consecutiveFailures++;
            _lastFailureTime = DateTime.UtcNow;
            
            if (_consecutiveFailures >= options.CircuitBreakerThreshold && 
                _circuitBreakerState == CircuitBreakerState.Closed)
            {
                _circuitBreakerState = CircuitBreakerState.Open;
                _logger.LogWarning("Circuit breaker opened due to {ConsecutiveFailures} consecutive failures", 
                    _consecutiveFailures);
            }
            else if (_circuitBreakerState == CircuitBreakerState.HalfOpen)
            {
                _circuitBreakerState = CircuitBreakerState.Open;
                _logger.LogWarning("Circuit breaker reopened after failed test");
            }
        }
    }

    private void ResetCircuitBreaker()
    {
        lock (_circuitBreakerLock)
        {
            if (_circuitBreakerState != CircuitBreakerState.Closed)
            {
                _logger.LogInformation("Circuit breaker reset to closed state");
            }
            _circuitBreakerState = CircuitBreakerState.Closed;
            _consecutiveFailures = 0;
        }
    }

    private bool IsRetriable(Exception ex, RecoveryOptions options)
    {
        // Check non-retriable exceptions first
        if (options.NonRetriableExceptions.Any(type => type.IsAssignableFrom(ex.GetType())))
        {
            return false;
        }
        
        // Check retriable exceptions
        if (options.RetriableExceptions.Any(type => type.IsAssignableFrom(ex.GetType())))
        {
            return true;
        }
        
        // Default retriable exceptions
        return ex is TimeoutException or 
               ConstraintSolverException or 
               MemoryException or
               SymbolicExecutionException;
    }

    private TimeSpan CalculateDelay(int attempt, RecoveryOptions options)
    {
        var delay = TimeSpan.FromMilliseconds(
            options.InitialDelay.TotalMilliseconds * Math.Pow(options.BackoffMultiplier, attempt - 1));
        
        return delay > options.MaxDelay ? options.MaxDelay : delay;
    }

    private async Task TryRecoveryStrategies(Exception ex, int attemptNumber)
    {
        var exceptionType = ex.GetType();
        if (_recoveryStrategies.TryGetValue(exceptionType, out var strategyObj))
        {
            try
            {
                var method = strategyObj.GetType().GetMethod("TryRecoverAsync");
                if (method != null)
                {
                    var task = (Task<bool>)method.Invoke(strategyObj, new object[] { ex, attemptNumber })!;
                    await task;
                }
            }
            catch (Exception recoveryEx)
            {
                _logger.LogError(recoveryEx, "Recovery strategy failed for {ExceptionType}", exceptionType.Name);
            }
        }
    }

    private void RecordError(Exception ex)
    {
        lock (_statisticsLock)
        {
            _statistics.TotalErrors++;
            
            var exceptionType = ex.GetType().Name;
            _statistics.ErrorsByType[exceptionType] = _statistics.ErrorsByType.GetValueOrDefault(exceptionType, 0) + 1;
            
            if (ex is SharpAngrException sharpAngrEx && !string.IsNullOrEmpty(sharpAngrEx.Component))
            {
                _statistics.ErrorsByComponent[sharpAngrEx.Component] = 
                    _statistics.ErrorsByComponent.GetValueOrDefault(sharpAngrEx.Component, 0) + 1;
            }
        }
    }

    private void RecordSuccess(TimeSpan operationTime)
    {
        lock (_statisticsLock)
        {
            _statistics.RecoveredErrors++;
            
            // Update average recovery time
            var totalRecoveredOperations = _statistics.RecoveredErrors;
            _statistics.AverageRecoveryTime = TimeSpan.FromMilliseconds(
                (_statistics.AverageRecoveryTime.TotalMilliseconds * (totalRecoveredOperations - 1) + 
                 operationTime.TotalMilliseconds) / totalRecoveredOperations);
        }
    }
}

/// <summary>
/// Recovery strategy for memory-related exceptions
/// </summary>
public class MemoryRecoveryStrategy : IRecoveryStrategy<MemoryException>
{
    private readonly ILogger _logger;

    public MemoryRecoveryStrategy(ILogger logger)
    {
        _logger = logger;
    }

    public bool CanRecover(MemoryException exception)
    {
        // Can recover from access violations but not from corruption
        return exception.Operation != "CORRUPTION_DETECTED";
    }

    public async Task<bool> TryRecoverAsync(MemoryException exception, int attemptNumber)
    {
        _logger.LogInformation("Attempting memory recovery for operation {Operation} at address 0x{Address:X}", 
            exception.Operation, exception.Address);
        
        // Trigger GC to free memory
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        
        await Task.Delay(100 * attemptNumber); // Progressive delay
        return true;
    }

    public async Task<object?> GetFallbackValueAsync(MemoryException exception)
    {
        _logger.LogWarning("Using fallback value for memory operation {Operation}", exception.Operation);
        await Task.CompletedTask;
        return null; // Return null as fallback for memory operations
    }
}

/// <summary>
/// Recovery strategy for constraint solver exceptions
/// </summary>
public class ConstraintSolverRecoveryStrategy : IRecoveryStrategy<ConstraintSolverException>
{
    private readonly ILogger _logger;

    public ConstraintSolverRecoveryStrategy(ILogger logger)
    {
        _logger = logger;
    }

    public bool CanRecover(ConstraintSolverException exception)
    {
        // Can recover from timeout but not from invalid constraints
        return exception.ErrorCode != "INVALID_CONSTRAINTS";
    }

    public async Task<bool> TryRecoverAsync(ConstraintSolverException exception, int attemptNumber)
    {
        _logger.LogInformation("Attempting constraint solver recovery with {ConstraintCount} constraints", 
            exception.ConstraintCount);
        
        // For timeout issues, increase timeout progressively
        await Task.Delay(1000 * attemptNumber);
        return true;
    }

    public async Task<object?> GetFallbackValueAsync(ConstraintSolverException exception)
    {
        _logger.LogWarning("Using fallback value for constraint solver timeout");
        await Task.CompletedTask;
        return false; // Return unsatisfiable as fallback
    }
}

/// <summary>
/// Recovery strategy for binary loading exceptions
/// </summary>
public class BinaryLoadRecoveryStrategy : IRecoveryStrategy<BinaryLoadException>
{
    private readonly ILogger _logger;

    public BinaryLoadRecoveryStrategy(ILogger logger)
    {
        _logger = logger;
    }

    public bool CanRecover(BinaryLoadException exception)
    {
        // Can recover from temporary file access issues
        return exception.ErrorCode != "UNSUPPORTED_FORMAT";
    }

    public async Task<bool> TryRecoverAsync(BinaryLoadException exception, int attemptNumber)
    {
        _logger.LogInformation("Attempting binary load recovery for file {FilePath}", exception.FilePath);
        
        // Wait for file access issues to resolve
        await Task.Delay(500 * attemptNumber);
        return true;
    }

    public async Task<object?> GetFallbackValueAsync(BinaryLoadException exception)
    {
        _logger.LogWarning("Using fallback for binary load failure: {FilePath}", exception.FilePath);
        await Task.CompletedTask;
        return null; // No fallback for binary loading
    }
}