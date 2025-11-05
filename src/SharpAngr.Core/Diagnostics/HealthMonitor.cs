using Microsoft.Extensions.Logging;
using SharpAngr.Core.ErrorHandling;
using SharpAngr.Core.Logging;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace SharpAngr.Core.Diagnostics;

/// <summary>
/// Production health monitoring and diagnostics system
/// </summary>
public interface IHealthMonitor
{
    /// <summary>
    /// Get overall system health status
    /// </summary>
    HealthStatus GetHealthStatus();
    
    /// <summary>
    /// Register a health check
    /// </summary>
    void RegisterHealthCheck(string name, IHealthCheck healthCheck);
    
    /// <summary>
    /// Run all health checks
    /// </summary>
    Task<HealthReport> RunHealthChecksAsync();
    
    /// <summary>
    /// Start continuous health monitoring
    /// </summary>
    void StartMonitoring(TimeSpan interval);
    
    /// <summary>
    /// Stop health monitoring
    /// </summary>
    void StopMonitoring();
    
    /// <summary>
    /// Get detailed diagnostics information
    /// </summary>
    DiagnosticReport GetDiagnostics();
}

/// <summary>
/// Overall health status
/// </summary>
public enum HealthStatus
{
    Healthy,
    Degraded,
    Unhealthy
}

/// <summary>
/// Health check interface
/// </summary>
public interface IHealthCheck
{
    Task<HealthCheckResult> CheckAsync();
}

/// <summary>
/// Result of a health check
/// </summary>
public class HealthCheckResult
{
    public string Name { get; set; } = string.Empty;
    public HealthStatus Status { get; set; }
    public string Description { get; set; } = string.Empty;
    public TimeSpan Duration { get; set; }
    public Dictionary<string, object> Data { get; set; } = new();
    public Exception? Exception { get; set; }
}

/// <summary>
/// Comprehensive health report
/// </summary>
public class HealthReport
{
    public DateTime Timestamp { get; set; }
    public HealthStatus OverallStatus { get; set; }
    public TimeSpan TotalDuration { get; set; }
    public List<HealthCheckResult> Results { get; set; } = new();
    public Dictionary<string, object> SystemInfo { get; set; } = new();
}

/// <summary>
/// Detailed diagnostic information
/// </summary>
public class DiagnosticReport
{
    public DateTime Timestamp { get; set; }
    public ProcessInfo Process { get; set; } = new();
    public MemoryInfo Memory { get; set; } = new();
    public ThreadInfo Threading { get; set; } = new();
    public PerformanceCounters Performance { get; set; } = new();
    public List<string> LoadedAssemblies { get; set; } = new();
    public Dictionary<string, string> EnvironmentVariables { get; set; } = new();
}

public class ProcessInfo
{
    public int ProcessId { get; set; }
    public string ProcessName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public TimeSpan UpTime { get; set; }
    public string MachineName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public int ThreadCount { get; set; }
    public long WorkingSet { get; set; }
    public long VirtualMemorySize { get; set; }
}

public class MemoryInfo
{
    public long TotalMemory { get; set; }
    public long AllocatedMemory { get; set; }
    public long Gen0Collections { get; set; }
    public long Gen1Collections { get; set; }
    public long Gen2Collections { get; set; }
    public bool IsServerGC { get; set; }
    public string LatencyMode { get; set; } = string.Empty;
}

public class ThreadInfo
{
    public int TotalThreads { get; set; }
    public int WorkerThreads { get; set; }
    public int CompletionPortThreads { get; set; }
    public int MinWorkerThreads { get; set; }
    public int MaxWorkerThreads { get; set; }
    public List<ThreadStatus> ThreadStates { get; set; } = new();
}

public class ThreadStatus
{
    public int ThreadId { get; set; }
    public System.Diagnostics.ThreadState State { get; set; }
    public TimeSpan TotalProcessorTime { get; set; }
    public ThreadPriorityLevel Priority { get; set; }
}

public class PerformanceCounters
{
    public double CpuUsage { get; set; }
    public long HandleCount { get; set; }
    public long PagedMemorySize { get; set; }
    public long NonPagedSystemMemorySize { get; set; }
}

/// <summary>
/// Production health monitor implementation
/// </summary>
public class HealthMonitor : IHealthMonitor, IDisposable
{
    private readonly ILogger<HealthMonitor> _logger;
    private readonly ITelemetryManager _telemetry;
    private readonly IErrorRecoveryManager _errorRecovery;
    private readonly ConcurrentDictionary<string, IHealthCheck> _healthChecks;
    private Timer? _monitoringTimer;
    private readonly object _monitoringLock = new();
    private bool _isMonitoring = false;

    public HealthMonitor(
        ILogger<HealthMonitor> logger, 
        ITelemetryManager telemetry,
        IErrorRecoveryManager errorRecovery)
    {
        _logger = logger;
        _telemetry = telemetry;
        _errorRecovery = errorRecovery;
        _healthChecks = new ConcurrentDictionary<string, IHealthCheck>();
        
        // Register default health checks
        RegisterDefaultHealthChecks();
        
        _logger.LogInformation("Health monitor initialized");
    }

    public HealthStatus GetHealthStatus()
    {
        var report = RunHealthChecksAsync().GetAwaiter().GetResult();
        return report.OverallStatus;
    }

    public void RegisterHealthCheck(string name, IHealthCheck healthCheck)
    {
        _healthChecks[name] = healthCheck;
        _logger.LogInformation("Registered health check: {HealthCheckName}", name);
    }

    public async Task<HealthReport> RunHealthChecksAsync()
    {
        var stopwatch = Stopwatch.StartNew();
        var report = new HealthReport
        {
            Timestamp = DateTime.UtcNow,
            SystemInfo = GetSystemInfo()
        };

        var tasks = _healthChecks.Select(async kvp =>
        {
            try
            {
                using var timer = _telemetry.StartTimer($"healthcheck.{kvp.Key}");
                var result = await kvp.Value.CheckAsync();
                result.Name = kvp.Key;
                return result;
            }
            catch (Exception ex)
            {
                _telemetry.TrackException(ex, new Dictionary<string, string>
                {
                    ["HealthCheck"] = kvp.Key
                });
                
                return new HealthCheckResult
                {
                    Name = kvp.Key,
                    Status = HealthStatus.Unhealthy,
                    Description = $"Health check failed: {ex.Message}",
                    Exception = ex
                };
            }
        });

        report.Results = (await Task.WhenAll(tasks)).ToList();
        stopwatch.Stop();
        report.TotalDuration = stopwatch.Elapsed;

        // Determine overall status
        if (report.Results.Any(r => r.Status == HealthStatus.Unhealthy))
        {
            report.OverallStatus = HealthStatus.Unhealthy;
        }
        else if (report.Results.Any(r => r.Status == HealthStatus.Degraded))
        {
            report.OverallStatus = HealthStatus.Degraded;
        }
        else
        {
            report.OverallStatus = HealthStatus.Healthy;
        }

        // Record telemetry
        _telemetry.RecordMetric("health.overall_status", (int)report.OverallStatus);
        _telemetry.RecordMetric("health.check_duration", report.TotalDuration.TotalMilliseconds);
        _telemetry.TrackEvent("health_check_completed", new Dictionary<string, object>
        {
            ["Status"] = report.OverallStatus.ToString(),
            ["CheckCount"] = report.Results.Count,
            ["Duration"] = report.TotalDuration.TotalMilliseconds
        });

        return report;
    }

    public void StartMonitoring(TimeSpan interval)
    {
        lock (_monitoringLock)
        {
            if (_isMonitoring)
            {
                _logger.LogWarning("Health monitoring is already running");
                return;
            }

            _monitoringTimer = new Timer(async _ => await MonitoringCallback(), null, TimeSpan.Zero, interval);
            _isMonitoring = true;
            
            _logger.LogInformation("Started health monitoring with interval {Interval}", interval);
        }
    }

    public void StopMonitoring()
    {
        lock (_monitoringLock)
        {
            if (!_isMonitoring)
            {
                return;
            }

            _monitoringTimer?.Dispose();
            _monitoringTimer = null;
            _isMonitoring = false;
            
            _logger.LogInformation("Stopped health monitoring");
        }
    }

    public DiagnosticReport GetDiagnostics()
    {
        var process = Process.GetCurrentProcess();
        
        return new DiagnosticReport
        {
            Timestamp = DateTime.UtcNow,
            Process = GetProcessInfo(process),
            Memory = GetMemoryInfo(),
            Threading = GetThreadInfo(process),
            Performance = GetPerformanceCounters(process),
            LoadedAssemblies = GetLoadedAssemblies(),
            EnvironmentVariables = GetEnvironmentVariables()
        };
    }

    private void RegisterDefaultHealthChecks()
    {
        RegisterHealthCheck("memory", new MemoryHealthCheck(_logger));
        RegisterHealthCheck("disk_space", new DiskSpaceHealthCheck(_logger));
        RegisterHealthCheck("error_rate", new ErrorRateHealthCheck(_logger, _errorRecovery));
        RegisterHealthCheck("performance", new PerformanceHealthCheck(_logger));
    }

    private async Task MonitoringCallback()
    {
        try
        {
            var report = await RunHealthChecksAsync();
            
            if (report.OverallStatus != HealthStatus.Healthy)
            {
                _logger.LogWarning("System health is {Status}", report.OverallStatus);
                
                // Log unhealthy checks
                foreach (var result in report.Results.Where(r => r.Status != HealthStatus.Healthy))
                {
                    _logger.LogWarning("Health check {Name} is {Status}: {Description}", 
                        result.Name, result.Status, result.Description);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during health monitoring");
            _telemetry.TrackException(ex);
        }
    }

    private Dictionary<string, object> GetSystemInfo()
    {
        return new Dictionary<string, object>
        {
            ["MachineName"] = Environment.MachineName,
            ["ProcessorCount"] = Environment.ProcessorCount,
            ["OSVersion"] = Environment.OSVersion.ToString(),
            ["CLRVersion"] = Environment.Version.ToString(),
            ["WorkingDirectory"] = Environment.CurrentDirectory,
            ["CommandLine"] = Environment.CommandLine
        };
    }

    private ProcessInfo GetProcessInfo(Process process)
    {
        process.Refresh();
        
        return new ProcessInfo
        {
            ProcessId = process.Id,
            ProcessName = process.ProcessName,
            StartTime = process.StartTime,
            UpTime = DateTime.Now - process.StartTime,
            MachineName = process.MachineName,
            UserName = Environment.UserName,
            ThreadCount = process.Threads.Count,
            WorkingSet = process.WorkingSet64,
            VirtualMemorySize = process.VirtualMemorySize64
        };
    }

    private MemoryInfo GetMemoryInfo()
    {
        return new MemoryInfo
        {
            TotalMemory = GC.GetTotalMemory(false),
            AllocatedMemory = GC.GetTotalAllocatedBytes(),
            Gen0Collections = GC.CollectionCount(0),
            Gen1Collections = GC.CollectionCount(1),
            Gen2Collections = GC.CollectionCount(2),
            IsServerGC = System.Runtime.GCSettings.IsServerGC,
            LatencyMode = System.Runtime.GCSettings.LatencyMode.ToString()
        };
    }

    private ThreadInfo GetThreadInfo(Process process)
    {
        ThreadPool.GetAvailableThreads(out int workerThreads, out int completionPortThreads);
        ThreadPool.GetMinThreads(out int minWorkerThreads, out int minCompletionPortThreads);
        ThreadPool.GetMaxThreads(out int maxWorkerThreads, out int maxCompletionPortThreads);
        
        var threadStates = process.Threads.Cast<ProcessThread>()
            .Select(t => new ThreadStatus
            {
                ThreadId = t.Id,
                State = t.ThreadState,
                TotalProcessorTime = t.TotalProcessorTime,
                Priority = t.PriorityLevel
            }).ToList();

        return new ThreadInfo
        {
            TotalThreads = process.Threads.Count,
            WorkerThreads = workerThreads,
            CompletionPortThreads = completionPortThreads,
            MinWorkerThreads = minWorkerThreads,
            MaxWorkerThreads = maxWorkerThreads,
            ThreadStates = threadStates
        };
    }

    private PerformanceCounters GetPerformanceCounters(Process process)
    {
        process.Refresh();
        
        return new PerformanceCounters
        {
            CpuUsage = process.TotalProcessorTime.TotalMilliseconds,
            HandleCount = process.HandleCount,
            PagedMemorySize = process.PagedMemorySize64,
            NonPagedSystemMemorySize = process.NonpagedSystemMemorySize64
        };
    }

    private List<string> GetLoadedAssemblies()
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => $"{a.GetName().Name} v{a.GetName().Version}")
            .OrderBy(name => name)
            .ToList();
    }

    private Dictionary<string, string> GetEnvironmentVariables()
    {
        return Environment.GetEnvironmentVariables()
            .Cast<System.Collections.DictionaryEntry>()
            .ToDictionary(
                entry => entry.Key.ToString() ?? string.Empty, 
                entry => entry.Value?.ToString() ?? string.Empty);
    }

    public void Dispose()
    {
        StopMonitoring();
        _logger.LogInformation("Health monitor disposed");
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// Memory usage health check
/// </summary>
public class MemoryHealthCheck : IHealthCheck
{
    private readonly ILogger _logger;

    public MemoryHealthCheck(ILogger logger)
    {
        _logger = logger;
    }

    public Task<HealthCheckResult> CheckAsync()
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            var totalMemory = GC.GetTotalMemory(false);
            var allocatedBytes = GC.GetTotalAllocatedBytes();
            
            // Consider unhealthy if using more than 1GB
            var status = totalMemory > 1_073_741_824 ? HealthStatus.Degraded : HealthStatus.Healthy;
            if (totalMemory > 2_147_483_648) status = HealthStatus.Unhealthy;
            
            return Task.FromResult(new HealthCheckResult
            {
                Status = status,
                Description = $"Memory usage: {totalMemory:N0} bytes allocated, {allocatedBytes:N0} total allocated",
                Duration = stopwatch.Elapsed,
                Data = new Dictionary<string, object>
                {
                    ["TotalMemory"] = totalMemory,
                    ["AllocatedBytes"] = allocatedBytes,
                    ["Gen0Collections"] = GC.CollectionCount(0),
                    ["Gen1Collections"] = GC.CollectionCount(1),
                    ["Gen2Collections"] = GC.CollectionCount(2)
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Memory health check failed");
            return Task.FromResult(new HealthCheckResult
            {
                Status = HealthStatus.Unhealthy,
                Description = $"Memory health check failed: {ex.Message}",
                Duration = stopwatch.Elapsed,
                Exception = ex
            });
        }
    }
}

/// <summary>
/// Disk space health check
/// </summary>
public class DiskSpaceHealthCheck : IHealthCheck
{
    private readonly ILogger _logger;

    public DiskSpaceHealthCheck(ILogger logger)
    {
        _logger = logger;
    }

    public Task<HealthCheckResult> CheckAsync()
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            var drive = new DriveInfo(Environment.CurrentDirectory);
            var freeSpace = drive.AvailableFreeSpace;
            var totalSpace = drive.TotalSize;
            var freeSpacePercentage = (double)freeSpace / totalSpace * 100;
            
            var status = HealthStatus.Healthy;
            if (freeSpacePercentage < 10) status = HealthStatus.Unhealthy;
            else if (freeSpacePercentage < 20) status = HealthStatus.Degraded;
            
            return Task.FromResult(new HealthCheckResult
            {
                Status = status,
                Description = $"Disk space: {freeSpacePercentage:F1}% free ({freeSpace:N0} bytes available)",
                Duration = stopwatch.Elapsed,
                Data = new Dictionary<string, object>
                {
                    ["FreeSpace"] = freeSpace,
                    ["TotalSpace"] = totalSpace,
                    ["FreeSpacePercentage"] = freeSpacePercentage,
                    ["DriveName"] = drive.Name
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Disk space health check failed");
            return Task.FromResult(new HealthCheckResult
            {
                Status = HealthStatus.Unhealthy,
                Description = $"Disk space health check failed: {ex.Message}",
                Duration = stopwatch.Elapsed,
                Exception = ex
            });
        }
    }
}

/// <summary>
/// Error rate health check
/// </summary>
public class ErrorRateHealthCheck : IHealthCheck
{
    private readonly ILogger _logger;
    private readonly IErrorRecoveryManager _errorRecovery;

    public ErrorRateHealthCheck(ILogger logger, IErrorRecoveryManager errorRecovery)
    {
        _logger = logger;
        _errorRecovery = errorRecovery;
    }

    public Task<HealthCheckResult> CheckAsync()
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            var stats = _errorRecovery.GetErrorStatistics();
            var errorRate = 1.0 - stats.SuccessRate;
            
            var status = HealthStatus.Healthy;
            if (errorRate > 0.1) status = HealthStatus.Unhealthy;  // >10% error rate
            else if (errorRate > 0.05) status = HealthStatus.Degraded;  // >5% error rate
            
            return Task.FromResult(new HealthCheckResult
            {
                Status = status,
                Description = $"Error rate: {errorRate:P1}, Success rate: {stats.SuccessRate:P1}",
                Duration = stopwatch.Elapsed,
                Data = new Dictionary<string, object>
                {
                    ["ErrorRate"] = errorRate,
                    ["SuccessRate"] = stats.SuccessRate,
                    ["TotalErrors"] = stats.TotalErrors,
                    ["RecoveredErrors"] = stats.RecoveredErrors,
                    ["CircuitBreakerState"] = stats.CircuitBreakerState.ToString()
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rate health check failed");
            return Task.FromResult(new HealthCheckResult
            {
                Status = HealthStatus.Unhealthy,
                Description = $"Error rate health check failed: {ex.Message}",
                Duration = stopwatch.Elapsed,
                Exception = ex
            });
        }
    }
}

/// <summary>
/// Performance health check
/// </summary>
public class PerformanceHealthCheck : IHealthCheck
{
    private readonly ILogger _logger;

    public PerformanceHealthCheck(ILogger logger)
    {
        _logger = logger;
    }

    public Task<HealthCheckResult> CheckAsync()
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            var process = Process.GetCurrentProcess();
            process.Refresh();
            
            var threadCount = process.Threads.Count;
            var workingSet = process.WorkingSet64;
            
            var status = HealthStatus.Healthy;
            if (threadCount > 100 || workingSet > 2_147_483_648) status = HealthStatus.Degraded;
            if (threadCount > 200 || workingSet > 4_294_967_296) status = HealthStatus.Unhealthy;
            
            return Task.FromResult(new HealthCheckResult
            {
                Status = status,
                Description = $"Performance: {threadCount} threads, {workingSet:N0} bytes working set",
                Duration = stopwatch.Elapsed,
                Data = new Dictionary<string, object>
                {
                    ["ThreadCount"] = threadCount,
                    ["WorkingSet"] = workingSet,
                    ["HandleCount"] = process.HandleCount,
                    ["ProcessorTime"] = process.TotalProcessorTime.TotalMilliseconds
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Performance health check failed");
            return Task.FromResult(new HealthCheckResult
            {
                Status = HealthStatus.Unhealthy,
                Description = $"Performance health check failed: {ex.Message}",
                Duration = stopwatch.Elapsed,
                Exception = ex
            });
        }
    }
}