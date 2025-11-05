using System.Diagnostics;
using static System.Runtime.GCSettings;
using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.DataFlow;
using SharpAngr.Core.Analysis.Decompilation;
using SharpAngr.Core.Loading;
using SharpAngr.Core.Execution;
using SharpAngr.Core.Profiling;

namespace SharpAngr.Core.Performance;

/// <summary>
/// Comprehensive performance profiling and optimization framework for SharpAngr.
/// Provides detailed timing, memory usage tracking, and optimization recommendations.
/// </summary>
public class PerformanceProfiler
{
    private readonly ILogger<PerformanceProfiler> _logger;
    private readonly ConcurrentDictionary<string, PerformanceMetrics> _metrics;
    private readonly ConcurrentDictionary<string, List<long>> _timingSamples;
    private readonly object _lockObject = new();

    public PerformanceProfiler(ILogger<PerformanceProfiler> logger)
    {
        _logger = logger;
        _metrics = new ConcurrentDictionary<string, PerformanceMetrics>();
        _timingSamples = new ConcurrentDictionary<string, List<long>>();
    }

    /// <summary>
    /// Profile an operation and return detailed performance metrics
    /// </summary>
    public async Task<PerformanceResult> ProfileAsync<T>(string operationName, Func<Task<T>> operation)
    {
        var result = new PerformanceResult { OperationName = operationName };
        
        // Collect initial memory state
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        
        var initialMemory = GC.GetTotalMemory(false);
        var initialGen0 = GC.CollectionCount(0);
        var initialGen1 = GC.CollectionCount(1);
        var initialGen2 = GC.CollectionCount(2);
        
        var stopwatch = Stopwatch.StartNew();
        var cpuStopwatch = Stopwatch.StartNew();
        
        try
        {
            // Execute the operation
            await operation();
            result.Success = true;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Error = ex.Message;
            _logger.LogError(ex, "Performance profiling failed for operation: {OperationName}", operationName);
        }
        finally
        {
            stopwatch.Stop();
            cpuStopwatch.Stop();
            
            // Collect final memory state
            var finalMemory = GC.GetTotalMemory(false);
            var finalGen0 = GC.CollectionCount(0);
            var finalGen1 = GC.CollectionCount(1);
            var finalGen2 = GC.CollectionCount(2);
            
            // Calculate metrics
            result.ElapsedMilliseconds = stopwatch.ElapsedMilliseconds;
            result.MemoryUsedBytes = Math.Max(0, finalMemory - initialMemory);
            result.GCCollections = new GCCollectionCounts
            {
                Gen0 = finalGen0 - initialGen0,
                Gen1 = finalGen1 - initialGen1,
                Gen2 = finalGen2 - initialGen2
            };
            
            // Store metrics for analysis
            RecordMetrics(operationName, result);
        }
        
        return result;
    }

    /// <summary>
    /// Profile multiple operations concurrently
    /// </summary>
    public async Task<Dictionary<string, PerformanceResult>> ProfileConcurrentAsync(
        Dictionary<string, Func<Task>> operations)
    {
        var results = new ConcurrentDictionary<string, PerformanceResult>();
        
        var tasks = operations.Select(async kvp =>
        {
            var result = await ProfileAsync(kvp.Key, async () =>
            {
                await kvp.Value();
                return true;
            });
            results[kvp.Key] = result;
        });
        
        await Task.WhenAll(tasks);
        return results.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
    }
    
    /// <summary>
    /// Get current analysis performance data (async compatible)
    /// </summary>
    public async Task<PerformanceBottleneck> GetCurrentAnalysis()
    {
        await Task.CompletedTask; // For async compatibility
        
        // Create a current analysis bottleneck from recent metrics
        var allMetrics = _metrics.Values.ToList();
        if (!allMetrics.Any())
        {
            return new PerformanceBottleneck
            {
                OperationType = "Current Analysis",
                AverageExecutionTime = TimeSpan.Zero,
                TotalExecutionTime = TimeSpan.Zero,
                OperationCount = 0,
                Severity = BottleneckSeverity.Low,
                RecommendedAction = "No data available"
            };
        }
        
        var avgTime = allMetrics.Average(m => m.AverageTime);
        var totalTime = allMetrics.Sum(m => m.TotalTime);
        
        return new PerformanceBottleneck
        {
            OperationType = "Current Analysis",
            AverageExecutionTime = TimeSpan.FromMilliseconds(avgTime),
            TotalExecutionTime = TimeSpan.FromMilliseconds(totalTime),
            OperationCount = allMetrics.Sum(m => m.ExecutionCount),
            Severity = avgTime > 1000 ? BottleneckSeverity.High : BottleneckSeverity.Low,
            RecommendedAction = "Monitor performance"
        };
    }

    /// <summary>
    /// Get comprehensive performance analysis for an operation
    /// </summary>
    public PerformanceAnalysis GetAnalysis(string operationName)
    {
        if (!_metrics.TryGetValue(operationName, out var metrics))
        {
            return new PerformanceAnalysis { OperationName = operationName };
        }

        var timingSamples = _timingSamples.GetValueOrDefault(operationName, new List<long>());
        
        return new PerformanceAnalysis
        {
            OperationName = operationName,
            TotalExecutions = metrics.ExecutionCount,
            AverageTimeMs = timingSamples.Any() ? timingSamples.Average() : 0,
            MinTimeMs = timingSamples.Any() ? timingSamples.Min() : 0,
            MaxTimeMs = timingSamples.Any() ? timingSamples.Max() : 0,
            MedianTimeMs = CalculateMedian(timingSamples),
            StandardDeviation = CalculateStandardDeviation(timingSamples),
            AverageMemoryUsage = metrics.TotalMemoryUsed / Math.Max(1, metrics.ExecutionCount),
            TotalMemoryUsed = metrics.TotalMemoryUsed,
            AverageGCCollections = new GCCollectionCounts
            {
                Gen0 = metrics.TotalGCGen0 / Math.Max(1, metrics.ExecutionCount),
                Gen1 = metrics.TotalGCGen1 / Math.Max(1, metrics.ExecutionCount),
                Gen2 = metrics.TotalGCGen2 / Math.Max(1, metrics.ExecutionCount)
            },
            PerformanceRating = CalculatePerformanceRating(metrics),
            Recommendations = GenerateRecommendations(metrics, timingSamples)
        };
    }

    /// <summary>
    /// Generate performance optimization recommendations
    /// </summary>
    public List<OptimizationRecommendation> GetOptimizationRecommendations()
    {
        var recommendations = new List<OptimizationRecommendation>();
        
        foreach (var (operationName, metrics) in _metrics)
        {
            var analysis = GetAnalysis(operationName);
            recommendations.AddRange(analysis.Recommendations);
        }
        
        // Add global recommendations
        recommendations.AddRange(GenerateGlobalRecommendations());
        
        return recommendations.OrderBy(r => r.Priority).ToList();
    }

    /// <summary>
    /// Export performance data for external analysis
    /// </summary>
    public PerformanceReport GenerateReport()
    {
        var report = new PerformanceReport
        {
            GeneratedAt = DateTime.UtcNow,
            SystemInfo = CollectSystemInfo(),
            Operations = _metrics.Keys.Select(GetAnalysis).ToList(),
            GlobalRecommendations = GenerateGlobalRecommendations()
        };
        
        return report;
    }

    private void RecordMetrics(string operationName, PerformanceResult result)
    {
        lock (_lockObject)
        {
            var metrics = _metrics.GetOrAdd(operationName, _ => new PerformanceMetrics());
            
            metrics.ExecutionCount++;
            metrics.TotalExecutionTime += result.ElapsedMilliseconds;
            metrics.TotalMemoryUsed += result.MemoryUsedBytes;
            metrics.TotalGCGen0 += result.GCCollections.Gen0;
            metrics.TotalGCGen1 += result.GCCollections.Gen1;
            metrics.TotalGCGen2 += result.GCCollections.Gen2;
            
            var timingSamples = _timingSamples.GetOrAdd(operationName, _ => new List<long>());
            timingSamples.Add(result.ElapsedMilliseconds);
            
            // Keep only recent samples (last 100) to prevent memory bloat
            if (timingSamples.Count > 100)
            {
                timingSamples.RemoveAt(0);
            }
        }
    }

    private double CalculateMedian(List<long> values)
    {
        if (!values.Any()) return 0;
        
        var sorted = values.OrderBy(x => x).ToList();
        var count = sorted.Count;
        
        if (count % 2 == 0)
        {
            return (sorted[count / 2 - 1] + sorted[count / 2]) / 2.0;
        }
        else
        {
            return sorted[count / 2];
        }
    }

    private double CalculateStandardDeviation(List<long> values)
    {
        if (values.Count < 2) return 0;
        
        var average = values.Average();
        var sumOfSquaredDeviations = values.Sum(v => Math.Pow(v - average, 2));
        return Math.Sqrt(sumOfSquaredDeviations / (values.Count - 1));
    }

    private PerformanceRating CalculatePerformanceRating(PerformanceMetrics metrics)
    {
        var avgTime = metrics.TotalExecutionTime / Math.Max(1, metrics.ExecutionCount);
        var avgMemory = metrics.TotalMemoryUsed / Math.Max(1, metrics.ExecutionCount);
        var avgGCGen2 = metrics.TotalGCGen2 / Math.Max(1, metrics.ExecutionCount);
        
        // Simple scoring algorithm (can be refined)
        var score = 100;
        
        if (avgTime > 5000) score -= 30; // Very slow
        else if (avgTime > 1000) score -= 20; // Slow
        else if (avgTime > 500) score -= 10; // Moderate
        
        if (avgMemory > 100 * 1024 * 1024) score -= 25; // High memory usage
        else if (avgMemory > 50 * 1024 * 1024) score -= 15;
        else if (avgMemory > 10 * 1024 * 1024) score -= 5;
        
        if (avgGCGen2 > 2) score -= 20; // Frequent Gen2 collections
        else if (avgGCGen2 > 1) score -= 10;
        
        return score switch
        {
            >= 80 => PerformanceRating.Excellent,
            >= 60 => PerformanceRating.Good,
            >= 40 => PerformanceRating.Fair,
            >= 20 => PerformanceRating.Poor,
            _ => PerformanceRating.Critical
        };
    }

    private List<OptimizationRecommendation> GenerateRecommendations(PerformanceMetrics metrics, List<long> timingSamples)
    {
        var recommendations = new List<OptimizationRecommendation>();
        var avgTime = metrics.TotalExecutionTime / Math.Max(1, metrics.ExecutionCount);
        var avgMemory = metrics.TotalMemoryUsed / Math.Max(1, metrics.ExecutionCount);
        
        if (avgTime > 1000)
        {
            recommendations.Add(new OptimizationRecommendation
            {
                Type = OptimizationType.Performance,
                Priority = OptimizationPriority.High,
                Title = "High Execution Time Detected",
                Description = $"Average execution time is {avgTime}ms. Consider algorithmic optimizations.",
                Suggestions = new[]
                {
                    "Review algorithm complexity",
                    "Consider parallel processing",
                    "Implement caching strategies",
                    "Profile critical code paths"
                }
            });
        }
        
        if (avgMemory > 50 * 1024 * 1024)
        {
            recommendations.Add(new OptimizationRecommendation
            {
                Type = OptimizationType.Memory,
                Priority = OptimizationPriority.High,
                Title = "High Memory Usage",
                Description = $"Average memory usage is {avgMemory / (1024 * 1024):F1} MB.",
                Suggestions = new[]
                {
                    "Implement object pooling",
                    "Use memory-mapped files for large data",
                    "Review data structure choices",
                    "Consider streaming approaches"
                }
            });
        }
        
        var gcGen2Rate = metrics.TotalGCGen2 / Math.Max(1.0, metrics.ExecutionCount);
        if (gcGen2Rate > 1)
        {
            recommendations.Add(new OptimizationRecommendation
            {
                Type = OptimizationType.Memory,
                Priority = OptimizationPriority.Medium,
                Title = "Frequent Generation 2 GC Collections",
                Description = $"Average Gen2 collections per operation: {gcGen2Rate:F2}",
                Suggestions = new[]
                {
                    "Reduce large object allocations",
                    "Implement object reuse patterns",
                    "Consider manual memory management for critical paths",
                    "Review object lifetimes"
                }
            });
        }
        
        return recommendations;
    }

    private List<OptimizationRecommendation> GenerateGlobalRecommendations()
    {
        var recommendations = new List<OptimizationRecommendation>();
        
        // Check for high overall memory usage
        var totalMemory = _metrics.Values.Sum(m => m.TotalMemoryUsed);
        if (totalMemory > 500 * 1024 * 1024)
        {
            recommendations.Add(new OptimizationRecommendation
            {
                Type = OptimizationType.Architecture,
                Priority = OptimizationPriority.Medium,
                Title = "Consider Memory Architecture Optimization",
                Description = "High cumulative memory usage detected across operations.",
                Suggestions = new[]
                {
                    "Implement global object pooling",
                    "Consider streaming analysis approaches",
                    "Review memory sharing between operations",
                    "Implement incremental analysis patterns"
                }
            });
        }
        
        // Check for operations that could benefit from parallelization
        var slowOperations = _metrics.Where(kvp => 
            kvp.Value.TotalExecutionTime / Math.Max(1, kvp.Value.ExecutionCount) > 1000).ToList();
        
        if (slowOperations.Count > 1)
        {
            recommendations.Add(new OptimizationRecommendation
            {
                Type = OptimizationType.Concurrency,
                Priority = OptimizationPriority.High,
                Title = "Parallelization Opportunities",
                Description = $"Found {slowOperations.Count} operations that could benefit from parallelization.",
                Suggestions = new[]
                {
                    "Implement parallel analysis pipelines",
                    "Use Task.Run for CPU-intensive operations",
                    "Consider PLINQ for data processing",
                    "Implement concurrent data structures"
                }
            });
        }
        
        return recommendations;
    }

    private SystemInfo CollectSystemInfo()
    {
        return new SystemInfo
        {
            ProcessorCount = Environment.ProcessorCount,
            OSVersion = Environment.OSVersion.ToString(),
            WorkingSet = Environment.WorkingSet,
            ManagedMemory = GC.GetTotalMemory(false),
            GCSettings = new GCSettings
            {
                IsServerGC = System.Runtime.GCSettings.IsServerGC,
                LatencyMode = System.Runtime.GCSettings.LatencyMode.ToString()
            }
        };
    }
}

/// <summary>
/// Performance metrics for an operation
/// </summary>
public class PerformanceMetrics
{
    public int ExecutionCount { get; set; }
    public long TotalExecutionTime { get; set; }
    public long TotalMemoryUsed { get; set; }
    public int TotalGCGen0 { get; set; }
    public int TotalGCGen1 { get; set; }
    public int TotalGCGen2 { get; set; }
    
    /// <summary>
    /// Average execution time in milliseconds
    /// </summary>
    public double AverageTime => ExecutionCount > 0 ? (double)TotalExecutionTime / ExecutionCount : 0;
    
    /// <summary>
    /// Total execution time in milliseconds
    /// </summary>
    public double TotalTime => TotalExecutionTime;
}

/// <summary>
/// Result of a single performance measurement
/// </summary>
public class PerformanceResult
{
    public string OperationName { get; set; } = "";
    public bool Success { get; set; }
    public string? Error { get; set; }
    public long ElapsedMilliseconds { get; set; }
    public long MemoryUsedBytes { get; set; }
    public GCCollectionCounts GCCollections { get; set; } = new();
}

/// <summary>
/// Comprehensive analysis of operation performance
/// </summary>
public class PerformanceAnalysis
{
    public string OperationName { get; set; } = "";
    public int TotalExecutions { get; set; }
    public double AverageTimeMs { get; set; }
    public long MinTimeMs { get; set; }
    public long MaxTimeMs { get; set; }
    public double MedianTimeMs { get; set; }
    public double StandardDeviation { get; set; }
    public long AverageMemoryUsage { get; set; }
    public long TotalMemoryUsed { get; set; }
    public GCCollectionCounts AverageGCCollections { get; set; } = new();
    public PerformanceRating PerformanceRating { get; set; }
    public List<OptimizationRecommendation> Recommendations { get; set; } = new();
}

/// <summary>
/// Garbage collection counts
/// </summary>
public class GCCollectionCounts
{
    public int Gen0 { get; set; }
    public int Gen1 { get; set; }
    public int Gen2 { get; set; }
}

/// <summary>
/// Performance rating enumeration
/// </summary>
public enum PerformanceRating
{
    Critical,
    Poor,
    Fair,
    Good,
    Excellent
}

/// <summary>
/// Optimization recommendation
/// </summary>
public class OptimizationRecommendation
{
    public OptimizationType Type { get; set; }
    public OptimizationPriority Priority { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string[] Suggestions { get; set; } = Array.Empty<string>();
}

/// <summary>
/// Types of optimizations
/// </summary>
public enum OptimizationType
{
    Performance,
    Memory,
    Concurrency,
    Architecture,
    Algorithm
}

/// <summary>
/// Optimization priority levels
/// </summary>
public enum OptimizationPriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

/// <summary>
/// Comprehensive performance report
/// </summary>
public class PerformanceReport
{
    public DateTime GeneratedAt { get; set; }
    public SystemInfo SystemInfo { get; set; } = new();
    public List<PerformanceAnalysis> Operations { get; set; } = new();
    public List<OptimizationRecommendation> GlobalRecommendations { get; set; } = new();
}

/// <summary>
/// System information for performance context
/// </summary>
public class SystemInfo
{
    public int ProcessorCount { get; set; }
    public string OSVersion { get; set; } = "";
    public long WorkingSet { get; set; }
    public long ManagedMemory { get; set; }
    public GCSettings GCSettings { get; set; } = new();
}

/// <summary>
/// Garbage collection settings
/// </summary>
public class GCSettings
{
    public bool IsServerGC { get; set; }
    public string LatencyMode { get; set; } = "";
}