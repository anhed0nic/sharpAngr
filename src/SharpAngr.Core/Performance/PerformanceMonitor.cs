using Microsoft.Extensions.Logging;
using SharpAngr.Core.Logging;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace SharpAngr.Core.Performance;

/// <summary>
/// Advanced performance monitoring and optimization system for production SharpAngr deployments
/// </summary>
public interface IPerformanceMonitor
{
    /// <summary>
    /// Start performance profiling for an operation
    /// </summary>
    IPerformanceScope StartProfiling(string operationName, Dictionary<string, string>? tags = null);
    
    /// <summary>
    /// Record custom performance metric
    /// </summary>
    void RecordMetric(string name, double value, string unit = "ms");
    
    /// <summary>
    /// Get performance statistics
    /// </summary>
    PerformanceStatistics GetStatistics();
    
    /// <summary>
    /// Get performance recommendations
    /// </summary>
    List<PerformanceRecommendation> GetRecommendations();
    
    /// <summary>
    /// Start automated performance optimization
    /// </summary>
    void StartOptimization();
    
    /// <summary>
    /// Stop automated performance optimization
    /// </summary>
    void StopOptimization();
    
    /// <summary>
    /// Generate performance report
    /// </summary>
    PerformanceMonitoringReport GenerateReport(TimeSpan period);
}

/// <summary>
/// Performance profiling scope
/// </summary>
public interface IPerformanceScope : IDisposable
{
    /// <summary>
    /// Add custom data to the performance scope
    /// </summary>
    void AddData(string key, object value);
    
    /// <summary>
    /// Mark a checkpoint in the operation
    /// </summary>
    void Checkpoint(string name);
    
    /// <summary>
    /// Get elapsed time since scope start
    /// </summary>
    TimeSpan Elapsed { get; }
}

/// <summary>
/// Performance statistics
/// </summary>
public class PerformanceStatistics
{
    public DateTime CollectionStart { get; set; }
    public TimeSpan CollectionPeriod { get; set; }
    public long TotalOperations { get; set; }
    public double AverageOperationTime { get; set; }
    public double MedianOperationTime { get; set; }
    public double P95OperationTime { get; set; }
    public double P99OperationTime { get; set; }
    public Dictionary<string, OperationStats> OperationStatistics { get; set; } = new();
    public MemoryStats Memory { get; set; } = new();
    public CpuStats Cpu { get; set; } = new();
    public GcStats GarbageCollection { get; set; } = new();
}

public class OperationStats
{
    public string Name { get; set; } = string.Empty;
    public long Count { get; set; }
    public double TotalTime { get; set; }
    public double AverageTime { get; set; }
    public double MinTime { get; set; }
    public double MaxTime { get; set; }
    public double StandardDeviation { get; set; }
    public List<double> RecentTimes { get; set; } = new();
    public Dictionary<string, string> Tags { get; set; } = new();
}

public class MemoryStats
{
    public long CurrentUsage { get; set; }
    public long PeakUsage { get; set; }
    public long AverageUsage { get; set; }
    public double AllocationRate { get; set; }
    public int Generation0Collections { get; set; }
    public int Generation1Collections { get; set; }
    public int Generation2Collections { get; set; }
}

public class CpuStats
{
    public double CurrentUsage { get; set; }
    public double AverageUsage { get; set; }
    public double PeakUsage { get; set; }
    public TimeSpan TotalProcessorTime { get; set; }
    public int ThreadCount { get; set; }
}

public class GcStats
{
    public long TotalAllocations { get; set; }
    public TimeSpan TotalGcTime { get; set; }
    public double GcPressure { get; set; }
    public bool IsServerGc { get; set; }
    public string LatencyMode { get; set; } = string.Empty;
}

/// <summary>
/// Performance recommendation
/// </summary>
public class PerformanceRecommendation
{
    public string Category { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Impact { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
    public Dictionary<string, object> Data { get; set; } = new();
}

/// <summary>
/// Performance monitoring report
/// </summary>
public class PerformanceMonitoringReport
{
    public DateTime GeneratedAt { get; set; }
    public TimeSpan Period { get; set; }
    public PerformanceStatistics Statistics { get; set; } = new();
    public List<PerformanceRecommendation> Recommendations { get; set; } = new();
    public List<PerformanceIssue> Issues { get; set; } = new();
    public PerformanceTrends Trends { get; set; } = new();
}

public class PerformanceIssue
{
    public string Severity { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime DetectedAt { get; set; }
    public Dictionary<string, object> Context { get; set; } = new();
}

public class PerformanceTrends
{
    public Dictionary<string, List<double>> OperationTrends { get; set; } = new();
    public List<double> MemoryTrend { get; set; } = new();
    public List<double> CpuTrend { get; set; } = new();
    public List<double> ThroughputTrend { get; set; } = new();
}

/// <summary>
/// Production performance monitor implementation
/// </summary>
public class PerformanceMonitor : IPerformanceMonitor, IDisposable
{
    private readonly ILogger<PerformanceMonitor> _logger;
    private readonly ITelemetryManager _telemetry;
    private readonly ConcurrentDictionary<string, OperationStats> _operationStats;
    private readonly ConcurrentQueue<PerformanceDataPoint> _dataPoints;
    private readonly Timer _collectionTimer;
    private readonly Timer _optimizationTimer;
    private readonly PerformanceCounter? _cpuCounter;
    private readonly PerformanceCounter? _memoryCounter;
    private DateTime _collectionStart;
    private long _lastGcCount0, _lastGcCount1, _lastGcCount2;
    private long _lastTotalAllocations;
    private bool _optimizationEnabled = false;
    private readonly object _statsLock = new();

    public PerformanceMonitor(ILogger<PerformanceMonitor> logger, ITelemetryManager telemetry)
    {
        _logger = logger;
        _telemetry = telemetry;
        _operationStats = new ConcurrentDictionary<string, OperationStats>();
        _dataPoints = new ConcurrentQueue<PerformanceDataPoint>();
        _collectionStart = DateTime.UtcNow;
        
        // Initialize performance counters
        try
        {
            _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            _memoryCounter = new PerformanceCounter("Memory", "Available MBytes");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not initialize performance counters");
        }
        
        // Start collection timer (every 30 seconds)
        _collectionTimer = new Timer(CollectMetrics, null, TimeSpan.Zero, TimeSpan.FromSeconds(30));
        
        // Start optimization timer (every 5 minutes)
        _optimizationTimer = new Timer(RunOptimizations, null, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5));
        
        _logger.LogInformation("Performance monitor initialized");
    }

    public IPerformanceScope StartProfiling(string operationName, Dictionary<string, string>? tags = null)
    {
        return new PerformanceScope(this, operationName, tags ?? new Dictionary<string, string>());
    }

    public void RecordMetric(string name, double value, string unit = "ms")
    {
        _telemetry.RecordMetric($"performance.{name}", value, new Dictionary<string, string> { ["unit"] = unit });
        
        _dataPoints.Enqueue(new PerformanceDataPoint
        {
            Timestamp = DateTime.UtcNow,
            Operation = name,
            Value = value,
            Unit = unit
        });
        
        // Keep only last 10000 data points
        while (_dataPoints.Count > 10000)
        {
            _dataPoints.TryDequeue(out _);
        }
    }

    public PerformanceStatistics GetStatistics()
    {
        lock (_statsLock)
        {
            var stats = new PerformanceStatistics
            {
                CollectionStart = _collectionStart,
                CollectionPeriod = DateTime.UtcNow - _collectionStart,
                Memory = GetMemoryStats(),
                Cpu = GetCpuStats(),
                GarbageCollection = GetGcStats()
            };
            
            // Calculate operation statistics
            foreach (var kvp in _operationStats)
            {
                var opStats = kvp.Value;
                stats.OperationStatistics[kvp.Key] = new OperationStats
                {
                    Name = opStats.Name,
                    Count = opStats.Count,
                    TotalTime = opStats.TotalTime,
                    AverageTime = opStats.AverageTime,
                    MinTime = opStats.MinTime,
                    MaxTime = opStats.MaxTime,
                    StandardDeviation = opStats.StandardDeviation,
                    RecentTimes = new List<double>(opStats.RecentTimes),
                    Tags = new Dictionary<string, string>(opStats.Tags)
                };
            }
            
            // Calculate aggregate statistics
            if (stats.OperationStatistics.Any())
            {
                stats.TotalOperations = stats.OperationStatistics.Values.Sum(o => o.Count);
                stats.AverageOperationTime = stats.OperationStatistics.Values
                    .Where(o => o.Count > 0)
                    .Average(o => o.AverageTime);
                
                var allTimes = stats.OperationStatistics.Values
                    .SelectMany(o => o.RecentTimes)
                    .OrderBy(t => t)
                    .ToList();
                
                if (allTimes.Any())
                {
                    stats.MedianOperationTime = GetPercentile(allTimes, 50);
                    stats.P95OperationTime = GetPercentile(allTimes, 95);
                    stats.P99OperationTime = GetPercentile(allTimes, 99);
                }
            }
            
            return stats;
        }
    }

    public List<PerformanceRecommendation> GetRecommendations()
    {
        var recommendations = new List<PerformanceRecommendation>();
        var stats = GetStatistics();
        
        // Memory recommendations
        if (stats.Memory.CurrentUsage > 2_000_000_000) // 2GB
        {
            recommendations.Add(new PerformanceRecommendation
            {
                Category = "Memory",
                Title = "High Memory Usage",
                Description = $"Current memory usage is {stats.Memory.CurrentUsage:N0} bytes",
                Impact = "High",
                Recommendation = "Consider implementing object pooling or reducing memory allocations",
                Data = new Dictionary<string, object> { ["CurrentUsage"] = stats.Memory.CurrentUsage }
            });
        }
        
        // GC recommendations
        if (stats.Memory.Generation2Collections > 10)
        {
            recommendations.Add(new PerformanceRecommendation
            {
                Category = "GarbageCollection",
                Title = "Frequent Gen2 Collections",
                Description = $"Detected {stats.Memory.Generation2Collections} Gen2 GC collections",
                Impact = "Medium",
                Recommendation = "Reduce long-lived object allocations and implement object pooling",
                Data = new Dictionary<string, object> { ["Gen2Collections"] = stats.Memory.Generation2Collections }
            });
        }
        
        // Operation performance recommendations
        foreach (var op in stats.OperationStatistics.Values)
        {
            if (op.AverageTime > 1000) // 1 second
            {
                recommendations.Add(new PerformanceRecommendation
                {
                    Category = "Operation",
                    Title = $"Slow Operation: {op.Name}",
                    Description = $"Average execution time is {op.AverageTime:F2}ms",
                    Impact = "Medium",
                    Recommendation = "Consider optimizing algorithm or using async patterns",
                    Data = new Dictionary<string, object> 
                    { 
                        ["Operation"] = op.Name,
                        ["AverageTime"] = op.AverageTime,
                        ["Count"] = op.Count
                    }
                });
            }
        }
        
        return recommendations;
    }

    public void StartOptimization()
    {
        _optimizationEnabled = true;
        _logger.LogInformation("Automated performance optimization enabled");
    }

    public void StopOptimization()
    {
        _optimizationEnabled = false;
        _logger.LogInformation("Automated performance optimization disabled");
    }

    public PerformanceMonitoringReport GenerateReport(TimeSpan period)
    {
        var endTime = DateTime.UtcNow;
        var startTime = endTime - period;
        
        var report = new PerformanceMonitoringReport
        {
            GeneratedAt = endTime,
            Period = period,
            Statistics = GetStatistics(),
            Recommendations = GetRecommendations(),
            Issues = DetectPerformanceIssues(startTime, endTime),
            Trends = CalculateTrends(startTime, endTime)
        };
        
        _logger.LogInformation("Generated performance report for period {Period}", period);
        return report;
    }

    internal void RecordOperation(string operationName, double durationMs, Dictionary<string, string> tags)
    {
        _operationStats.AddOrUpdate(operationName,
            new OperationStats
            {
                Name = operationName,
                Count = 1,
                TotalTime = durationMs,
                AverageTime = durationMs,
                MinTime = durationMs,
                MaxTime = durationMs,
                RecentTimes = new List<double> { durationMs },
                Tags = tags
            },
            (key, existing) =>
            {
                existing.Count++;
                existing.TotalTime += durationMs;
                existing.AverageTime = existing.TotalTime / existing.Count;
                existing.MinTime = Math.Min(existing.MinTime, durationMs);
                existing.MaxTime = Math.Max(existing.MaxTime, durationMs);
                existing.RecentTimes.Add(durationMs);
                
                // Keep only last 100 times for percentile calculations
                if (existing.RecentTimes.Count > 100)
                {
                    existing.RecentTimes.RemoveAt(0);
                }
                
                // Calculate standard deviation
                var mean = existing.AverageTime;
                var variance = existing.RecentTimes.Select(t => Math.Pow(t - mean, 2)).Average();
                existing.StandardDeviation = Math.Sqrt(variance);
                
                return existing;
            });
        
        _telemetry.RecordMetric($"operation.{operationName}", durationMs, tags);
    }

    private void CollectMetrics(object? state)
    {
        try
        {
            var currentStats = GetStatistics();
            
            // Record system metrics
            _telemetry.RecordMetric("system.memory_usage", currentStats.Memory.CurrentUsage);
            _telemetry.RecordMetric("system.cpu_usage", currentStats.Cpu.CurrentUsage);
            _telemetry.RecordMetric("system.thread_count", currentStats.Cpu.ThreadCount);
            _telemetry.RecordMetric("system.gc_gen0", currentStats.GarbageCollection.TotalAllocations);
            
            _logger.LogDebug(new EventId(14), "Collected performance metrics");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error collecting performance metrics");
        }
    }

    private void RunOptimizations(object? state)
    {
        if (!_optimizationEnabled) return;
        
        try
        {
            var recommendations = GetRecommendations();
            
            foreach (var recommendation in recommendations.Where(r => r.Impact == "High"))
            {
                ApplyAutomaticOptimization(recommendation);
            }
            
            _logger.LogDebug(new EventId(15), "Completed optimization cycle");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error during optimization cycle");
        }
    }

    private void ApplyAutomaticOptimization(PerformanceRecommendation recommendation)
    {
        switch (recommendation.Category)
        {
            case "Memory":
                if (recommendation.Title.Contains("High Memory Usage"))
                {
                    _logger.LogInformation("Triggering garbage collection due to high memory usage");
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                }
                break;
                
            case "GarbageCollection":
                if (System.Runtime.GCSettings.LatencyMode != System.Runtime.GCLatencyMode.Batch)
                {
                    _logger.LogInformation("Switching to batch GC mode for optimization");
                    System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.Batch;
                }
                break;
        }
    }

    private MemoryStats GetMemoryStats()
    {
        var process = Process.GetCurrentProcess();
        process.Refresh();
        
        return new MemoryStats
        {
            CurrentUsage = GC.GetTotalMemory(false),
            PeakUsage = process.PeakWorkingSet64,
            AllocationRate = GC.GetTotalAllocatedBytes(),
            Generation0Collections = (int)(GC.CollectionCount(0) - _lastGcCount0),
            Generation1Collections = (int)(GC.CollectionCount(1) - _lastGcCount1),
            Generation2Collections = (int)(GC.CollectionCount(2) - _lastGcCount2)
        };
    }

    private CpuStats GetCpuStats()
    {
        var process = Process.GetCurrentProcess();
        process.Refresh();
        
        var cpuUsage = 0.0;
        try
        {
            cpuUsage = _cpuCounter?.NextValue() ?? 0.0;
        }
        catch
        {
            // Ignore counter errors
        }
        
        return new CpuStats
        {
            CurrentUsage = cpuUsage,
            TotalProcessorTime = process.TotalProcessorTime,
            ThreadCount = process.Threads.Count
        };
    }

    private GcStats GetGcStats()
    {
        var totalAllocations = GC.GetTotalAllocatedBytes();
        
        return new GcStats
        {
            TotalAllocations = totalAllocations - _lastTotalAllocations,
            IsServerGc = System.Runtime.GCSettings.IsServerGC,
            LatencyMode = System.Runtime.GCSettings.LatencyMode.ToString()
        };
    }

    private double GetPercentile(List<double> sortedValues, int percentile)
    {
        if (!sortedValues.Any()) return 0;
        
        var index = (percentile / 100.0) * (sortedValues.Count - 1);
        var lower = (int)Math.Floor(index);
        var upper = (int)Math.Ceiling(index);
        
        if (lower == upper) return sortedValues[lower];
        
        var weight = index - lower;
        return sortedValues[lower] * (1 - weight) + sortedValues[upper] * weight;
    }

    private List<PerformanceIssue> DetectPerformanceIssues(DateTime startTime, DateTime endTime)
    {
        var issues = new List<PerformanceIssue>();
        var stats = GetStatistics();
        
        // Detect memory leaks
        if (stats.Memory.CurrentUsage > stats.Memory.AverageUsage * 1.5)
        {
            issues.Add(new PerformanceIssue
            {
                Severity = "High",
                Operation = "Memory",
                Description = "Potential memory leak detected",
                DetectedAt = DateTime.UtcNow,
                Context = new Dictionary<string, object>
                {
                    ["CurrentUsage"] = stats.Memory.CurrentUsage,
                    ["AverageUsage"] = stats.Memory.AverageUsage
                }
            });
        }
        
        // Detect slow operations
        foreach (var op in stats.OperationStatistics.Values)
        {
            if (op.MaxTime > op.AverageTime * 3)
            {
                issues.Add(new PerformanceIssue
                {
                    Severity = "Medium",
                    Operation = op.Name,
                    Description = $"Operation shows high variance in execution time",
                    DetectedAt = DateTime.UtcNow,
                    Context = new Dictionary<string, object>
                    {
                        ["MaxTime"] = op.MaxTime,
                        ["AverageTime"] = op.AverageTime,
                        ["StandardDeviation"] = op.StandardDeviation
                    }
                });
            }
        }
        
        return issues;
    }

    private PerformanceTrends CalculateTrends(DateTime startTime, DateTime endTime)
    {
        var trends = new PerformanceTrends();
        
        // Calculate operation trends
        foreach (var op in _operationStats.Values)
        {
            trends.OperationTrends[op.Name] = new List<double>(op.RecentTimes);
        }
        
        // For now, return empty trends for memory/CPU (would need historical data)
        return trends;
    }

    public void Dispose()
    {
        _collectionTimer?.Dispose();
        _optimizationTimer?.Dispose();
        _cpuCounter?.Dispose();
        _memoryCounter?.Dispose();
        _logger.LogInformation("Performance monitor disposed");
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// Performance scope implementation
/// </summary>
internal class PerformanceScope : IPerformanceScope
{
    private readonly PerformanceMonitor _monitor;
    private readonly string _operationName;
    private readonly Dictionary<string, string> _tags;
    private readonly Stopwatch _stopwatch;
    private readonly Dictionary<string, object> _data;
    private readonly List<(string Name, TimeSpan Time)> _checkpoints;

    public PerformanceScope(PerformanceMonitor monitor, string operationName, Dictionary<string, string> tags)
    {
        _monitor = monitor;
        _operationName = operationName;
        _tags = tags;
        _stopwatch = Stopwatch.StartNew();
        _data = new Dictionary<string, object>();
        _checkpoints = new List<(string, TimeSpan)>();
    }

    public TimeSpan Elapsed => _stopwatch.Elapsed;

    public void AddData(string key, object value)
    {
        _data[key] = value;
    }

    public void Checkpoint(string name)
    {
        _checkpoints.Add((name, _stopwatch.Elapsed));
    }

    public void Dispose()
    {
        _stopwatch.Stop();
        
        // Add checkpoint data to tags
        var enhancedTags = new Dictionary<string, string>(_tags);
        if (_checkpoints.Any())
        {
            enhancedTags["checkpoints"] = string.Join(",", _checkpoints.Select(c => $"{c.Name}:{c.Time.TotalMilliseconds:F1}"));
        }
        
        _monitor.RecordOperation(_operationName, _stopwatch.Elapsed.TotalMilliseconds, enhancedTags);
    }
}

/// <summary>
/// Performance data point for trending
/// </summary>
internal class PerformanceDataPoint
{
    public DateTime Timestamp { get; set; }
    public string Operation { get; set; } = string.Empty;
    public double Value { get; set; }
    public string Unit { get; set; } = string.Empty;
}