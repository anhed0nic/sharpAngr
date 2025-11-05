using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;

namespace SharpAngr.Core.Logging;

/// <summary>
/// Advanced structured logging and telemetry framework for production monitoring
/// </summary>
public interface ITelemetryManager
{
    /// <summary>
    /// Record performance metric
    /// </summary>
    void RecordMetric(string name, double value, Dictionary<string, string>? tags = null);
    
    /// <summary>
    /// Record timing metric with automatic disposal
    /// </summary>
    IDisposable StartTimer(string name, Dictionary<string, string>? tags = null);
    
    /// <summary>
    /// Track custom event
    /// </summary>
    void TrackEvent(string name, Dictionary<string, object>? properties = null);
    
    /// <summary>
    /// Track exception with context
    /// </summary>
    void TrackException(Exception exception, Dictionary<string, string>? context = null);
    
    /// <summary>
    /// Get aggregated metrics
    /// </summary>
    TelemetrySnapshot GetSnapshot();
    
    /// <summary>
    /// Export metrics to external systems
    /// </summary>
    Task ExportMetricsAsync(ITelemetryExporter exporter);
}

/// <summary>
/// Telemetry snapshot for monitoring dashboards
/// </summary>
public class TelemetrySnapshot
{
    public DateTime Timestamp { get; set; }
    public Dictionary<string, MetricSummary> Metrics { get; set; } = new();
    public Dictionary<string, int> Events { get; set; } = new();
    public Dictionary<string, int> Exceptions { get; set; } = new();
    public PerformanceSummary Performance { get; set; } = new();
}

/// <summary>
/// Summary statistics for a metric
/// </summary>
public class MetricSummary
{
    public double Min { get; set; }
    public double Max { get; set; }
    public double Average { get; set; }
    public double Sum { get; set; }
    public int Count { get; set; }
    public double StandardDeviation { get; set; }
    public Dictionary<string, string> Tags { get; set; } = new();
}

/// <summary>
/// Performance summary metrics
/// </summary>
public class PerformanceSummary
{
    public double CpuUsage { get; set; }
    public long MemoryUsage { get; set; }
    public long GarbageCollections { get; set; }
    public TimeSpan TotalProcessorTime { get; set; }
    public int ThreadCount { get; set; }
    public long AllocatedBytes { get; set; }
}

/// <summary>
/// Interface for exporting telemetry data
/// </summary>
public interface ITelemetryExporter
{
    Task ExportAsync(TelemetrySnapshot snapshot);
}

/// <summary>
/// Production telemetry manager implementation
/// </summary>
public class TelemetryManager : ITelemetryManager, IDisposable
{
    private readonly ILogger<TelemetryManager> _logger;
    private readonly ConcurrentDictionary<string, List<double>> _metrics;
    private readonly ConcurrentDictionary<string, Dictionary<string, string>> _metricTags;
    private readonly ConcurrentDictionary<string, int> _events;
    private readonly ConcurrentDictionary<string, int> _exceptions;
    private readonly Timer _performanceTimer;
    private readonly Process _currentProcess;
    private PerformanceSummary _lastPerformanceSnapshot;
    private long _lastGcCount;

    public TelemetryManager(ILogger<TelemetryManager> logger)
    {
        _logger = logger;
        _metrics = new ConcurrentDictionary<string, List<double>>();
        _metricTags = new ConcurrentDictionary<string, Dictionary<string, string>>();
        _events = new ConcurrentDictionary<string, int>();
        _exceptions = new ConcurrentDictionary<string, int>();
        _currentProcess = Process.GetCurrentProcess();
        _lastPerformanceSnapshot = new PerformanceSummary();
        
        // Start performance monitoring timer
        _performanceTimer = new Timer(CapturePerformanceMetrics, null, TimeSpan.Zero, TimeSpan.FromMinutes(1));
        
        _logger.LogInformation("Telemetry manager initialized");
    }

    public void RecordMetric(string name, double value, Dictionary<string, string>? tags = null)
    {
        _metrics.AddOrUpdate(name, 
            new List<double> { value }, 
            (key, existing) => { existing.Add(value); return existing; });
        
        if (tags != null)
        {
            _metricTags[name] = tags;
        }
        
        _logger.LogTrace("Recorded metric {MetricName}: {Value}", name, value);
    }

    public IDisposable StartTimer(string name, Dictionary<string, string>? tags = null)
    {
        return new TimerScope(this, name, tags);
    }

    public void TrackEvent(string name, Dictionary<string, object>? properties = null)
    {
        _events.AddOrUpdate(name, 1, (key, count) => count + 1);
        
        _logger.LogInformation("Event tracked: {EventName} {Properties}", 
            name, properties != null ? JsonSerializer.Serialize(properties) : "{}");
    }

    public void TrackException(Exception exception, Dictionary<string, string>? context = null)
    {
        var exceptionType = exception.GetType().Name;
        _exceptions.AddOrUpdate(exceptionType, 1, (key, count) => count + 1);
        
        _logger.LogError(exception, "Exception tracked: {ExceptionType} {Context}", 
            exceptionType, context != null ? JsonSerializer.Serialize(context) : "{}");
    }

    public TelemetrySnapshot GetSnapshot()
    {
        var snapshot = new TelemetrySnapshot
        {
            Timestamp = DateTime.UtcNow,
            Performance = CaptureCurrentPerformance()
        };
        
        // Calculate metric summaries
        foreach (var metric in _metrics)
        {
            var values = metric.Value.ToArray();
            if (values.Length > 0)
            {
                var summary = new MetricSummary
                {
                    Min = values.Min(),
                    Max = values.Max(),
                    Average = values.Average(),
                    Sum = values.Sum(),
                    Count = values.Length,
                    StandardDeviation = CalculateStandardDeviation(values)
                };
                
                if (_metricTags.TryGetValue(metric.Key, out var tags))
                {
                    summary.Tags = new Dictionary<string, string>(tags);
                }
                
                snapshot.Metrics[metric.Key] = summary;
            }
        }
        
        // Copy events and exceptions
        snapshot.Events = new Dictionary<string, int>(_events);
        snapshot.Exceptions = new Dictionary<string, int>(_exceptions);
        
        return snapshot;
    }

    public async Task ExportMetricsAsync(ITelemetryExporter exporter)
    {
        try
        {
            var snapshot = GetSnapshot();
            await exporter.ExportAsync(snapshot);
            _logger.LogInformation("Metrics exported successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export metrics");
        }
    }

    private double CalculateStandardDeviation(double[] values)
    {
        if (values.Length <= 1) return 0;
        
        var average = values.Average();
        var variance = values.Select(v => Math.Pow(v - average, 2)).Average();
        return Math.Sqrt(variance);
    }

    private void CapturePerformanceMetrics(object? state)
    {
        try
        {
            var performance = CaptureCurrentPerformance();
            
            RecordMetric("performance.cpu_usage", performance.CpuUsage);
            RecordMetric("performance.memory_usage", performance.MemoryUsage);
            RecordMetric("performance.thread_count", performance.ThreadCount);
            RecordMetric("performance.allocated_bytes", performance.AllocatedBytes);
            RecordMetric("performance.gc_collections", performance.GarbageCollections);
            
            _lastPerformanceSnapshot = performance;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to capture performance metrics");
        }
    }

    private PerformanceSummary CaptureCurrentPerformance()
    {
        _currentProcess.Refresh();
        
        var gcCount = GC.CollectionCount(0) + GC.CollectionCount(1) + GC.CollectionCount(2);
        
        return new PerformanceSummary
        {
            CpuUsage = _currentProcess.TotalProcessorTime.TotalMilliseconds,
            MemoryUsage = _currentProcess.WorkingSet64,
            ThreadCount = _currentProcess.Threads.Count,
            TotalProcessorTime = _currentProcess.TotalProcessorTime,
            GarbageCollections = gcCount - _lastGcCount,
            AllocatedBytes = GC.GetTotalMemory(false)
        };
    }

    public void Dispose()
    {
        _performanceTimer?.Dispose();
        _currentProcess?.Dispose();
        _logger.LogInformation("Telemetry manager disposed");
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// Timer scope for automatic timing measurements
/// </summary>
internal class TimerScope : IDisposable
{
    private readonly TelemetryManager _telemetryManager;
    private readonly string _name;
    private readonly Dictionary<string, string>? _tags;
    private readonly Stopwatch _stopwatch;

    public TimerScope(TelemetryManager telemetryManager, string name, Dictionary<string, string>? tags)
    {
        _telemetryManager = telemetryManager;
        _name = name;
        _tags = tags;
        _stopwatch = Stopwatch.StartNew();
    }

    public void Dispose()
    {
        _stopwatch.Stop();
        _telemetryManager.RecordMetric(_name, _stopwatch.ElapsedMilliseconds, _tags);
    }
}

/// <summary>
/// Console telemetry exporter for development/testing
/// </summary>
public class ConsoleTelemetryExporter : ITelemetryExporter
{
    private readonly ILogger<ConsoleTelemetryExporter> _logger;

    public ConsoleTelemetryExporter(ILogger<ConsoleTelemetryExporter> logger)
    {
        _logger = logger;
    }

    public Task ExportAsync(TelemetrySnapshot snapshot)
    {
        _logger.LogInformation("=== Telemetry Snapshot at {Timestamp} ===", snapshot.Timestamp);
        
        _logger.LogInformation("Performance Metrics:");
        _logger.LogInformation("  CPU Usage: {CpuUsage:F2}ms", snapshot.Performance.CpuUsage);
        _logger.LogInformation("  Memory Usage: {MemoryUsage:N0} bytes", snapshot.Performance.MemoryUsage);
        _logger.LogInformation("  Thread Count: {ThreadCount}", snapshot.Performance.ThreadCount);
        _logger.LogInformation("  GC Collections: {GcCollections}", snapshot.Performance.GarbageCollections);
        
        if (snapshot.Metrics.Any())
        {
            _logger.LogInformation("Custom Metrics:");
            foreach (var metric in snapshot.Metrics)
            {
                _logger.LogInformation("  {MetricName}: Avg={Average:F2}, Min={Min:F2}, Max={Max:F2}, Count={Count}",
                    metric.Key, metric.Value.Average, metric.Value.Min, metric.Value.Max, metric.Value.Count);
            }
        }
        
        if (snapshot.Events.Any())
        {
            _logger.LogInformation("Events:");
            foreach (var evt in snapshot.Events)
            {
                _logger.LogInformation("  {EventName}: {Count}", evt.Key, evt.Value);
            }
        }
        
        if (snapshot.Exceptions.Any())
        {
            _logger.LogWarning("Exceptions:");
            foreach (var ex in snapshot.Exceptions)
            {
                _logger.LogWarning("  {ExceptionType}: {Count}", ex.Key, ex.Value);
            }
        }
        
        return Task.CompletedTask;
    }
}

/// <summary>
/// File-based telemetry exporter for persistent logging
/// </summary>
public class FileTelemetryExporter : ITelemetryExporter
{
    private readonly string _filePath;
    private readonly ILogger<FileTelemetryExporter> _logger;

    public FileTelemetryExporter(string filePath, ILogger<FileTelemetryExporter> logger)
    {
        _filePath = filePath;
        _logger = logger;
    }

    public async Task ExportAsync(TelemetrySnapshot snapshot)
    {
        try
        {
            var json = JsonSerializer.Serialize(snapshot, new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
            
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            
            await File.WriteAllTextAsync(_filePath, json);
            _logger.LogDebug(new EventId(1), "Telemetry exported to {FilePath}", _filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export telemetry to file {FilePath}", _filePath);
        }
    }
}