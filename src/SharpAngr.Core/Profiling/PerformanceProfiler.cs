using System.Diagnostics;
using System.Collections.Concurrent;
using System.Text;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.DataFlow;
using SharpAngr.Core.Analysis.Binary;
using SharpAngr.Core.Analysis;
using SharpAngr.Core.Analysis.Decompilation;
using SharpAngr.Core.Security;
using SharpAngr.Core.Loading;
using SharpAngr.Core.Common;

namespace SharpAngr.Core.Profiling;

/// <summary>
/// Comprehensive performance profiling system for SharpAngr analysis pipeline.
/// Identifies bottlenecks and optimization opportunities across all analysis components.
/// </summary>
public class PerformanceProfiler
{
    private readonly ConcurrentDictionary<string, PerformanceMetric> _metrics;
    private readonly ConcurrentDictionary<string, Stopwatch> _activeTimers;
    private readonly PerformanceCounterCache _counters;
    private readonly MemoryProfiler _memoryProfiler;
    private readonly ThreadingProfiler _threadingProfiler;
    private readonly ProfilerConfiguration _config;
    
    public PerformanceProfiler(ProfilerConfiguration? config = null)
    {
        _metrics = new ConcurrentDictionary<string, PerformanceMetric>();
        _activeTimers = new ConcurrentDictionary<string, Stopwatch>();
        _counters = new PerformanceCounterCache();
        _memoryProfiler = new MemoryProfiler();
        _threadingProfiler = new ThreadingProfiler();
        _config = config ?? new ProfilerConfiguration();
        
        if (_config.EnableSystemCounters)
        {
            InitializeSystemCounters();
        }
    }
    
    /// <summary>
    /// Start profiling a specific operation
    /// </summary>
    public void StartOperation(string operationName, Dictionary<string, object>? metadata = null)
    {
        if (!_config.IsEnabled) return;
        
        var timer = Stopwatch.StartNew();
        _activeTimers[operationName] = timer;
        
        // Record start metrics
        var startMetric = new PerformanceMetric
        {
            OperationName = operationName,
            StartTime = DateTime.UtcNow,
            StartMemory = GC.GetTotalMemory(false),
            StartGCGen0 = GC.CollectionCount(0),
            StartGCGen1 = GC.CollectionCount(1),
            StartGCGen2 = GC.CollectionCount(2),
            ThreadId = Thread.CurrentThread.ManagedThreadId,
            Metadata = metadata ?? new Dictionary<string, object>()
        };
        
        _metrics[$"{operationName}_start"] = startMetric;
        
        if (_config.EnableDetailedProfiling)
        {
            _memoryProfiler.TakeSnapshot($"{operationName}_start");
            _threadingProfiler.RecordThreadStart(operationName);
        }
    }
    
    /// <summary>
    /// Stop profiling an operation and record results
    /// </summary>
    public PerformanceResult StopOperation(string operationName, Dictionary<string, object>? additionalData = null)
    {
        if (!_config.IsEnabled) return new PerformanceResult();
        
        if (!_activeTimers.TryRemove(operationName, out var timer))
        {
            throw new InvalidOperationException($"No active timer found for operation: {operationName}");
        }
        
        timer.Stop();
        
        var startMetric = _metrics[$"{operationName}_start"];
        var endMemory = GC.GetTotalMemory(false);
        
        var result = new PerformanceResult
        {
            OperationName = operationName,
            Duration = timer.Elapsed,
            StartTime = startMetric.StartTime,
            EndTime = DateTime.UtcNow,
            MemoryUsed = endMemory - startMetric.StartMemory,
            GCGen0Collections = GC.CollectionCount(0) - startMetric.StartGCGen0,
            GCGen1Collections = GC.CollectionCount(1) - startMetric.StartGCGen1,
            GCGen2Collections = GC.CollectionCount(2) - startMetric.StartGCGen2,
            ThreadId = Thread.CurrentThread.ManagedThreadId,
            AdditionalData = additionalData ?? new Dictionary<string, object>()
        };
        
        // Record detailed metrics if enabled
        if (_config.EnableDetailedProfiling)
        {
            _memoryProfiler.TakeSnapshot($"{operationName}_end");
            _threadingProfiler.RecordThreadEnd(operationName);
            
            result.MemorySnapshot = _memoryProfiler.GetMemoryUsage();
            result.ThreadingMetrics = _threadingProfiler.GetThreadingMetrics(operationName);
        }
        
        // Record system performance counters
        if (_config.EnableSystemCounters)
        {
            result.CpuUsage = _counters.GetCpuUsage();
            result.PrivateMemorySize = _counters.GetPrivateMemorySize();
            result.WorkingSet = _counters.GetWorkingSet();
        }
        
        // Store final metric
        var finalMetric = new PerformanceMetric
        {
            OperationName = operationName,
            Duration = result.Duration,
            MemoryUsed = result.MemoryUsed,
            Result = result
        };
        
        _metrics[operationName] = finalMetric;
        
        return result;
    }
    
    /// <summary>
    /// Profile a complete analysis pipeline
    /// </summary>
    public AnalysisPipelineProfile ProfileAnalysisPipeline(LoadedBinary binary)
    {
        var pipelineProfile = new AnalysisPipelineProfile
        {
            BinaryName = binary.Filename,
            BinarySize = (long)binary.Size,
            Architecture = binary.Architecture.Name,
            StartTime = DateTime.UtcNow
        };
        
        try
        {
            // Profile CFG construction
            StartOperation("CFG_Construction", new Dictionary<string, object>
            {
                ["binary_size"] = binary.Size,
                ["architecture"] = binary.Architecture.Name
            });
            
            var cfg = new CFGFast(binary, new CFGOptions());
            cfg.RunAnalysis();
            
            pipelineProfile.CFGProfile = StopOperation("CFG_Construction", new Dictionary<string, object>
            {
                ["functions_found"] = cfg.Functions.Count,
                ["basic_blocks"] = cfg.BasicBlocks.Count,
                ["edges"] = 0 // TODO: CFG edges not directly available
            });
            
            // Profile variable recovery for main functions
            var mainFunctions = cfg.Functions.Values.Take(_config.MaxFunctionsToProfile);
            var variableRecoveryProfiles = new List<PerformanceResult>();
            
            foreach (var function in mainFunctions)
            {
                StartOperation($"VariableRecovery_{function.Address:X}", new Dictionary<string, object>
                {
                    ["function_address"] = function.Address,
                    ["function_size"] = function.Size,
                    ["basic_blocks"] = function.BasicBlocks.Count
                });
                
                var varRecovery = new VariableRecovery(binary, cfg, function);
                var varResult = varRecovery.RecoverVariables();
                
                var varProfile = StopOperation($"VariableRecovery_{function.Address:X}", new Dictionary<string, object>
                {
                    ["variables_found"] = varResult.Count,
                    ["stack_variables"] = varResult.OfType<StackVariable>().Count(),
                    ["global_variables"] = varResult.OfType<GlobalVariable>().Count()
                });
                
                variableRecoveryProfiles.Add(varProfile);
            }
            
            pipelineProfile.VariableRecoveryProfiles = variableRecoveryProfiles;
            
            // Profile decompilation
            var decompilerProfiles = new List<PerformanceResult>();
            
            foreach (var function in mainFunctions.Take(_config.MaxDecompilationsToProfile))
            {
                StartOperation($"Decompilation_{function.Address:X}", new Dictionary<string, object>
                {
                    ["function_address"] = function.Address,
                    ["function_size"] = function.Size
                });
                
                var varRecovery = new VariableRecovery(binary, cfg, function);
                var structAnalysis = new StructuralAnalysis(cfg);
                var decompiler = new Decompiler(cfg, structAnalysis, varRecovery);
                var decompResult = decompiler.DecompileFunction(function);
                
                var decompProfile = StopOperation($"Decompilation_{function.Address:X}", new Dictionary<string, object>
                {
                    ["statements_generated"] = decompResult.SourceCode.Split(';').Length,
                    ["variables_found"] = decompResult.Variables.Count,
                    ["lines_of_code"] = decompResult.SourceCode.Split('\n').Length
                });
                
                decompilerProfiles.Add(decompProfile);
            }
            
            pipelineProfile.DecompilerProfiles = decompilerProfiles;
            
            // Profile security analysis
            StartOperation("SecurityAnalysis", new Dictionary<string, object>
            {
                ["functions_to_analyze"] = cfg.Functions.Count
            });
            
            var varRecoveryForSecurity = new VariableRecovery(cfg, (DataDependencyGraph)null!);
            var stackTracker = new StackPointerTracker(cfg, binary.Architecture);
            var securityAnalysis = new BufferOverflowDetector(cfg, varRecoveryForSecurity, stackTracker);
            var securityResult = securityAnalysis.Analyze();
            
            pipelineProfile.SecurityAnalysisProfile = StopOperation("SecurityAnalysis", new Dictionary<string, object>
            {
                ["vulnerabilities_found"] = securityResult.Vulnerabilities.Count,
                ["functions_analyzed"] = securityResult.FunctionsAnalyzed,
                ["high_severity_vulns"] = securityResult.Vulnerabilities.Count(v => v.Severity == VulnerabilitySeverity.High)
            });
            
            // Profile binary analysis tools
            StartOperation("BinaryAnalysisTools");
            
            var identifier = new Identifier(binary, cfg);
            var identifierResult = identifier.Identify();
            
            var hooker = new StaticHooker(binary, cfg, identifier);
            var hookResult = hooker.GenerateHooks();
            
            var typeInference = new TypeInference(cfg, varRecoveryForSecurity);
            var vtableFinder = new VtableFinder(binary, cfg, typeInference);
            var vtableResult = vtableFinder.Analyze();
            
            pipelineProfile.BinaryAnalysisProfile = StopOperation("BinaryAnalysisTools", new Dictionary<string, object>
            {
                ["library_functions_identified"] = identifierResult.IdentifiedFunctions.Count,
                ["hooks_generated"] = hookResult.HooksGenerated,
                ["vtables_found"] = vtableResult.VtablesFound,
                ["classes_identified"] = vtableResult.ClassesIdentified
            });
            
        }
        catch (Exception ex)
        {
            pipelineProfile.Error = ex;
        }
        finally
        {
            pipelineProfile.EndTime = DateTime.UtcNow;
            pipelineProfile.TotalDuration = pipelineProfile.EndTime - pipelineProfile.StartTime;
        }
        
        return pipelineProfile;
    }
    
    /// <summary>
    /// Get current analysis performance data (async compatible)
    /// </summary>
    public async Task<PerformanceBottleneck> GetCurrentAnalysis()
    {
        await Task.CompletedTask; // For async compatibility
        
        // Create a current analysis bottleneck from recent metrics
        var currentBottleneck = new PerformanceBottleneck
        {
            OperationType = "Current Analysis",
            AverageExecutionTime = TimeSpan.FromMilliseconds(GetAverageExecutionTimeMs()),
            TotalExecutionTime = TimeSpan.FromMilliseconds(GetTotalExecutionTimeMs()),
            OperationCount = GetCurrentOperationCount(),
            Severity = BottleneckSeverity.Low,
            RecommendedAction = "Monitor performance"
        };
        
        return currentBottleneck;
    }
    
    private double GetAverageExecutionTimeMs()
    {
        if (_metrics.Count == 0) return 0;
        return _metrics.Values.Select(p => p.OperationDuration.TotalMilliseconds).Average();
    }
    
    private double GetTotalExecutionTimeMs()
    {
        return _metrics.Values.Sum(p => p.OperationDuration.TotalMilliseconds);
    }
    
    private int GetCurrentOperationCount()
    {
        return _metrics.Count;
    }
    
    /// <summary>
    /// Get all recorded performance metrics
    /// </summary>
    public IReadOnlyDictionary<string, PerformanceMetric> GetMetrics() => _metrics;
    
    /// <summary>
    /// Generate comprehensive performance report
    /// </summary>
    public PerformanceReport GenerateReport()
    {
        var report = new PerformanceReport
        {
            GeneratedAt = DateTime.UtcNow,
            TotalOperations = _metrics.Count,
            Configuration = _config
        };
        
        // Analyze metrics by operation type
        var operationGroups = _metrics.Values
            .Where(m => m.Duration.HasValue)
            .GroupBy(m => GetOperationType(m.OperationName))
            .ToDictionary(g => g.Key, g => g.ToList());
        
        foreach (var (operationType, metrics) in operationGroups)
        {
            var analysis = new OperationTypeAnalysis
            {
                OperationType = operationType,
                OperationCount = metrics.Count,
                TotalDuration = TimeSpan.FromTicks(metrics.Sum(m => m.Duration!.Value.Ticks)),
                AverageDuration = TimeSpan.FromTicks((long)metrics.Average(m => m.Duration!.Value.Ticks)),
                MinDuration = metrics.Min(m => m.Duration!.Value),
                MaxDuration = metrics.Max(m => m.Duration!.Value),
                TotalMemoryUsed = metrics.Sum(m => m.MemoryUsed),
                AverageMemoryUsed = (long)metrics.Average(m => m.MemoryUsed),
                TotalGCCollections = metrics.Sum(m => (m.Result?.GCGen0Collections ?? 0) + 
                                                     (m.Result?.GCGen1Collections ?? 0) + 
                                                     (m.Result?.GCGen2Collections ?? 0))
            };
            
            report.OperationAnalyses[operationType] = analysis;
        }
        
        // Identify bottlenecks
        report.Bottlenecks = IdentifyBottlenecks(operationGroups);
        
        // Memory analysis
        if (_config.EnableDetailedProfiling)
        {
            report.MemoryAnalysis = _memoryProfiler.GenerateReport();
            report.ThreadingAnalysis = _threadingProfiler.GenerateReport();
        }
        
        // System resource analysis
        if (_config.EnableSystemCounters)
        {
            report.SystemResourceAnalysis = _counters.GenerateReport();
        }
        
        return report;
    }
    
    /// <summary>
    /// Generate optimization recommendations based on profiling data
    /// </summary>
    public List<OptimizationRecommendation> GenerateOptimizationRecommendations()
    {
        var recommendations = new List<OptimizationRecommendation>();
        var metrics = _metrics.Values.Where(m => m.Duration.HasValue).ToList();
        
        // Analyze slow operations
        var slowOperations = metrics
            .Where(m => m.Duration!.Value > _config.SlowOperationThreshold)
            .OrderByDescending(m => m.Duration!.Value)
            .Take(10);
        
        foreach (var operation in slowOperations)
        {
            recommendations.Add(new OptimizationRecommendation
            {
                Type = OptimizationType.Performance,
                Severity = RecommendationSeverity.High,
                Title = $"Optimize {operation.OperationName}",
                Description = $"Operation takes {operation.Duration!.Value.TotalMilliseconds:F2}ms, " +
                             $"consider optimization or parallelization",
                TargetOperation = operation.OperationName,
                EstimatedImpact = CalculatePerformanceImpact(operation)
            });
        }
        
        // Analyze memory-heavy operations
        var memoryHeavyOps = metrics
            .Where(m => m.MemoryUsed > _config.HighMemoryUsageThreshold)
            .OrderByDescending(m => m.MemoryUsed);
        
        foreach (var operation in memoryHeavyOps)
        {
            recommendations.Add(new OptimizationRecommendation
            {
                Type = OptimizationType.Memory,
                Severity = RecommendationSeverity.Medium,
                Title = $"Reduce memory usage in {operation.OperationName}",
                Description = $"Operation uses {operation.MemoryUsed / (1024 * 1024):F1}MB, " +
                             $"consider streaming or caching optimizations",
                TargetOperation = operation.OperationName,
                EstimatedImpact = CalculateMemoryImpact(operation)
            });
        }
        
        // Analyze GC pressure
        var gcHeavyOps = metrics
            .Where(m => m.Result != null && 
                       (m.Result.GCGen0Collections + m.Result.GCGen1Collections + m.Result.GCGen2Collections) > 
                       _config.HighGCCollectionThreshold)
            .OrderByDescending(m => m.Result!.GCGen0Collections + m.Result.GCGen1Collections + m.Result.GCGen2Collections);
        
        foreach (var operation in gcHeavyOps)
        {
            recommendations.Add(new OptimizationRecommendation
            {
                Type = OptimizationType.GarbageCollection,
                Severity = RecommendationSeverity.Medium,
                Title = $"Reduce GC pressure in {operation.OperationName}",
                Description = $"Operation triggers {operation.Result!.GCGen0Collections + operation.Result.GCGen1Collections + operation.Result.GCGen2Collections} " +
                             $"garbage collections, consider object pooling or reduced allocations",
                TargetOperation = operation.OperationName,
                EstimatedImpact = CalculateGCImpact(operation)
            });
        }
        
        return recommendations;
    }
    
    /// <summary>
    /// Compare performance with baseline measurements
    /// </summary>
    public PerformanceComparison CompareWithBaseline(PerformanceReport baseline)
    {
        var currentReport = GenerateReport();
        
        return new PerformanceComparison
        {
            BaselineReport = baseline,
            CurrentReport = currentReport,
            ComparisonDate = DateTime.UtcNow,
            Improvements = CalculateImprovements(baseline, currentReport),
            Regressions = CalculateRegressions(baseline, currentReport),
            OverallPerformanceChange = CalculateOverallChange(baseline, currentReport)
        };
    }
    
    private void InitializeSystemCounters()
    {
        _counters.Initialize();
    }
    
    private string GetOperationType(string operationName)
    {
        if (operationName.Contains("CFG")) return "CFG_Construction";
        if (operationName.Contains("VariableRecovery")) return "Variable_Recovery";
        if (operationName.Contains("Decompilation")) return "Decompilation";
        if (operationName.Contains("Security")) return "Security_Analysis";
        if (operationName.Contains("Binary")) return "Binary_Analysis";
        return "Other";
    }
    
    private List<PerformanceBottleneck> IdentifyBottlenecks(
        Dictionary<string, List<PerformanceMetric>> operationGroups)
    {
        var bottlenecks = new List<PerformanceBottleneck>();
        
        foreach (var (operationType, metrics) in operationGroups)
        {
            var totalTime = metrics.Sum(m => m.Duration!.Value.TotalMilliseconds);
            var averageTime = metrics.Average(m => m.Duration!.Value.TotalMilliseconds);
            
            if (averageTime > _config.BottleneckThresholdMs)
            {
                bottlenecks.Add(new PerformanceBottleneck
                {
                    OperationType = operationType,
                    AverageExecutionTime = TimeSpan.FromMilliseconds(averageTime),
                    TotalExecutionTime = TimeSpan.FromMilliseconds(totalTime),
                    OperationCount = metrics.Count,
                    Severity = averageTime > _config.CriticalBottleneckThresholdMs ? 
                        BottleneckSeverity.Critical : BottleneckSeverity.High,
                    RecommendedAction = GenerateBottleneckRecommendation(operationType, averageTime)
                });
            }
        }
        
        return bottlenecks.OrderByDescending(b => b.AverageExecutionTime).ToList();
    }
    
    private string GenerateBottleneckRecommendation(string operationType, double averageTimeMs)
    {
        return operationType switch
        {
            "CFG_Construction" => "Consider parallel CFG construction or incremental updates",
            "Variable_Recovery" => "Optimize variable tracking algorithms or reduce scope",
            "Decompilation" => "Implement expression caching or simplify output generation",
            "Security_Analysis" => "Parallelize vulnerability detection or focus on high-risk functions",
            "Binary_Analysis" => "Cache analysis results or use more efficient algorithms",
            _ => "Review algorithm complexity and consider optimization"
        };
    }
    
    private double CalculatePerformanceImpact(PerformanceMetric operation)
    {
        // Calculate potential performance improvement as percentage
        var durationMs = operation.Duration!.Value.TotalMilliseconds;
        var baseline = _config.SlowOperationThreshold.TotalMilliseconds;
        return Math.Min(100.0, ((durationMs - baseline) / baseline) * 100.0);
    }
    
    private double CalculateMemoryImpact(PerformanceMetric operation)
    {
        // Calculate potential memory savings as percentage
        var memoryMB = operation.MemoryUsed / (1024.0 * 1024.0);
        var baseline = _config.HighMemoryUsageThreshold / (1024.0 * 1024.0);
        return Math.Min(100.0, ((memoryMB - baseline) / baseline) * 100.0);
    }
    
    private double CalculateGCImpact(PerformanceMetric operation)
    {
        // Calculate potential GC reduction impact
        var gcCollections = (operation.Result?.GCGen0Collections ?? 0) + 
                           (operation.Result?.GCGen1Collections ?? 0) + 
                           (operation.Result?.GCGen2Collections ?? 0);
        var baseline = _config.HighGCCollectionThreshold;
        return Math.Min(100.0, ((gcCollections - baseline) / (double)baseline) * 100.0);
    }
    
    private List<PerformanceChange> CalculateImprovements(PerformanceReport baseline, PerformanceReport current)
    {
        var improvements = new List<PerformanceChange>();
        
        foreach (var (operationType, currentAnalysis) in current.OperationAnalyses)
        {
            if (baseline.OperationAnalyses.TryGetValue(operationType, out var baselineAnalysis))
            {
                var improvementPercent = ((baselineAnalysis.AverageDuration.TotalMilliseconds - 
                                         currentAnalysis.AverageDuration.TotalMilliseconds) / 
                                         baselineAnalysis.AverageDuration.TotalMilliseconds) * 100.0;
                
                if (improvementPercent > 5.0) // At least 5% improvement
                {
                    improvements.Add(new PerformanceChange
                    {
                        OperationType = operationType,
                        ChangePercent = improvementPercent,
                        BaselineValue = baselineAnalysis.AverageDuration,
                        CurrentValue = currentAnalysis.AverageDuration,
                        ChangeType = PerformanceChangeType.Improvement
                    });
                }
            }
        }
        
        return improvements.OrderByDescending(i => i.ChangePercent).ToList();
    }
    
    private List<PerformanceChange> CalculateRegressions(PerformanceReport baseline, PerformanceReport current)
    {
        var regressions = new List<PerformanceChange>();
        
        foreach (var (operationType, currentAnalysis) in current.OperationAnalyses)
        {
            if (baseline.OperationAnalyses.TryGetValue(operationType, out var baselineAnalysis))
            {
                var regressionPercent = ((currentAnalysis.AverageDuration.TotalMilliseconds - 
                                        baselineAnalysis.AverageDuration.TotalMilliseconds) / 
                                        baselineAnalysis.AverageDuration.TotalMilliseconds) * 100.0;
                
                if (regressionPercent > 5.0) // At least 5% regression
                {
                    regressions.Add(new PerformanceChange
                    {
                        OperationType = operationType,
                        ChangePercent = regressionPercent,
                        BaselineValue = baselineAnalysis.AverageDuration,
                        CurrentValue = currentAnalysis.AverageDuration,
                        ChangeType = PerformanceChangeType.Regression
                    });
                }
            }
        }
        
        return regressions.OrderByDescending(r => r.ChangePercent).ToList();
    }
    
    private double CalculateOverallChange(PerformanceReport baseline, PerformanceReport current)
    {
        var baselineTotal = baseline.OperationAnalyses.Values.Sum(a => a.TotalDuration.TotalMilliseconds);
        var currentTotal = current.OperationAnalyses.Values.Sum(a => a.TotalDuration.TotalMilliseconds);
        
        if (baselineTotal == 0) return 0.0;
        
        return ((currentTotal - baselineTotal) / baselineTotal) * 100.0;
    }
}

/// <summary>
/// Profiler configuration options
/// </summary>
public class ProfilerConfiguration
{
    public bool IsEnabled { get; set; } = true;
    public bool EnableDetailedProfiling { get; set; } = true;
    public bool EnableSystemCounters { get; set; } = true;
    public int MaxFunctionsToProfile { get; set; } = 50;
    public int MaxDecompilationsToProfile { get; set; } = 10;
    public TimeSpan SlowOperationThreshold { get; set; } = TimeSpan.FromSeconds(1);
    public long HighMemoryUsageThreshold { get; set; } = 100 * 1024 * 1024; // 100MB
    public int HighGCCollectionThreshold { get; set; } = 10;
    public double BottleneckThresholdMs { get; set; } = 500;
    public double CriticalBottleneckThresholdMs { get; set; } = 2000;
}

/// <summary>
/// Performance metric for a single operation
/// </summary>
public class PerformanceMetric
{
    public string OperationName { get; set; } = "";
    public DateTime StartTime { get; set; }
    public TimeSpan? Duration { get; set; }
    public long MemoryUsed { get; set; }
    public long StartMemory { get; set; }
    public int StartGCGen0 { get; set; }
    public int StartGCGen1 { get; set; }
    public int StartGCGen2 { get; set; }
    public int ThreadId { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
    public PerformanceResult? Result { get; set; }
    
    /// <summary>
    /// Alias for Duration for compatibility
    /// </summary>
    public TimeSpan OperationDuration => Duration ?? TimeSpan.Zero;
}

/// <summary>
/// Complete performance result for an operation
/// </summary>
public class PerformanceResult
{
    public string OperationName { get; set; } = "";
    public TimeSpan Duration { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public long MemoryUsed { get; set; }
    public int GCGen0Collections { get; set; }
    public int GCGen1Collections { get; set; }
    public int GCGen2Collections { get; set; }
    public int ThreadId { get; set; }
    public Dictionary<string, object> AdditionalData { get; set; } = new();
    public MemoryUsageSnapshot? MemorySnapshot { get; set; }
    public ThreadingMetrics? ThreadingMetrics { get; set; }
    public double? CpuUsage { get; set; }
    public long? PrivateMemorySize { get; set; }
    public long? WorkingSet { get; set; }
}

/// <summary>
/// Complete analysis pipeline profiling results
/// </summary>
public class AnalysisPipelineProfile
{
    public string BinaryName { get; set; } = "";
    public long BinarySize { get; set; }
    public string Architecture { get; set; } = "";
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public TimeSpan TotalDuration { get; set; }
    public Exception? Error { get; set; }
    
    public PerformanceResult? CFGProfile { get; set; }
    public List<PerformanceResult> VariableRecoveryProfiles { get; set; } = new();
    public List<PerformanceResult> DecompilerProfiles { get; set; } = new();
    public PerformanceResult? SecurityAnalysisProfile { get; set; }
    public PerformanceResult? BinaryAnalysisProfile { get; set; }
}

/// <summary>
/// Comprehensive performance report
/// </summary>
public class PerformanceReport
{
    public DateTime GeneratedAt { get; set; }
    public int TotalOperations { get; set; }
    public ProfilerConfiguration Configuration { get; set; } = new();
    public Dictionary<string, OperationTypeAnalysis> OperationAnalyses { get; set; } = new();
    public List<PerformanceBottleneck> Bottlenecks { get; set; } = new();
    public MemoryAnalysisReport? MemoryAnalysis { get; set; }
    public ThreadingAnalysisReport? ThreadingAnalysis { get; set; }
    public SystemResourceAnalysisReport? SystemResourceAnalysis { get; set; }
}

/// <summary>
/// Analysis for a specific type of operation
/// </summary>
public class OperationTypeAnalysis
{
    public string OperationType { get; set; } = "";
    public int OperationCount { get; set; }
    public TimeSpan TotalDuration { get; set; }
    public TimeSpan AverageDuration { get; set; }
    public TimeSpan MinDuration { get; set; }
    public TimeSpan MaxDuration { get; set; }
    public long TotalMemoryUsed { get; set; }
    public long AverageMemoryUsed { get; set; }
    public int TotalGCCollections { get; set; }
}

/// <summary>
/// Performance bottleneck identification
/// </summary>
public class PerformanceBottleneck
{
    public string OperationType { get; set; } = "";
    public TimeSpan AverageExecutionTime { get; set; }
    public TimeSpan TotalExecutionTime { get; set; }
    public int OperationCount { get; set; }
    public BottleneckSeverity Severity { get; set; }
    public string RecommendedAction { get; set; } = "";
}

/// <summary>
/// Optimization recommendation
/// </summary>
public class OptimizationRecommendation
{
    public OptimizationType Type { get; set; }
    public RecommendationSeverity Severity { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string TargetOperation { get; set; } = "";
    public double EstimatedImpact { get; set; }
}

/// <summary>
/// Performance comparison between baseline and current
/// </summary>
public class PerformanceComparison
{
    public PerformanceReport BaselineReport { get; set; } = new();
    public PerformanceReport CurrentReport { get; set; } = new();
    public DateTime ComparisonDate { get; set; }
    public List<PerformanceChange> Improvements { get; set; } = new();
    public List<PerformanceChange> Regressions { get; set; } = new();
    public double OverallPerformanceChange { get; set; }
}

/// <summary>
/// Performance change information
/// </summary>
public class PerformanceChange
{
    public string OperationType { get; set; } = "";
    public double ChangePercent { get; set; }
    public object BaselineValue { get; set; } = new();
    public object CurrentValue { get; set; } = new();
    public PerformanceChangeType ChangeType { get; set; }
}

// Supporting classes for memory and threading profiling
public class MemoryProfiler
{
    private readonly Dictionary<string, MemoryUsageSnapshot> _snapshots = new();
    
    public void TakeSnapshot(string name)
    {
        _snapshots[name] = new MemoryUsageSnapshot
        {
            Timestamp = DateTime.UtcNow,
            TotalMemory = GC.GetTotalMemory(false),
            Gen0Collections = GC.CollectionCount(0),
            Gen1Collections = GC.CollectionCount(1),
            Gen2Collections = GC.CollectionCount(2)
        };
    }
    
    public MemoryUsageSnapshot GetMemoryUsage()
    {
        return new MemoryUsageSnapshot
        {
            Timestamp = DateTime.UtcNow,
            TotalMemory = GC.GetTotalMemory(false),
            Gen0Collections = GC.CollectionCount(0),
            Gen1Collections = GC.CollectionCount(1),
            Gen2Collections = GC.CollectionCount(2)
        };
    }
    
    public MemoryAnalysisReport GenerateReport()
    {
        return new MemoryAnalysisReport
        {
            Snapshots = _snapshots.Values.ToList(),
            PeakMemoryUsage = _snapshots.Values.Max(s => s.TotalMemory),
            TotalGCCollections = _snapshots.Values.Max(s => s.Gen0Collections + s.Gen1Collections + s.Gen2Collections)
        };
    }
}

public class ThreadingProfiler
{
    private readonly ConcurrentDictionary<string, ThreadingMetrics> _metrics = new();
    
    public void RecordThreadStart(string operation)
    {
        _metrics.AddOrUpdate(operation, 
            new ThreadingMetrics { ThreadId = Thread.CurrentThread.ManagedThreadId, StartTime = DateTime.UtcNow },
            (key, existing) => existing);
    }
    
    public void RecordThreadEnd(string operation)
    {
        if (_metrics.TryGetValue(operation, out var metrics))
        {
            metrics.EndTime = DateTime.UtcNow;
        }
    }
    
    public ThreadingMetrics? GetThreadingMetrics(string operation)
    {
        return _metrics.GetValueOrDefault(operation);
    }
    
    public ThreadingAnalysisReport GenerateReport()
    {
        return new ThreadingAnalysisReport
        {
            TotalOperations = _metrics.Count,
            UniqueThreads = _metrics.Values.Select(m => m.ThreadId).Distinct().Count(),
            AverageExecutionTime = TimeSpan.FromTicks((long)_metrics.Values
                .Where(m => m.EndTime.HasValue)
                .Average(m => (m.EndTime!.Value - m.StartTime).Ticks))
        };
    }
}

public class PerformanceCounterCache
{
    private Process? _currentProcess;
    
    public void Initialize()
    {
        _currentProcess = Process.GetCurrentProcess();
    }
    
    public double GetCpuUsage()
    {
        // Implementation would use performance counters
        return 0.0; // Placeholder
    }
    
    public long GetPrivateMemorySize()
    {
        return _currentProcess?.PrivateMemorySize64 ?? 0;
    }
    
    public long GetWorkingSet()
    {
        return _currentProcess?.WorkingSet64 ?? 0;
    }
    
    public SystemResourceAnalysisReport GenerateReport()
    {
        return new SystemResourceAnalysisReport
        {
            AverageCpuUsage = GetCpuUsage(),
            PeakPrivateMemory = GetPrivateMemorySize(),
            PeakWorkingSet = GetWorkingSet()
        };
    }
}

// Supporting data structures
public class MemoryUsageSnapshot
{
    public DateTime Timestamp { get; set; }
    public long TotalMemory { get; set; }
    public int Gen0Collections { get; set; }
    public int Gen1Collections { get; set; }
    public int Gen2Collections { get; set; }
}

public class ThreadingMetrics
{
    public int ThreadId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
}

public class MemoryAnalysisReport
{
    public List<MemoryUsageSnapshot> Snapshots { get; set; } = new();
    public long PeakMemoryUsage { get; set; }
    public int TotalGCCollections { get; set; }
}

public class ThreadingAnalysisReport
{
    public int TotalOperations { get; set; }
    public int UniqueThreads { get; set; }
    public TimeSpan AverageExecutionTime { get; set; }
}

public class SystemResourceAnalysisReport
{
    public double AverageCpuUsage { get; set; }
    public long PeakPrivateMemory { get; set; }
    public long PeakWorkingSet { get; set; }
}

// Enums
public enum BottleneckSeverity
{
    Low,
    Medium,
    High,
    Critical
}

public enum OptimizationType
{
    Performance,
    Memory,
    GarbageCollection,
    Threading,
    Algorithm
}

public enum RecommendationSeverity
{
    Low,
    Medium,
    High,
    Critical
}

public enum PerformanceChangeType
{
    Improvement,
    Regression
}