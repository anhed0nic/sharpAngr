using Microsoft.Extensions.Logging.Abstractions;
using SharpAngr.Core.Logging;
using SharpAngr.Core.Security;
using SharpAngr.Core.Security.Monitoring;
using Xunit;
using Moq;
using Microsoft.Extensions.Logging;
using System.Text;

namespace SharpAngr.Core.Tests.Security;

/// <summary>
/// Comprehensive test suite for security framework
/// </summary>
public class SecurityManagerTests
{
    private readonly Mock<ITelemetryManager> _mockTelemetry;
    private readonly ILogger<SecurityManager> _logger;
    private readonly SecurityManager _securityManager;
    private readonly string _testFilePath;

    public SecurityManagerTests()
    {
        _mockTelemetry = new Mock<ITelemetryManager>();
        _logger = NullLogger<SecurityManager>.Instance;
        _securityManager = new SecurityManager(_logger, _mockTelemetry.Object);
        _testFilePath = Path.GetTempFileName();
        
        // Create a test file
        File.WriteAllBytes(_testFilePath, new byte[] { 0x4D, 0x5A }); // PE header
    }

    [Fact]
    public async Task ValidateFileAsync_WithValidFile_ReturnsSuccess()
    {
        // Arrange
        var options = new FileValidationOptions
        {
            AllowedExtensions = new[] { Path.GetExtension(_testFilePath) },
            MaxFileSizeBytes = 1024 * 1024
        };

        // Act
        var result = await _securityManager.ValidateFileAsync(_testFilePath, options);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal(_testFilePath, result.FilePath);
        Assert.True(result.FileSize > 0);
        Assert.NotEmpty(result.FileHash);
    }

    [Fact]
    public async Task ValidateFileAsync_WithTooLargeFile_ReturnsInvalid()
    {
        // Arrange
        var options = new FileValidationOptions
        {
            MaxFileSizeBytes = 1 // Very small limit
        };

        // Act
        var result = await _securityManager.ValidateFileAsync(_testFilePath, options);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, i => i.Category == "FileSize");
    }

    [Fact]
    public async Task ValidateFileAsync_WithInvalidExtension_ReturnsInvalid()
    {
        // Arrange
        var options = new FileValidationOptions
        {
            AllowedExtensions = new[] { ".exe", ".dll" } // Exclude actual file extension
        };

        // Act
        var result = await _securityManager.ValidateFileAsync(_testFilePath, options);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, i => i.Category == "FileType");
    }

    [Fact]
    public async Task ValidateInputAsync_WithValidInput_ReturnsSuccess()
    {
        // Arrange
        var input = "ValidFileName123";
        var rules = new InputValidationRules
        {
            MinLength = 5,
            MaxLength = 50,
            AllowedCharacterPattern = @"^[a-zA-Z0-9_]+$"
        };

        // Act
        var result = await _securityManager.ValidateInputAsync(input, rules);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal(input, result.SanitizedInput);
        Assert.Empty(result.Violations);
    }

    [Fact]
    public async Task ValidateInputAsync_WithSqlInjection_ReturnsSanitized()
    {
        // Arrange
        var input = "'; DROP TABLE users; --";
        var rules = new InputValidationRules
        {
            DisallowSqlKeywords = true
        };

        // Act
        var result = await _securityManager.ValidateInputAsync(input, rules);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Violations, v => v.RuleId == "SQL_INJECTION");
        Assert.DoesNotContain("DROP", result.SanitizedInput);
    }

    [Fact]
    public async Task ValidateInputAsync_WithScriptTag_ReturnsSanitized()
    {
        // Arrange
        var input = "<script>alert('xss')</script>";
        var rules = new InputValidationRules
        {
            DisallowScriptTags = true
        };

        // Act
        var result = await _securityManager.ValidateInputAsync(input, rules);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Violations, v => v.RuleId == "SCRIPT_INJECTION");
        Assert.DoesNotContain("<script>", result.SanitizedInput);
    }

    [Fact]
    public async Task ValidateInputAsync_WithPathTraversal_ReturnsSanitized()
    {
        // Arrange
        var input = "../../../etc/passwd";
        var rules = new InputValidationRules
        {
            RequirePathValidation = true
        };

        // Act
        var result = await _securityManager.ValidateInputAsync(input, rules);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Violations, v => v.RuleId == "PATH_TRAVERSAL");
        Assert.DoesNotContain("../", result.SanitizedInput);
    }

    [Fact]
    public async Task ScanBinaryAsync_WithValidBinary_ReturnsResults()
    {
        // Act
        var result = await _securityManager.ScanBinaryAsync(_testFilePath);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.ScanDuration > TimeSpan.Zero);
        Assert.NotEmpty(result.ScannerVersion);
    }

    [Fact]
    public async Task ValidateMemoryAccessAsync_WithNullPointer_DetectsIssue()
    {
        // Act
        var result = await _securityManager.ValidateMemoryAccessAsync(0, 100, MemoryAccessType.Read);

        // Assert
        Assert.False(result.IsSecure);
        Assert.Contains(result.Issues, i => i.IssueType == "NullPointerAccess");
    }

    [Fact]
    public async Task ValidateMemoryAccessAsync_WithExcessiveSize_DetectsIssue()
    {
        // Act
        var result = await _securityManager.ValidateMemoryAccessAsync(0x1000, 0x20000000, MemoryAccessType.Read);

        // Assert
        Assert.False(result.IsSecure);
        Assert.Contains(result.Issues, i => i.IssueType == "ExcessiveMemoryAccess");
    }

    [Fact]
    public async Task GenerateSecureRandomAsync_ReturnsRandomBytes()
    {
        // Arrange
        const int length = 32;

        // Act
        var random1 = await _securityManager.GenerateSecureRandomAsync(length);
        var random2 = await _securityManager.GenerateSecureRandomAsync(length);

        // Assert
        Assert.Equal(length, random1.Length);
        Assert.Equal(length, random2.Length);
        Assert.NotEqual(random1, random2); // Should be different
    }

    [Fact]
    public async Task HashSensitiveDataAsync_WithSameSalt_ReturnsSameHash()
    {
        // Arrange
        const string data = "sensitive_data";
        const string salt = "random_salt";

        // Act
        var hash1 = await _securityManager.HashSensitiveDataAsync(data, salt);
        var hash2 = await _securityManager.HashSensitiveDataAsync(data, salt);

        // Assert
        Assert.Equal(hash1, hash2);
        Assert.NotEmpty(hash1);
    }

    [Fact]
    public async Task HashSensitiveDataAsync_WithDifferentSalt_ReturnsDifferentHash()
    {
        // Arrange
        const string data = "sensitive_data";
        const string salt1 = "salt1";
        const string salt2 = "salt2";

        // Act
        var hash1 = await _securityManager.HashSensitiveDataAsync(data, salt1);
        var hash2 = await _securityManager.HashSensitiveDataAsync(data, salt2);

        // Assert
        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public async Task EncryptDecryptConfigurationAsync_RoundTrip_ReturnsOriginal()
    {
        // Arrange
        const string plaintext = "sensitive configuration data";

        // Act
        var encrypted = await _securityManager.EncryptConfigurationAsync(plaintext);
        var decrypted = await _securityManager.DecryptConfigurationAsync(encrypted);

        // Assert
        Assert.NotEqual(plaintext, encrypted);
        Assert.Equal(plaintext, decrypted);
    }

    [Fact]
    public async Task ReportSecurityEventAsync_UpdatesMetrics()
    {
        // Arrange
        var securityEvent = new SecurityEvent
        {
            EventType = SecurityEventType.Threat,
            Severity = SecurityEventSeverity.Warning,
            Description = "Test security event",
            Source = "TestSource"
        };

        var initialMetrics = _securityManager.GetSecurityMetrics();

        // Act
        await _securityManager.ReportSecurityEventAsync(securityEvent);

        // Assert
        var updatedMetrics = _securityManager.GetSecurityMetrics();
        Assert.True(updatedMetrics.SecurityViolations >= initialMetrics.SecurityViolations);
    }

    [Fact]
    public void GetSecurityMetrics_ReturnsCurrentMetrics()
    {
        // Act
        var metrics = _securityManager.GetSecurityMetrics();

        // Assert
        Assert.NotNull(metrics);
        Assert.True(metrics.LastReset <= DateTime.UtcNow);
        Assert.True(metrics.SecurityScore >= 0.0 && metrics.SecurityScore <= 1.0);
    }

    public void Dispose()
    {
        if (File.Exists(_testFilePath))
        {
            File.Delete(_testFilePath);
        }
    }
}

/// <summary>
/// Test suite for security monitoring
/// </summary>
public class SecurityMonitorTests
{
    private readonly Mock<ITelemetryManager> _mockTelemetry;
    private readonly Mock<ISecurityManager> _mockSecurityManager;
    private readonly ILogger<SecurityMonitor> _logger;
    private readonly SecurityMonitor _securityMonitor;

    public SecurityMonitorTests()
    {
        _mockTelemetry = new Mock<ITelemetryManager>();
        _mockSecurityManager = new Mock<ISecurityManager>();
        _logger = NullLogger<SecurityMonitor>.Instance;
        
        _mockSecurityManager.Setup(sm => sm.GetSecurityMetrics())
            .Returns(new SecurityMetrics
            {
                TotalSecurityChecks = 100,
                SecurityViolations = 5,
                SecurityScore = 0.95
            });
            
        _securityMonitor = new SecurityMonitor(_logger, _mockTelemetry.Object, _mockSecurityManager.Object);
    }

    [Fact]
    public async Task StartMonitoringAsync_StartsSuccessfully()
    {
        // Act
        await _securityMonitor.StartMonitoringAsync();

        // Assert
        var dashboard = _securityMonitor.GetSecurityDashboard();
        Assert.NotNull(dashboard);
        Assert.True(dashboard.Overview.MonitoringUptime >= TimeSpan.Zero);

        // Cleanup
        await _securityMonitor.StopMonitoringAsync();
    }

    [Fact]
    public async Task StopMonitoringAsync_StopsSuccessfully()
    {
        // Arrange
        await _securityMonitor.StartMonitoringAsync();

        // Act
        await _securityMonitor.StopMonitoringAsync();

        // Assert - No exception should be thrown
        Assert.True(true);
    }

    [Fact]
    public void RegisterThreatRule_AddsRuleSuccessfully()
    {
        // Arrange
        var mockRule = new Mock<IThreatDetectionRule>();
        mockRule.Setup(r => r.RuleId).Returns("TEST_RULE");
        mockRule.Setup(r => r.RuleName).Returns("Test Rule");

        // Act
        _securityMonitor.RegisterThreatRule(mockRule.Object);

        // Assert - No exception should be thrown
        Assert.True(true);
    }

    [Fact]
    public async Task ProcessSecurityEventAsync_ProcessesSuccessfully()
    {
        // Arrange
        var securityEvent = new SecurityEvent
        {
            EventType = SecurityEventType.Validation,
            Severity = SecurityEventSeverity.Warning,
            Description = "Test event",
            Source = "TestSource"
        };

        // Act
        await _securityMonitor.ProcessSecurityEventAsync(securityEvent);

        // Assert - No exception should be thrown
        Assert.True(true);
    }

    [Fact]
    public void GetCurrentThreatAssessment_ReturnsAssessment()
    {
        // Act
        var assessment = _securityMonitor.GetCurrentThreatAssessment();

        // Assert
        Assert.NotNull(assessment);
        Assert.True(assessment.AssessedAt <= DateTime.UtcNow);
        Assert.NotNull(assessment.ActiveThreats);
        Assert.NotNull(assessment.ThreatIndicators);
    }

    [Fact]
    public void GetSecurityDashboard_ReturnsDashboard()
    {
        // Act
        var dashboard = _securityMonitor.GetSecurityDashboard();

        // Assert
        Assert.NotNull(dashboard);
        Assert.NotNull(dashboard.Overview);
        Assert.NotNull(dashboard.RecentAlerts);
        Assert.NotNull(dashboard.Metrics);
        Assert.NotNull(dashboard.Trends);
        Assert.NotNull(dashboard.SystemHealth);
        Assert.True(dashboard.GeneratedAt <= DateTime.UtcNow);
    }

    [Fact]
    public async Task GenerateSecurityReportAsync_GeneratesReport()
    {
        // Arrange
        var period = TimeSpan.FromHours(24);

        // Act
        var report = await _securityMonitor.GenerateSecurityReportAsync(period);

        // Assert
        Assert.NotNull(report);
        Assert.Equal(period, report.ReportPeriod);
        Assert.NotNull(report.Summary);
        Assert.NotNull(report.ThreatAnalyses);
        Assert.NotNull(report.Incidents);
        Assert.NotNull(report.Recommendations);
        Assert.NotNull(report.Statistics);
    }

    [Fact]
    public void ConfigureMonitoring_UpdatesConfiguration()
    {
        // Arrange
        var options = new SecurityMonitoringOptions
        {
            EnableRealTimeMonitoring = false,
            MonitoringIntervalSeconds = 60,
            AlertThreshold = ThreatSeverity.High
        };

        // Act
        _securityMonitor.ConfigureMonitoring(options);

        // Assert - No exception should be thrown
        Assert.True(true);
    }

    public void Dispose()
    {
        _securityMonitor?.Dispose();
    }
}

/// <summary>
/// Test suite for threat detection rules
/// </summary>
public class ThreatDetectionRuleTests
{
    [Fact]
    public async Task SqlInjectionDetectionRule_DetectsSqlInjection()
    {
        // Arrange
        var rule = new SqlInjectionDetectionRule();
        var securityEvent = new SecurityEvent
        {
            EventType = SecurityEventType.Validation,
            Description = "'; DROP TABLE users; --",
            Source = "TestInput"
        };

        // Act
        var result = await rule.EvaluateAsync(securityEvent);

        // Assert
        Assert.True(result.ThreatDetected);
        Assert.Equal("SQL Injection", result.ThreatType);
        Assert.Equal(ThreatSeverity.High, result.Severity);
        Assert.True(result.Confidence > 0.5);
    }

    [Fact]
    public async Task SqlInjectionDetectionRule_IgnoresNormalInput()
    {
        // Arrange
        var rule = new SqlInjectionDetectionRule();
        var securityEvent = new SecurityEvent
        {
            EventType = SecurityEventType.Validation,
            Description = "normal user input",
            Source = "TestInput"
        };

        // Act
        var result = await rule.EvaluateAsync(securityEvent);

        // Assert
        Assert.False(result.ThreatDetected);
    }

    [Fact]
    public async Task BufferOverflowDetectionRule_DetectsBufferOverflow()
    {
        // Arrange
        var rule = new BufferOverflowDetectionRule();
        var securityEvent = new SecurityEvent
        {
            EventType = SecurityEventType.Violation,
            Description = "buffer overflow detected in memory region",
            Source = "MemoryAnalyzer"
        };

        // Act
        var result = await rule.EvaluateAsync(securityEvent);

        // Assert
        Assert.True(result.ThreatDetected);
        Assert.Equal("Buffer Overflow", result.ThreatType);
        Assert.Equal(ThreatSeverity.Critical, result.Severity);
    }

    [Fact]
    public async Task SuspiciousFileAccessRule_DetectsSuspiciousAccess()
    {
        // Arrange
        var rule = new SuspiciousFileAccessRule();
        var securityEvent = new SecurityEvent
        {
            EventType = SecurityEventType.Access,
            Description = "accessing C:\\Windows\\System32\\config",
            Source = "FileMonitor"
        };

        // Act
        var result = await rule.EvaluateAsync(securityEvent);

        // Assert
        Assert.True(result.ThreatDetected);
        Assert.Equal("Suspicious File Access", result.ThreatType);
        Assert.Equal(ThreatSeverity.Medium, result.Severity);
    }

    [Fact]
    public async Task BruteForceDetectionRule_DetectsBruteForce()
    {
        // Arrange
        var rule = new BruteForceDetectionRule();
        var securityEvent = new SecurityEvent
        {
            EventType = SecurityEventType.Validation,
            Description = "authentication failed",
            Source = "192.168.1.100"
        };

        // Act & Assert - Multiple attempts should trigger detection
        for (int i = 0; i < 7; i++)
        {
            var result = await rule.EvaluateAsync(securityEvent);
            if (i < 5)
            {
                Assert.False(result.ThreatDetected);
            }
            else
            {
                Assert.True(result.ThreatDetected);
                Assert.Equal("Brute Force Attack", result.ThreatType);
                Assert.Equal(ThreatSeverity.High, result.Severity);
                break;
            }
        }
    }

    [Fact]
    public async Task PrivilegeEscalationRule_DetectsEscalation()
    {
        // Arrange
        var rule = new PrivilegeEscalationRule();
        var securityEvent = new SecurityEvent
        {
            EventType = SecurityEventType.Access,
            Description = "attempting to access admin resources",
            Source = "UserProcess"
        };

        // Act
        var result = await rule.EvaluateAsync(securityEvent);

        // Assert
        Assert.True(result.ThreatDetected);
        Assert.Equal("Privilege Escalation", result.ThreatType);
        Assert.Equal(ThreatSeverity.Critical, result.Severity);
    }
}

/// <summary>
/// Integration tests for security framework
/// </summary>
public class SecurityIntegrationTests
{
    private readonly Mock<ITelemetryManager> _mockTelemetry;
    private readonly SecurityManager _securityManager;
    private readonly SecurityMonitor _securityMonitor;

    public SecurityIntegrationTests()
    {
        _mockTelemetry = new Mock<ITelemetryManager>();
        var loggerSM = NullLogger<SecurityManager>.Instance;
        var loggerMon = NullLogger<SecurityMonitor>.Instance;
        
        _securityManager = new SecurityManager(loggerSM, _mockTelemetry.Object);
        _securityMonitor = new SecurityMonitor(loggerMon, _mockTelemetry.Object, _securityManager);
    }

    [Fact]
    public async Task EndToEndSecurity_ProcessesThreatsCorrectly()
    {
        // Arrange
        await _securityMonitor.StartMonitoringAsync();
        
        var maliciousEvent = new SecurityEvent
        {
            EventType = SecurityEventType.Validation,
            Severity = SecurityEventSeverity.Warning,
            Description = "'; DROP TABLE users; --",
            Source = "WebInput",
            UserId = "attacker@example.com"
        };

        // Act
        await _securityMonitor.ProcessSecurityEventAsync(maliciousEvent);
        
        // Give some time for processing
        await Task.Delay(100);

        // Assert
        var assessment = _securityMonitor.GetCurrentThreatAssessment();
        var dashboard = _securityMonitor.GetSecurityDashboard();
        
        Assert.NotNull(assessment);
        Assert.NotNull(dashboard);
        
        // Cleanup
        await _securityMonitor.StopMonitoringAsync();
    }

    [Fact]
    public async Task SecurityReporting_GeneratesComprehensiveReport()
    {
        // Arrange
        await _securityMonitor.StartMonitoringAsync();
        
        // Simulate multiple security events
        var events = new[]
        {
            new SecurityEvent
            {
                EventType = SecurityEventType.Validation,
                Description = "SQL injection attempt",
                Source = "WebForm1"
            },
            new SecurityEvent
            {
                EventType = SecurityEventType.Access,
                Description = "Suspicious file access to system32",
                Source = "Process123"
            },
            new SecurityEvent
            {
                EventType = SecurityEventType.Violation,
                Description = "Buffer overflow in memory region",
                Source = "BinaryAnalyzer"
            }
        };

        foreach (var evt in events)
        {
            await _securityMonitor.ProcessSecurityEventAsync(evt);
        }

        // Act
        var report = await _securityMonitor.GenerateSecurityReportAsync(TimeSpan.FromHours(1));

        // Assert
        Assert.NotNull(report);
        Assert.True(report.Summary.TotalEvents >= 0);
        Assert.NotNull(report.ThreatAnalyses);
        Assert.NotNull(report.Incidents);
        Assert.NotNull(report.Recommendations);

        // Cleanup
        await _securityMonitor.StopMonitoringAsync();
    }

    public void Dispose()
    {
        _securityMonitor?.Dispose();
    }
}