using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SharpAngr.Core.Validation;
using SharpAngr.Core.Validation.Validators;

namespace SharpAngr.Core.Extensions;

/// <summary>
/// Service collection extensions for validation framework registration
/// </summary>
public static partial class ServiceCollectionExtensions
{
    /// <summary>
    /// Register validation framework services
    /// </summary>
    public static IServiceCollection AddValidationFramework(this IServiceCollection services)
    {
        // Core validation services
        services.TryAddSingleton<IValidationFramework, ValidationFramework>();
        services.TryAddSingleton<IDataIntegrityManager, DataIntegrityManager>();
        
        // Built-in validators
        services.AddBuiltInValidators();
        
        return services;
    }
    
    /// <summary>
    /// Register validation framework with custom configuration
    /// </summary>
    public static IServiceCollection AddValidationFramework(this IServiceCollection services, 
        Action<ValidationOptions> configureOptions)
    {
        services.Configure(configureOptions);
        return services.AddValidationFramework();
    }
    
    /// <summary>
    /// Register built-in validators
    /// </summary>
    private static IServiceCollection AddBuiltInValidators(this IServiceCollection services)
    {
        // Register individual built-in validators as transient
        services.TryAddTransient<CFGStructuralValidator>();
        services.TryAddTransient<VariableNamingValidator>();
        services.TryAddTransient<DecompilationSyntaxValidator>();
        services.TryAddTransient<SymbolicStateConsistencyValidator>();
        services.TryAddTransient<BinaryFormatValidator>();
        
        return services;
    }
    
    /// <summary>
    /// Register custom validator
    /// </summary>
    public static IServiceCollection AddCustomValidator<T, TValidator>(this IServiceCollection services)
        where TValidator : class, IValidator<T>
    {
        services.TryAddTransient<IValidator<T>, TValidator>();
        return services;
    }
}

/// <summary>
/// Validation framework configuration options
/// </summary>
public class ValidationOptions
{
    /// <summary>
    /// Enable automatic validation during analysis
    /// </summary>
    public bool EnableAutoValidation { get; set; } = true;
    
    /// <summary>
    /// Maximum validation timeout in seconds
    /// </summary>
    public int ValidationTimeoutSeconds { get; set; } = 300;
    
    /// <summary>
    /// Enable data integrity tracking
    /// </summary>
    public bool EnableIntegrityTracking { get; set; } = true;
    
    /// <summary>
    /// Maximum number of modifications to track
    /// </summary>
    public int MaxModificationHistory { get; set; } = 1000;
    
    /// <summary>
    /// Enable comprehensive validation reporting
    /// </summary>
    public bool EnableComprehensiveReporting { get; set; } = true;
    
    /// <summary>
    /// Validation quality score threshold (0.0 - 1.0)
    /// </summary>
    public double QualityScoreThreshold { get; set; } = 0.8;
    
    /// <summary>
    /// Enable cross-component validation
    /// </summary>
    public bool EnableCrossComponentValidation { get; set; } = true;
    
    /// <summary>
    /// Custom validation rules configuration
    /// </summary>
    public Dictionary<string, object> CustomRules { get; set; } = new();
}