using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SharpAngr.Core.Analysis;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.DataFlow;
using SharpAngr.Core.Analysis.Decompilation;
using SharpAngr.Core.Diagnostics;
using SharpAngr.Core.ErrorHandling;
using SharpAngr.Core.Execution;
using SharpAngr.Core.Knowledge;
using SharpAngr.Core.Logging;
using SharpAngr.Core.Memory;
using SharpAngr.Core.Solver;
using SharpAngr.Core.Symbolic;

namespace SharpAngr.Core.DependencyInjection;

/// <summary>
/// Extension methods for configuring SharpAngr services in dependency injection
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Add all SharpAngr services to the service collection
    /// </summary>
    /// <param name="services">Service collection to configure</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddSharpAngrServices(this IServiceCollection services)
    {
        // Core services
        services.AddSingleton<KnowledgeBase>();
        services.AddSingleton<IAnalysisManager, AnalysisManager>();
        services.AddTransient<IStateFactory, StateFactory>();
        
        // Memory and register services
        services.AddTransient<ISymbolicMemory, SymbolicMemory>();
        services.AddTransient<IRegisterState, RegisterState>();
        
        // Symbolic execution services
        services.AddTransient<ISymbolicSolver, Z3SymbolicSolver>();
        services.AddTransient<IConstraintSolver, Z3ConstraintSolver>();
        services.AddTransient<SymbolicExecutionManager>();
        
        // Analysis services
        services.AddTransient<CFGFast>();
        services.AddTransient<VariableRecovery>();
        services.AddTransient<StructuralAnalysis>();
        services.AddTransient<Decompiler>();
        
        // Production services
        services.AddSingleton<IErrorRecoveryManager, ErrorRecoveryManager>();
        services.AddSingleton<ITelemetryManager, TelemetryManager>();
        services.AddSingleton<IHealthMonitor, HealthMonitor>();
        
        // Telemetry exporters
        services.AddTransient<ConsoleTelemetryExporter>();
        services.AddTransient<FileTelemetryExporter>(provider =>
        {
            var logger = provider.GetRequiredService<ILogger<FileTelemetryExporter>>();
            return new FileTelemetryExporter("logs/telemetry.json", logger);
        });
        
        // Logging
        services.AddLogging(builder => builder.AddConsole());
        
        return services;
    }
    
    /// <summary>
    /// Add SharpAngr services with production configuration
    /// </summary>
    /// <param name="services">Service collection to configure</param>
    /// <param name="configureOptions">Configuration options</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddSharpAngrServicesForProduction(
        this IServiceCollection services, 
        Action<ProductionOptions>? configureOptions = null)
    {
        var options = new ProductionOptions();
        configureOptions?.Invoke(options);
        
        // Add base services
        services.AddSharpAngrServices();
        
        // Configure production-specific services
        if (options.EnableHealthMonitoring)
        {
            services.PostConfigure<HealthMonitorOptions>(opts =>
            {
                opts.MonitoringInterval = options.HealthCheckInterval;
                opts.EnableDetailedDiagnostics = options.EnableDetailedDiagnostics;
            });
        }
        
        if (options.EnableTelemetryExport)
        {
            services.AddHostedService<TelemetryExportService>();
        }
        
        // Configure error recovery
        services.Configure<RecoveryOptions>(opts =>
        {
            opts.MaxRetryAttempts = options.MaxRetryAttempts;
            opts.EnableCircuitBreaker = options.EnableCircuitBreaker;
            opts.CircuitBreakerThreshold = options.CircuitBreakerThreshold;
        });
        
        return services;
    }
}

/// <summary>
/// Production configuration options
/// </summary>
public class ProductionOptions
{
    public bool EnableHealthMonitoring { get; set; } = true;
    public bool EnableTelemetryExport { get; set; } = true;
    public bool EnableDetailedDiagnostics { get; set; } = false;
    public TimeSpan HealthCheckInterval { get; set; } = TimeSpan.FromMinutes(1);
    public int MaxRetryAttempts { get; set; } = 3;
    public bool EnableCircuitBreaker { get; set; } = true;
    public int CircuitBreakerThreshold { get; set; } = 5;
}

/// <summary>
/// Health monitor configuration options
/// </summary>
public class HealthMonitorOptions
{
    public TimeSpan MonitoringInterval { get; set; } = TimeSpan.FromMinutes(1);
    public bool EnableDetailedDiagnostics { get; set; } = false;
    public List<string> DisabledHealthChecks { get; set; } = new();
}

/// <summary>
/// Background service for telemetry export
/// </summary>
public class TelemetryExportService : Microsoft.Extensions.Hosting.BackgroundService
{
    private readonly ITelemetryManager _telemetry;
    private readonly IEnumerable<ITelemetryExporter> _exporters;
    private readonly ILogger<TelemetryExportService> _logger;

    public TelemetryExportService(
        ITelemetryManager telemetry,
        IEnumerable<ITelemetryExporter> exporters,
        ILogger<TelemetryExportService> logger)
    {
        _telemetry = telemetry;
        _exporters = exporters;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                foreach (var exporter in _exporters)
                {
                    await _telemetry.ExportMetricsAsync(exporter);
                }
                
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in telemetry export service");
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
    }
}