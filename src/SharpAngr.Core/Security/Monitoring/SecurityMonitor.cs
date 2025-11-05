using Microsoft.Extensions.Logging;
using SharpAngr.Core.Logging;
using SharpAngr.Core.Security;
using System.Collections.Concurrent;
using System.Text.Json;

namespace SharpAngr.Core.Security.Monitoring;

/// <summary>
/// Real-time security monitoring and threat detection system
/// </summary>
public interface ISecurityMonitor
{
    /// <summary>
    /// Start security monitoring
    /// </summary>
    Task StartMonitoringAsync();
    
    /// <summary>
    /// Stop security monitoring
    /// </summary>
    Task StopMonitoringAsync();
    
    /// <summary>
    /// Register threat detection rule
    /// </summary>
    void RegisterThreatRule(IThreatDetectionRule rule);
    
    /// <summary>
    /// Process security event for threat detection
    /// </summary>
    Task ProcessSecurityEventAsync(SecurityEvent securityEvent);
    
    /// <summary>
    /// Get current threat assessment
    /// </summary>
    ThreatAssessment GetCurrentThreatAssessment();
    
    /// <summary>
    /// Get security dashboard data
    /// </summary>
    SecurityDashboard GetSecurityDashboard();
    
    /// <summary>
    /// Generate security report
    /// </summary>
    Task<SecurityReport> GenerateSecurityReportAsync(TimeSpan period);
    
    /// <summary>
    /// Configure monitoring settings
    /// </summary>
    void ConfigureMonitoring(SecurityMonitoringOptions options);
}

/// <summary>
/// Threat detection rule interface
/// </summary>
public interface IThreatDetectionRule
{
    /// <summary>
    /// Rule identifier
    /// </summary>
    string RuleId { get; }
    
    /// <summary>
    /// Rule name
    /// </summary>
    string RuleName { get; }
    
    /// <summary>
    /// Rule description
    /// </summary>
    string Description { get; }
    
    /// <summary>
    /// Threat severity level
    /// </summary>
    ThreatSeverity Severity { get; }
    
    /// <summary>
    /// Evaluate security event against rule
    /// </summary>
    Task<ThreatDetectionResult> EvaluateAsync(SecurityEvent securityEvent);
}

/// <summary>
/// Threat detection result
/// </summary>
public class ThreatDetectionResult
{
    public bool ThreatDetected { get; set; }
    public ThreatSeverity Severity { get; set; }
    public string ThreatType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public Dictionary<string, object> Evidence { get; set; } = new();
    public List<string> RecommendedActions { get; set; } = new();
    public DateTime DetectedAt { get; set; }
}

/// <summary>
/// Current threat assessment
/// </summary>
public class ThreatAssessment
{
    public ThreatLevel OverallThreatLevel { get; set; }
    public List<ActiveThreat> ActiveThreats { get; set; } = new();
    public List<ThreatIndicator> ThreatIndicators { get; set; } = new();
    public SecurityStatus SecurityStatus { get; set; }
    public DateTime AssessedAt { get; set; }
    public Dictionary<string, object> Metrics { get; set; } = new();
}

/// <summary>
/// Active threat information
/// </summary>
public class ActiveThreat
{
    public string ThreatId { get; set; } = Guid.NewGuid().ToString();
    public string ThreatType { get; set; } = string.Empty;
    public ThreatSeverity Severity { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime FirstDetected { get; set; }
    public DateTime LastSeen { get; set; }
    public int OccurrenceCount { get; set; }
    public string Source { get; set; } = string.Empty;
    public ThreatStatus Status { get; set; }
    public Dictionary<string, object> Context { get; set; } = new();
}

/// <summary>
/// Threat indicator
/// </summary>
public class ThreatIndicator
{
    public string IndicatorId { get; set; } = Guid.NewGuid().ToString();
    public string IndicatorType { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public ThreatSeverity Severity { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Source { get; set; } = string.Empty;
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Security dashboard data
/// </summary>
public class SecurityDashboard
{
    public SecurityOverview Overview { get; set; } = new();
    public List<ThreatAlert> RecentAlerts { get; set; } = new();
    public SecurityMetrics Metrics { get; set; } = new();
    public List<SecurityTrend> Trends { get; set; } = new();
    public SystemHealth SystemHealth { get; set; } = new();
    public DateTime GeneratedAt { get; set; }
}

/// <summary>
/// Security overview
/// </summary>
public class SecurityOverview
{
    public ThreatLevel ThreatLevel { get; set; }
    public int ActiveThreats { get; set; }
    public int BlockedAttacks { get; set; }
    public int SecurityEvents { get; set; }
    public double SecurityScore { get; set; }
    public TimeSpan MonitoringUptime { get; set; }
}

/// <summary>
/// Threat alert
/// </summary>
public class ThreatAlert
{
    public string AlertId { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ThreatSeverity Severity { get; set; }
    public DateTime Timestamp { get; set; }
    public string Source { get; set; } = string.Empty;
    public AlertStatus Status { get; set; }
    public Dictionary<string, object> Details { get; set; } = new();
}

/// <summary>
/// Security trend data
/// </summary>
public class SecurityTrend
{
    public string MetricName { get; set; } = string.Empty;
    public List<DataPoint> DataPoints { get; set; } = new();
    public TrendDirection Direction { get; set; }
    public double ChangePercentage { get; set; }
}

/// <summary>
/// Data point for trends
/// </summary>
public class DataPoint
{
    public DateTime Timestamp { get; set; }
    public double Value { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// System health information
/// </summary>
public class SystemHealth
{
    public HealthStatus OverallHealth { get; set; }
    public List<HealthIndicator> Indicators { get; set; } = new();
    public Dictionary<string, double> Performance { get; set; } = new();
    public DateTime LastCheck { get; set; }
}

/// <summary>
/// Health indicator
/// </summary>
public class HealthIndicator
{
    public string Name { get; set; } = string.Empty;
    public HealthStatus Status { get; set; }
    public string Description { get; set; } = string.Empty;
    public double Value { get; set; }
    public string Unit { get; set; } = string.Empty;
}

/// <summary>
/// Security report
/// </summary>
public class SecurityReport
{
    public DateTime GeneratedAt { get; set; }
    public TimeSpan ReportPeriod { get; set; }
    public SecurityReportSummary Summary { get; set; } = new();
    public List<ThreatAnalysis> ThreatAnalyses { get; set; } = new();
    public List<SecurityIncident> Incidents { get; set; } = new();
    public List<SecurityRecommendation> Recommendations { get; set; } = new();
    public Dictionary<string, object> Statistics { get; set; } = new();
}

/// <summary>
/// Security report summary
/// </summary>
public class SecurityReportSummary
{
    public int TotalEvents { get; set; }
    public int ThreatsDetected { get; set; }
    public int AttacksBlocked { get; set; }
    public int CriticalAlerts { get; set; }
    public double AverageResponseTime { get; set; }
    public ThreatLevel HighestThreatLevel { get; set; }
    public SecurityStatus SecurityPosture { get; set; }
}

/// <summary>
/// Threat analysis
/// </summary>
public class ThreatAnalysis
{
    public string ThreatType { get; set; } = string.Empty;
    public int Occurrences { get; set; }
    public ThreatSeverity Severity { get; set; }
    public List<string> AffectedSystems { get; set; } = new();
    public Dictionary<string, object> Analysis { get; set; } = new();
}

/// <summary>
/// Security incident
/// </summary>
public class SecurityIncident
{
    public string IncidentId { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public IncidentSeverity Severity { get; set; }
    public DateTime OccurredAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public IncidentStatus Status { get; set; }
    public List<string> AffectedSystems { get; set; } = new();
    public Dictionary<string, object> Details { get; set; } = new();
}

/// <summary>
/// Security monitoring options
/// </summary>
public class SecurityMonitoringOptions
{
    public bool EnableRealTimeMonitoring { get; set; } = true;
    public int MonitoringIntervalSeconds { get; set; } = 30;
    public ThreatSeverity AlertThreshold { get; set; } = ThreatSeverity.Medium;
    public bool EnableAutomaticResponse { get; set; } = false;
    public int MaxConcurrentRules { get; set; } = 100;
    public TimeSpan RetentionPeriod { get; set; } = TimeSpan.FromDays(30);
    public Dictionary<string, object> CustomSettings { get; set; } = new();
}

// Enums for security monitoring
public enum ThreatSeverity { Info, Low, Medium, High, Critical }
public enum ThreatLevel { Green, Yellow, Orange, Red }
public enum SecurityStatus { Secure, Warning, Alert, Critical }
public enum ThreatStatus { Active, Investigating, Mitigated, Resolved }
public enum AlertStatus { New, Acknowledged, InProgress, Resolved }
public enum TrendDirection { Stable, Increasing, Decreasing }
public enum HealthStatus { Healthy, Warning, Critical, Unknown }
public enum IncidentSeverity { Low, Medium, High, Critical }
public enum IncidentStatus { Open, InProgress, Resolved, Closed }

/// <summary>
/// Production security monitor implementation
/// </summary>
public class SecurityMonitor : ISecurityMonitor, IDisposable
{
    private readonly ILogger<SecurityMonitor> _logger;
    private readonly ITelemetryManager _telemetry;
    private readonly ISecurityManager _securityManager;
    
    private readonly ConcurrentBag<IThreatDetectionRule> _threatRules;
    private readonly ConcurrentDictionary<string, ActiveThreat> _activeThreats;
    private readonly ConcurrentQueue<SecurityEvent> _eventQueue;
    private readonly ConcurrentQueue<ThreatAlert> _alerts;
    
    private SecurityMonitoringOptions _options;
    private Timer? _monitoringTimer;
    private DateTime _startTime;
    private bool _isRunning;
    private readonly object _lockObject = new();

    public SecurityMonitor(
        ILogger<SecurityMonitor> logger,
        ITelemetryManager telemetry,
        ISecurityManager securityManager)
    {
        _logger = logger;
        _telemetry = telemetry;
        _securityManager = securityManager;
        
        _threatRules = new ConcurrentBag<IThreatDetectionRule>();
        _activeThreats = new ConcurrentDictionary<string, ActiveThreat>();
        _eventQueue = new ConcurrentQueue<SecurityEvent>();
        _alerts = new ConcurrentQueue<ThreatAlert>();
        
        _options = new SecurityMonitoringOptions();
        _startTime = DateTime.UtcNow;
        
        // Register built-in threat detection rules
        RegisterBuiltInThreatRules();
        
        _logger.LogInformation("Security monitor initialized");
    }

    public async Task StartMonitoringAsync()
    {
        if (_isRunning)
        {
            _logger.LogWarning("Security monitoring is already running");
            return;
        }

        lock (_lockObject)
        {
            _isRunning = true;
            _startTime = DateTime.UtcNow;
        }

        if (_options.EnableRealTimeMonitoring)
        {
            _monitoringTimer = new Timer(ProcessEventQueue, null, 
                TimeSpan.Zero, TimeSpan.FromSeconds(_options.MonitoringIntervalSeconds));
        }

        _logger.LogInformation("Security monitoring started with {RuleCount} threat detection rules", 
            _threatRules.Count);

        _telemetry.TrackEvent("security_monitoring_started", new Dictionary<string, object>
        {
            ["RuleCount"] = _threatRules.Count,
            ["RealTimeEnabled"] = _options.EnableRealTimeMonitoring
        });

        await Task.CompletedTask;
    }

    public async Task StopMonitoringAsync()
    {
        if (!_isRunning)
        {
            _logger.LogWarning("Security monitoring is not running");
            return;
        }

        lock (_lockObject)
        {
            _isRunning = false;
        }

        _monitoringTimer?.Dispose();
        _monitoringTimer = null;

        _logger.LogInformation("Security monitoring stopped");

        _telemetry.TrackEvent("security_monitoring_stopped", new Dictionary<string, object>
        {
            ["UpTime"] = DateTime.UtcNow - _startTime,
            ["EventsProcessed"] = _eventQueue.Count
        });

        await Task.CompletedTask;
    }

    public void RegisterThreatRule(IThreatDetectionRule rule)
    {
        _threatRules.Add(rule);
        _logger.LogInformation("Registered threat detection rule: {RuleId} - {RuleName}", 
            rule.RuleId, rule.RuleName);
    }

    public async Task ProcessSecurityEventAsync(SecurityEvent securityEvent)
    {
        if (!_isRunning)
        {
            return;
        }

        _eventQueue.Enqueue(securityEvent);
        
        if (!_options.EnableRealTimeMonitoring)
        {
            await ProcessSingleEventAsync(securityEvent);
        }
    }

    public ThreatAssessment GetCurrentThreatAssessment()
    {
        var activeThreats = _activeThreats.Values.ToList();
        var threatLevel = CalculateOverallThreatLevel(activeThreats);
        
        return new ThreatAssessment
        {
            OverallThreatLevel = threatLevel,
            ActiveThreats = activeThreats,
            ThreatIndicators = GenerateThreatIndicators(activeThreats),
            SecurityStatus = MapThreatLevelToSecurityStatus(threatLevel),
            AssessedAt = DateTime.UtcNow,
            Metrics = new Dictionary<string, object>
            {
                ["ActiveThreatCount"] = activeThreats.Count,
                ["HighSeverityThreats"] = activeThreats.Count(t => t.Severity >= ThreatSeverity.High),
                ["MonitoringUptime"] = DateTime.UtcNow - _startTime
            }
        };
    }

    public SecurityDashboard GetSecurityDashboard()
    {
        var threats = _activeThreats.Values.ToList();
        var recentAlerts = GetRecentAlerts(TimeSpan.FromHours(24));
        var metrics = _securityManager.GetSecurityMetrics();

        return new SecurityDashboard
        {
            Overview = new SecurityOverview
            {
                ThreatLevel = CalculateOverallThreatLevel(threats),
                ActiveThreats = threats.Count,
                BlockedAttacks = (int)metrics.BlockedRequests,
                SecurityEvents = (int)metrics.TotalSecurityChecks,
                SecurityScore = metrics.SecurityScore,
                MonitoringUptime = DateTime.UtcNow - _startTime
            },
            RecentAlerts = recentAlerts,
            Metrics = metrics,
            Trends = GenerateSecurityTrends(),
            SystemHealth = GetSystemHealth(),
            GeneratedAt = DateTime.UtcNow
        };
    }

    public async Task<SecurityReport> GenerateSecurityReportAsync(TimeSpan period)
    {
        var endTime = DateTime.UtcNow;
        var startTime = endTime - period;

        var report = new SecurityReport
        {
            GeneratedAt = endTime,
            ReportPeriod = period
        };

        try
        {
            // Gather report data
            var threats = _activeThreats.Values.Where(t => t.FirstDetected >= startTime).ToList();
            var alerts = GetAlertsInPeriod(startTime, endTime);
            
            report.Summary = new SecurityReportSummary
            {
                TotalEvents = _eventQueue.Count,
                ThreatsDetected = threats.Count,
                AttacksBlocked = threats.Count(t => t.Status == ThreatStatus.Mitigated),
                CriticalAlerts = alerts.Count(a => a.Severity == ThreatSeverity.Critical),
                HighestThreatLevel = threats.Any() ? threats.Max(t => (ThreatLevel)(int)t.Severity) : ThreatLevel.Green,
                SecurityPosture = GetCurrentThreatAssessment().SecurityStatus
            };

            report.ThreatAnalyses = GenerateThreatAnalyses(threats);
            report.Incidents = GenerateSecurityIncidents(threats);
            report.Recommendations = GenerateSecurityRecommendationsFromThreats(threats);
            report.Statistics = GenerateReportStatistics(threats, alerts);

            _logger.LogInformation("Security report generated for period {Period}: {ThreatsDetected} threats detected",
                period, threats.Count);

            return report;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating security report");
            throw;
        }
    }

    public void ConfigureMonitoring(SecurityMonitoringOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger.LogInformation("Security monitoring configuration updated");
    }

    public void Dispose()
    {
        _monitoringTimer?.Dispose();
    }

    // Private implementation methods
    private void RegisterBuiltInThreatRules()
    {
        RegisterThreatRule(new SqlInjectionDetectionRule());
        RegisterThreatRule(new BufferOverflowDetectionRule());
        RegisterThreatRule(new SuspiciousFileAccessRule());
        RegisterThreatRule(new BruteForceDetectionRule());
        RegisterThreatRule(new PrivilegeEscalationRule());
    }

    private async void ProcessEventQueue(object? state)
    {
        var eventsProcessed = 0;
        const int maxEventsPerCycle = 100;

        while (_eventQueue.TryDequeue(out var securityEvent) && eventsProcessed < maxEventsPerCycle)
        {
            try
            {
                await ProcessSingleEventAsync(securityEvent);
                eventsProcessed++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing security event {EventId}", securityEvent.EventId);
            }
        }

        if (eventsProcessed > 0)
        {
            _logger.LogDebug(new EventId(18), "Processed {EventCount} security events", eventsProcessed);
        }
    }

    private async Task ProcessSingleEventAsync(SecurityEvent securityEvent)
    {
        var detectionTasks = _threatRules.Select(rule => 
            ProcessEventWithRuleAsync(securityEvent, rule)).ToArray();

        var results = await Task.WhenAll(detectionTasks);

        foreach (var result in results.Where(r => r.ThreatDetected))
        {
            await HandleThreatDetectionAsync(result, securityEvent);
        }
    }

    private async Task<ThreatDetectionResult> ProcessEventWithRuleAsync(SecurityEvent securityEvent, IThreatDetectionRule rule)
    {
        try
        {
            return await rule.EvaluateAsync(securityEvent);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error evaluating threat rule {RuleId}", rule.RuleId);
            return new ThreatDetectionResult { ThreatDetected = false };
        }
    }

    private async Task HandleThreatDetectionAsync(ThreatDetectionResult detection, SecurityEvent sourceEvent)
    {
        var threatId = $"{detection.ThreatType}_{sourceEvent.Source}";
        
        if (_activeThreats.TryGetValue(threatId, out var existingThreat))
        {
            // Update existing threat
            existingThreat.LastSeen = DateTime.UtcNow;
            existingThreat.OccurrenceCount++;
        }
        else
        {
            // Create new threat
            var newThreat = new ActiveThreat
            {
                ThreatType = detection.ThreatType,
                Severity = detection.Severity,
                Description = detection.Description,
                FirstDetected = DateTime.UtcNow,
                LastSeen = DateTime.UtcNow,
                OccurrenceCount = 1,
                Source = sourceEvent.Source,
                Status = ThreatStatus.Active,
                Context = new Dictionary<string, object>(detection.Evidence)
            };

            _activeThreats[threatId] = newThreat;
        }

        // Create alert if severity is above threshold
        if (detection.Severity >= _options.AlertThreshold)
        {
            var alert = new ThreatAlert
            {
                Title = $"{detection.ThreatType} Detected",
                Description = detection.Description,
                Severity = detection.Severity,
                Timestamp = DateTime.UtcNow,
                Source = sourceEvent.Source,
                Status = AlertStatus.New,
                Details = new Dictionary<string, object>(detection.Evidence)
            };

            _alerts.Enqueue(alert);

            _logger.LogWarning("Security threat detected: {ThreatType} from {Source} (Severity: {Severity})",
                detection.ThreatType, sourceEvent.Source, detection.Severity);

            _telemetry.TrackEvent("threat_detected", new Dictionary<string, object>
            {
                ["ThreatType"] = detection.ThreatType,
                ["Severity"] = detection.Severity.ToString(),
                ["Source"] = sourceEvent.Source,
                ["Confidence"] = detection.Confidence
            });
        }

        await Task.CompletedTask;
    }

    private ThreatLevel CalculateOverallThreatLevel(List<ActiveThreat> threats)
    {
        if (!threats.Any()) return ThreatLevel.Green;

        var criticalCount = threats.Count(t => t.Severity == ThreatSeverity.Critical);
        var highCount = threats.Count(t => t.Severity == ThreatSeverity.High);
        var mediumCount = threats.Count(t => t.Severity == ThreatSeverity.Medium);

        if (criticalCount > 0) return ThreatLevel.Red;
        if (highCount > 2) return ThreatLevel.Red;
        if (highCount > 0 || mediumCount > 5) return ThreatLevel.Orange;
        if (mediumCount > 0) return ThreatLevel.Yellow;
        return ThreatLevel.Green;
    }

    private SecurityStatus MapThreatLevelToSecurityStatus(ThreatLevel threatLevel)
    {
        return threatLevel switch
        {
            ThreatLevel.Green => SecurityStatus.Secure,
            ThreatLevel.Yellow => SecurityStatus.Warning,
            ThreatLevel.Orange => SecurityStatus.Alert,
            ThreatLevel.Red => SecurityStatus.Critical,
            _ => SecurityStatus.Secure
        };
    }

    private List<ThreatIndicator> GenerateThreatIndicators(List<ActiveThreat> threats)
    {
        return threats.Select(threat => new ThreatIndicator
        {
            IndicatorType = threat.ThreatType,
            Value = threat.Source,
            Severity = threat.Severity,
            CreatedAt = threat.FirstDetected,
            Source = "SecurityMonitor",
            Metadata = new Dictionary<string, object>
            {
                ["OccurrenceCount"] = threat.OccurrenceCount,
                ["Status"] = threat.Status.ToString()
            }
        }).ToList();
    }

    private List<ThreatAlert> GetRecentAlerts(TimeSpan period)
    {
        var cutoff = DateTime.UtcNow - period;
        var alerts = new List<ThreatAlert>();
        
        foreach (var alert in _alerts)
        {
            if (alert.Timestamp >= cutoff)
            {
                alerts.Add(alert);
            }
        }
        
        return alerts.OrderByDescending(a => a.Timestamp).Take(50).ToList();
    }

    private List<ThreatAlert> GetAlertsInPeriod(DateTime start, DateTime end)
    {
        var alerts = new List<ThreatAlert>();
        
        foreach (var alert in _alerts)
        {
            if (alert.Timestamp >= start && alert.Timestamp <= end)
            {
                alerts.Add(alert);
            }
        }
        
        return alerts;
    }

    private List<SecurityTrend> GenerateSecurityTrends()
    {
        // Simplified trend generation
        return new List<SecurityTrend>
        {
            new SecurityTrend
            {
                MetricName = "Threat Detection Rate",
                Direction = TrendDirection.Stable,
                ChangePercentage = 0.0
            }
        };
    }

    private SystemHealth GetSystemHealth()
    {
        return new SystemHealth
        {
            OverallHealth = HealthStatus.Healthy,
            Indicators = new List<HealthIndicator>
            {
                new HealthIndicator
                {
                    Name = "Monitoring Service",
                    Status = _isRunning ? HealthStatus.Healthy : HealthStatus.Critical,
                    Description = _isRunning ? "Running normally" : "Service stopped",
                    Value = _isRunning ? 1.0 : 0.0,
                    Unit = "boolean"
                }
            },
            Performance = new Dictionary<string, double>
            {
                ["EventProcessingRate"] = CalculateEventProcessingRate(),
                ["RuleExecutionTime"] = CalculateAverageRuleExecutionTime()
            },
            LastCheck = DateTime.UtcNow
        };
    }

    private List<ThreatAnalysis> GenerateThreatAnalyses(List<ActiveThreat> threats)
    {
        return threats.GroupBy(t => t.ThreatType)
            .Select(g => new ThreatAnalysis
            {
                ThreatType = g.Key,
                Occurrences = g.Sum(t => t.OccurrenceCount),
                Severity = g.Max(t => t.Severity),
                AffectedSystems = g.Select(t => t.Source).Distinct().ToList(),
                Analysis = new Dictionary<string, object>
                {
                    ["FirstSeen"] = g.Min(t => t.FirstDetected),
                    ["LastSeen"] = g.Max(t => t.LastSeen),
                    ["UniqueTargets"] = g.Select(t => t.Source).Distinct().Count()
                }
            }).ToList();
    }

    private List<SecurityIncident> GenerateSecurityIncidents(List<ActiveThreat> threats)
    {
        return threats.Where(t => t.Severity >= ThreatSeverity.High)
            .Select(threat => new SecurityIncident
            {
                Title = $"{threat.ThreatType} Incident",
                Description = threat.Description,
                Severity = (IncidentSeverity)(int)threat.Severity,
                OccurredAt = threat.FirstDetected,
                Status = threat.Status == ThreatStatus.Resolved ? IncidentStatus.Resolved : IncidentStatus.Open,
                AffectedSystems = new List<string> { threat.Source },
                Details = new Dictionary<string, object>(threat.Context)
            }).ToList();
    }

    private List<SecurityRecommendation> GenerateSecurityRecommendationsFromThreats(List<ActiveThreat> threats)
    {
        var recommendations = new List<SecurityRecommendation>();
        
        if (threats.Any(t => t.ThreatType.Contains("Injection")))
        {
            recommendations.Add(new SecurityRecommendation
            {
                Title = "Implement Input Validation",
                Description = "Strengthen input validation to prevent injection attacks",
                Priority = "High",
                ActionItems = new List<string>
                {
                    "Review and update input validation rules",
                    "Implement parameterized queries",
                    "Add output encoding"
                }
            });
        }
        
        return recommendations;
    }

    private Dictionary<string, object> GenerateReportStatistics(List<ActiveThreat> threats, List<ThreatAlert> alerts)
    {
        return new Dictionary<string, object>
        {
            ["ThreatTypes"] = threats.GroupBy(t => t.ThreatType).ToDictionary(g => g.Key, g => g.Count()),
            ["SeverityDistribution"] = threats.GroupBy(t => t.Severity).ToDictionary(g => g.Key.ToString(), g => g.Count()),
            ["AlertTrends"] = alerts.GroupBy(a => a.Timestamp.Date).ToDictionary(g => g.Key, g => g.Count())
        };
    }

    private double CalculateEventProcessingRate()
    {
        // Simplified calculation
        return _eventQueue.Count / Math.Max(1, (DateTime.UtcNow - _startTime).TotalMinutes);
    }

    private double CalculateAverageRuleExecutionTime()
    {
        // Simplified calculation
        return 10.0; // milliseconds
    }
}

/// <summary>
/// Built-in threat detection rules
/// </summary>
public class SqlInjectionDetectionRule : IThreatDetectionRule
{
    public string RuleId => "SQL_INJECTION";
    public string RuleName => "SQL Injection Detection";
    public string Description => "Detects potential SQL injection attempts";
    public ThreatSeverity Severity => ThreatSeverity.High;

    public async Task<ThreatDetectionResult> EvaluateAsync(SecurityEvent securityEvent)
    {
        var result = new ThreatDetectionResult
        {
            DetectedAt = DateTime.UtcNow
        };

        // Check for SQL injection patterns
        var sqlKeywords = new[] { "SELECT", "INSERT", "UPDATE", "DELETE", "DROP", "UNION" };
        var description = securityEvent.Description.ToUpperInvariant();
        
        if (sqlKeywords.Any(keyword => description.Contains(keyword)))
        {
            result.ThreatDetected = true;
            result.Severity = ThreatSeverity.High;
            result.ThreatType = "SQL Injection";
            result.Description = "Potential SQL injection attempt detected";
            result.Confidence = 0.8;
            result.Evidence = new Dictionary<string, object>
            {
                ["DetectedKeywords"] = sqlKeywords.Where(k => description.Contains(k)).ToList(),
                ["OriginalInput"] = securityEvent.Description
            };
            result.RecommendedActions = new List<string>
            {
                "Block the request",
                "Validate input parameters",
                "Use parameterized queries"
            };
        }

        await Task.CompletedTask;
        return result;
    }
}

public class BufferOverflowDetectionRule : IThreatDetectionRule
{
    public string RuleId => "BUFFER_OVERFLOW";
    public string RuleName => "Buffer Overflow Detection";
    public string Description => "Detects potential buffer overflow attempts";
    public ThreatSeverity Severity => ThreatSeverity.Critical;

    public async Task<ThreatDetectionResult> EvaluateAsync(SecurityEvent securityEvent)
    {
        var result = new ThreatDetectionResult
        {
            DetectedAt = DateTime.UtcNow
        };

        // Check for buffer overflow indicators
        if (securityEvent.EventType == SecurityEventType.Violation &&
            securityEvent.Description.Contains("buffer", StringComparison.OrdinalIgnoreCase))
        {
            result.ThreatDetected = true;
            result.Severity = ThreatSeverity.Critical;
            result.ThreatType = "Buffer Overflow";
            result.Description = "Potential buffer overflow detected";
            result.Confidence = 0.9;
            result.RecommendedActions = new List<string>
            {
                "Terminate process",
                "Enable stack protection",
                "Review memory management"
            };
        }

        await Task.CompletedTask;
        return result;
    }
}

public class SuspiciousFileAccessRule : IThreatDetectionRule
{
    public string RuleId => "SUSPICIOUS_FILE_ACCESS";
    public string RuleName => "Suspicious File Access";
    public string Description => "Detects suspicious file access patterns";
    public ThreatSeverity Severity => ThreatSeverity.Medium;

    public async Task<ThreatDetectionResult> EvaluateAsync(SecurityEvent securityEvent)
    {
        var result = new ThreatDetectionResult
        {
            DetectedAt = DateTime.UtcNow
        };

        // Check for suspicious file access
        if (securityEvent.EventType == SecurityEventType.Access &&
            (securityEvent.Description.Contains("system32", StringComparison.OrdinalIgnoreCase) ||
             securityEvent.Description.Contains("..", StringComparison.OrdinalIgnoreCase)))
        {
            result.ThreatDetected = true;
            result.Severity = ThreatSeverity.Medium;
            result.ThreatType = "Suspicious File Access";
            result.Description = "Suspicious file access pattern detected";
            result.Confidence = 0.7;
            result.RecommendedActions = new List<string>
            {
                "Monitor file access",
                "Validate file paths",
                "Implement access controls"
            };
        }

        await Task.CompletedTask;
        return result;
    }
}

public class BruteForceDetectionRule : IThreatDetectionRule
{
    public string RuleId => "BRUTE_FORCE";
    public string RuleName => "Brute Force Detection";
    public string Description => "Detects brute force attack patterns";
    public ThreatSeverity Severity => ThreatSeverity.High;

    private readonly Dictionary<string, int> _attemptCounts = new();
    private readonly Dictionary<string, DateTime> _lastAttempts = new();

    public async Task<ThreatDetectionResult> EvaluateAsync(SecurityEvent securityEvent)
    {
        var result = new ThreatDetectionResult
        {
            DetectedAt = DateTime.UtcNow
        };

        // Track authentication failures
        if (securityEvent.EventType == SecurityEventType.Validation &&
            securityEvent.Description.Contains("authentication", StringComparison.OrdinalIgnoreCase))
        {
            var source = securityEvent.Source;
            var now = DateTime.UtcNow;

            if (!_lastAttempts.ContainsKey(source) || 
                (now - _lastAttempts[source]).TotalMinutes > 5)
            {
                _attemptCounts[source] = 1;
            }
            else
            {
                _attemptCounts[source] = _attemptCounts.GetValueOrDefault(source, 0) + 1;
            }

            _lastAttempts[source] = now;

            if (_attemptCounts[source] > 5) // Threshold
            {
                result.ThreatDetected = true;
                result.Severity = ThreatSeverity.High;
                result.ThreatType = "Brute Force Attack";
                result.Description = $"Brute force attack detected from {source}";
                result.Confidence = 0.85;
                result.Evidence = new Dictionary<string, object>
                {
                    ["AttemptCount"] = _attemptCounts[source],
                    ["TimeWindow"] = "5 minutes"
                };
                result.RecommendedActions = new List<string>
                {
                    "Block source IP",
                    "Implement account lockout",
                    "Enable CAPTCHA"
                };
            }
        }

        await Task.CompletedTask;
        return result;
    }
}

public class PrivilegeEscalationRule : IThreatDetectionRule
{
    public string RuleId => "PRIVILEGE_ESCALATION";
    public string RuleName => "Privilege Escalation Detection";
    public string Description => "Detects privilege escalation attempts";
    public ThreatSeverity Severity => ThreatSeverity.Critical;

    public async Task<ThreatDetectionResult> EvaluateAsync(SecurityEvent securityEvent)
    {
        var result = new ThreatDetectionResult
        {
            DetectedAt = DateTime.UtcNow
        };

        // Check for privilege escalation indicators
        if (securityEvent.EventType == SecurityEventType.Access &&
            (securityEvent.Description.Contains("admin", StringComparison.OrdinalIgnoreCase) ||
             securityEvent.Description.Contains("root", StringComparison.OrdinalIgnoreCase) ||
             securityEvent.Description.Contains("privilege", StringComparison.OrdinalIgnoreCase)))
        {
            result.ThreatDetected = true;
            result.Severity = ThreatSeverity.Critical;
            result.ThreatType = "Privilege Escalation";
            result.Description = "Potential privilege escalation attempt detected";
            result.Confidence = 0.75;
            result.RecommendedActions = new List<string>
            {
                "Review access permissions",
                "Monitor user activities",
                "Implement least privilege principle"
            };
        }

        await Task.CompletedTask;
        return result;
    }
}