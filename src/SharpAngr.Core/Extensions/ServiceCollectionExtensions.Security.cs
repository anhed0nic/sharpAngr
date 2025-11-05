using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SharpAngr.Core.Security;
using SharpAngr.Core.Security.Monitoring;
using SharpAngr.Core.Analysis;

namespace SharpAngr.Core.Extensions;

/// <summary>
/// Service collection extensions for security framework registration
/// </summary>
public static partial class ServiceCollectionExtensions
{
    /// <summary>
    /// Register comprehensive security framework services
    /// </summary>
    public static IServiceCollection AddSecurityFramework(this IServiceCollection services)
    {
        // Core security services
        services.TryAddSingleton<ISecurityManager, SecurityManager>();
        services.TryAddSingleton<ISecurityMonitor, SecurityMonitor>();
        
        // Security monitoring
        services.AddSecurityMonitoring();
        
        return services;
    }
    
    /// <summary>
    /// Register security framework with custom configuration
    /// </summary>
    public static IServiceCollection AddSecurityFramework(this IServiceCollection services, 
        Action<SecurityFrameworkOptions> configureOptions)
    {
        services.Configure(configureOptions);
        return services.AddSecurityFramework();
    }
    
    /// <summary>
    /// Register security monitoring services
    /// </summary>
    private static IServiceCollection AddSecurityMonitoring(this IServiceCollection services)
    {
        // Built-in threat detection rules
        services.TryAddTransient<IThreatDetectionRule, SqlInjectionDetectionRule>();
        services.TryAddTransient<IThreatDetectionRule, BufferOverflowDetectionRule>();
        services.TryAddTransient<IThreatDetectionRule, SuspiciousFileAccessRule>();
        services.TryAddTransient<IThreatDetectionRule, BruteForceDetectionRule>();
        services.TryAddTransient<IThreatDetectionRule, PrivilegeEscalationRule>();
        
        return services;
    }
    
    /// <summary>
    /// Register custom threat detection rule
    /// </summary>
    public static IServiceCollection AddThreatDetectionRule<T>(this IServiceCollection services)
        where T : class, IThreatDetectionRule
    {
        services.TryAddTransient<IThreatDetectionRule, T>();
        return services;
    }
    
    /// <summary>
    /// Add all SharpAngr production services including security
    /// </summary>
    public static IServiceCollection AddSharpAngrProduction(this IServiceCollection services)
    {
        // Add all production services
        services.AddTelemetryManager();
        services.AddAdvancedErrorHandling();
        services.AddPerformanceMonitoring();
        services.AddValidationFramework();
        services.AddAdvancedConfiguration();
        services.AddSecurityFramework();
        
        return services;
    }
    
    /// <summary>
    /// Add all SharpAngr production services with custom configuration
    /// </summary>
    public static IServiceCollection AddSharpAngrProduction(this IServiceCollection services,
        Action<SharpAngrProductionOptions> configureOptions)
    {
        services.Configure(configureOptions);
        return services.AddSharpAngrProduction();
    }
}

/// <summary>
/// Security framework configuration options
/// </summary>
public class SecurityFrameworkOptions
{
    /// <summary>
    /// Enable comprehensive input validation
    /// </summary>
    public bool EnableInputValidation { get; set; } = true;
    
    /// <summary>
    /// Enable real-time security monitoring
    /// </summary>
    public bool EnableSecurityMonitoring { get; set; } = true;
    
    /// <summary>
    /// Enable file validation and scanning
    /// </summary>
    public bool EnableFileValidation { get; set; } = true;
    
    /// <summary>
    /// Enable memory security validation
    /// </summary>
    public bool EnableMemoryValidation { get; set; } = true;
    
    /// <summary>
    /// Enable virus scanning (requires external scanner)
    /// </summary>
    public bool EnableVirusScanning { get; set; } = false;
    
    /// <summary>
    /// Path to external virus scanner
    /// </summary>
    public string? VirusScannerPath { get; set; }
    
    /// <summary>
    /// Maximum file size for security validation (bytes)
    /// </summary>
    public long MaxFileSizeBytes { get; set; } = 500 * 1024 * 1024; // 500 MB
    
    /// <summary>
    /// Allowed file extensions for analysis
    /// </summary>
    public string[] AllowedFileExtensions { get; set; } = { ".exe", ".dll", ".bin", ".so" };
    
    /// <summary>
    /// Security monitoring options
    /// </summary>
    public SecurityMonitoringOptions MonitoringOptions { get; set; } = new();
    
    /// <summary>
    /// Enable automatic threat response
    /// </summary>
    public bool EnableAutomaticResponse { get; set; } = false;
    
    /// <summary>
    /// Security event retention period
    /// </summary>
    public TimeSpan EventRetentionPeriod { get; set; } = TimeSpan.FromDays(30);
    
    /// <summary>
    /// Custom security rules configuration
    /// </summary>
    public Dictionary<string, object> CustomRules { get; set; } = new();
}

/// <summary>
/// Complete SharpAngr production configuration
/// </summary>
public class SharpAngrProductionOptions
{
    /// <summary>
    /// Telemetry configuration
    /// </summary>
    public TelemetryOptions Telemetry { get; set; } = new();
    
    /// <summary>
    /// Error handling configuration
    /// </summary>
    public ErrorHandlingOptions ErrorHandling { get; set; } = new();
    
    /// <summary>
    /// Performance monitoring configuration
    /// </summary>
    public PerformanceMonitoringOptions Performance { get; set; } = new();
    
    /// <summary>
    /// Validation framework configuration
    /// </summary>
    public ValidationOptions Validation { get; set; } = new();
    
    /// <summary>
    /// Advanced configuration management
    /// </summary>
    public AdvancedConfigurationOptions Configuration { get; set; } = new();
    
    /// <summary>
    /// Security framework configuration
    /// </summary>
    public SecurityFrameworkOptions Security { get; set; } = new();
    
    /// <summary>
    /// Enable all production features
    /// </summary>
    public bool EnableAllFeatures { get; set; } = true;
    
    /// <summary>
    /// Production environment name
    /// </summary>
    public string Environment { get; set; } = "Production";
}

/// <summary>
/// Placeholder configuration classes (these would be defined in their respective modules)
/// </summary>
public class ErrorHandlingOptions
{
    public bool EnableCircuitBreaker { get; set; } = true;
    public int MaxRetryAttempts { get; set; } = 3;
    public TimeSpan CircuitBreakerTimeout { get; set; } = TimeSpan.FromMinutes(5);
}

public class PerformanceMonitoringOptions
{
    public bool EnableRealTimeMonitoring { get; set; } = true;
    public bool EnableAutomaticOptimization { get; set; } = true;
    public int MonitoringIntervalSeconds { get; set; } = 30;
}

public class AdvancedConfigurationOptions
{
    public bool EnableHotReload { get; set; } = true;
    public bool EnableValidation { get; set; } = true;
    public bool EnableBackup { get; set; } = true;
}