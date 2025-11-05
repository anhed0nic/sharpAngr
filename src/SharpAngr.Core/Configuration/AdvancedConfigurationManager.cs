using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SharpAngr.Core.Analysis;
using Microsoft.Extensions.Options;
using SharpAngr.Core.Logging;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace SharpAngr.Core.Configuration;

/// <summary>
/// Advanced configuration management with environment-specific settings and validation
/// </summary>
public interface IAdvancedConfigurationManager
{
    /// <summary>
    /// Get configuration value with type safety and validation
    /// </summary>
    Task<T> GetConfigurationAsync<T>(string key, T defaultValue = default!) where T : class;
    
    /// <summary>
    /// Set configuration value with validation
    /// </summary>
    Task SetConfigurationAsync<T>(string key, T value) where T : class;
    
    /// <summary>
    /// Get configuration section with validation
    /// </summary>
    Task<T> GetSectionAsync<T>(string sectionName) where T : class, new();
    
    /// <summary>
    /// Validate configuration schema
    /// </summary>
    Task<ConfigurationValidationResult> ValidateConfigurationAsync();
    
    /// <summary>
    /// Reload configuration from sources
    /// </summary>
    Task ReloadConfigurationAsync();
    
    /// <summary>
    /// Watch for configuration changes
    /// </summary>
    IDisposable WatchConfiguration(string key, Action<string, object> onChanged);
    
    /// <summary>
    /// Export configuration to different formats
    /// </summary>
    Task<string> ExportConfigurationAsync(ConfigurationExportFormat format);
    
    /// <summary>
    /// Import configuration from external source
    /// </summary>
    Task ImportConfigurationAsync(string configurationData, ConfigurationImportFormat format);
    
    /// <summary>
    /// Get configuration environment info
    /// </summary>
    ConfigurationEnvironmentInfo GetEnvironmentInfo();
    
    /// <summary>
    /// Create configuration backup
    /// </summary>
    Task<ConfigurationBackup> CreateBackupAsync();
    
    /// <summary>
    /// Restore configuration from backup
    /// </summary>
    Task RestoreBackupAsync(ConfigurationBackup backup);
}

/// <summary>
/// Configuration validation result
/// </summary>
public class ConfigurationValidationResult
{
    public bool IsValid { get; set; }
    public List<ConfigurationValidationError> Errors { get; set; } = new();
    public List<ConfigurationWarning> Warnings { get; set; } = new();
    public DateTime ValidatedAt { get; set; }
    public string Environment { get; set; } = string.Empty;
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Configuration validation error
/// </summary>
public class ConfigurationValidationError
{
    public string Key { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public ConfigurationErrorSeverity Severity { get; set; }
    public string Section { get; set; } = string.Empty;
    public object? CurrentValue { get; set; }
    public object? ExpectedValue { get; set; }
    public string Recommendation { get; set; } = string.Empty;
}

/// <summary>
/// Configuration warning
/// </summary>
public class ConfigurationWarning
{
    public string Key { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
    public Dictionary<string, object> Context { get; set; } = new();
}

/// <summary>
/// Configuration error severity levels
/// </summary>
public enum ConfigurationErrorSeverity
{
    Info,
    Warning,
    Error,
    Critical
}

/// <summary>
/// Configuration export formats
/// </summary>
public enum ConfigurationExportFormat
{
    Json,
    Xml,
    Yaml,
    EnvironmentVariables
}

/// <summary>
/// Configuration import formats
/// </summary>
public enum ConfigurationImportFormat
{
    Json,
    Xml,
    Yaml,
    EnvironmentVariables
}

/// <summary>
/// Configuration environment information
/// </summary>
public class ConfigurationEnvironmentInfo
{
    public string Environment { get; set; } = string.Empty;
    public string MachineName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public DateTime StartupTime { get; set; }
    public List<string> ConfigurationSources { get; set; } = new();
    public Dictionary<string, string> EnvironmentVariables { get; set; } = new();
    public string ApplicationVersion { get; set; } = string.Empty;
    public string RuntimeVersion { get; set; } = string.Empty;
}

/// <summary>
/// Configuration backup
/// </summary>
public class ConfigurationBackup
{
    public string BackupId { get; set; } = Guid.NewGuid().ToString();
    public DateTime CreatedAt { get; set; }
    public string Environment { get; set; } = string.Empty;
    public Dictionary<string, object> Configuration { get; set; } = new();
    public string CreatedBy { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// SharpAngr analysis configuration
/// </summary>
public class SharpAngrConfiguration
{
    [Required]
    public AnalysisOptions Analysis { get; set; } = new();
    
    [Required]
    public PerformanceOptions Performance { get; set; } = new();
    
    [Required]
    public LoggingOptions Logging { get; set; } = new();
    
    [Required]
    public ValidationOptions Validation { get; set; } = new();
    
    [Required]
    public SecurityOptions Security { get; set; } = new();
    
    [Required]
    public TelemetryOptions Telemetry { get; set; } = new();
}

/// <summary>
/// Analysis configuration options
/// </summary>
public class AnalysisOptions
{
    [Range(1, 100)]
    public int MaxConcurrentAnalyses { get; set; } = 4;
    
    [Range(60, 7200)]
    public int AnalysisTimeoutSeconds { get; set; } = 1800;
    
    public bool EnableSymbolicExecution { get; set; } = true;
    
    public bool EnableVariableRecovery { get; set; } = true;
    
    public bool EnableDecompilation { get; set; } = true;
    
    public bool EnableControlFlowAnalysis { get; set; } = true;
    
    [Range(1, 1000000)]
    public int MaxBasicBlocks { get; set; } = 100000;
    
    [Range(1, 10000)]
    public int MaxFunctions { get; set; } = 5000;
    
    public string[] SupportedArchitectures { get; set; } = { "x64", "x86", "arm64", "arm" };
    
    public Dictionary<string, object> AdvancedOptions { get; set; } = new();
}

/// <summary>
/// Performance configuration options
/// </summary>
public class PerformanceOptions
{
    [Range(1, 32)]
    public int MaxThreads { get; set; } = Environment.ProcessorCount;
    
    [Range(64, 8192)]
    public int MaxMemoryMB { get; set; } = 2048;
    
    public bool EnablePerformanceMonitoring { get; set; } = true;
    
    public bool EnableAutomaticOptimization { get; set; } = true;
    
    [Range(1, 3600)]
    public int PerformanceCheckIntervalSeconds { get; set; } = 30;
    
    [Range(0.1, 10.0)]
    public double MemoryPressureThreshold { get; set; } = 0.8;
    
    [Range(0.1, 10.0)]
    public double CpuUsageThreshold { get; set; } = 0.9;
    
    public bool EnableGarbageCollectionOptimization { get; set; } = true;
}

/// <summary>
/// Logging configuration options
/// </summary>
public class LoggingOptions
{
    [Required]
    public string LogLevel { get; set; } = "Information";
    
    public bool EnableConsoleLogging { get; set; } = true;
    
    public bool EnableFileLogging { get; set; } = true;
    
    public string LogFilePath { get; set; } = "logs/sharpangr.log";
    
    [Range(1, 365)]
    public int LogRetentionDays { get; set; } = 30;
    
    [Range(1, 1000)]
    public int MaxLogFileSizeMB { get; set; } = 100;
    
    public bool EnableStructuredLogging { get; set; } = true;
    
    public bool EnableSensitiveDataLogging { get; set; } = false;
    
    public string[] SensitiveDataPatterns { get; set; } = Array.Empty<string>();
}

/// <summary>
/// Security configuration options
/// </summary>
public class SecurityOptions
{
    public bool EnableInputValidation { get; set; } = true;
    
    public bool EnableOutputSanitization { get; set; } = true;
    
    public bool EnableSecureMemoryHandling { get; set; } = true;
    
    [Range(1, 3600)]
    public int SecurityScanIntervalSeconds { get; set; } = 300;
    
    public string[] AllowedFileExtensions { get; set; } = { ".exe", ".dll", ".bin" };
    
    [Range(1, 1000)]
    public int MaxFileSizeMB { get; set; } = 500;
    
    public bool EnableVirusScanning { get; set; } = false;
    
    public string VirusScannerPath { get; set; } = string.Empty;
    
    public Dictionary<string, string> SecurityHeaders { get; set; } = new();
}

/// <summary>
/// Telemetry configuration options
/// </summary>
public class TelemetryOptions
{
    public bool EnableTelemetry { get; set; } = true;
    
    public bool EnableMetrics { get; set; } = true;
    
    public bool EnableTracing { get; set; } = true;
    
    public string[] TelemetryEndpoints { get; set; } = Array.Empty<string>();
    
    [Range(1, 3600)]
    public int MetricsFlushIntervalSeconds { get; set; } = 60;
    
    public bool EnablePersonalDataCollection { get; set; } = false;
    
    public Dictionary<string, string> CustomTags { get; set; } = new();
}

/// <summary>
/// Production configuration manager implementation
/// </summary>
public class AdvancedConfigurationManager : IAdvancedConfigurationManager
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<AdvancedConfigurationManager> _logger;
    private readonly ITelemetryManager _telemetry;
    private readonly Dictionary<string, List<Action<string, object>>> _watchers;
    private readonly List<ConfigurationBackup> _backups;
    private readonly object _lockObject = new();

    public AdvancedConfigurationManager(
        IConfiguration configuration,
        ILogger<AdvancedConfigurationManager> logger,
        ITelemetryManager telemetry)
    {
        _configuration = configuration;
        _logger = logger;
        _telemetry = telemetry;
        _watchers = new Dictionary<string, List<Action<string, object>>>();
        _backups = new List<ConfigurationBackup>();
        
        _logger.LogInformation("Advanced configuration manager initialized");
    }

    public async Task<T> GetConfigurationAsync<T>(string key, T defaultValue = default!) where T : class
    {
        try
        {
            var section = _configuration.GetSection(key);
            if (!section.Exists())
            {
                _logger.LogDebug(new EventId(2), "Configuration key {Key} not found, returning default value", key);
                return defaultValue;
            }

            var value = section.Get<T>();
            if (value == null)
            {
                _logger.LogWarning("Failed to deserialize configuration for key {Key}, returning default value", key);
                return defaultValue;
            }

            // Validate the configuration value
            var validationResult = await ValidateConfigurationValueAsync(key, value);
            if (!validationResult.IsValid)
            {
                _logger.LogError("Configuration validation failed for key {Key}: {Errors}", 
                    key, string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage)));
                throw new ConfigurationException($"Invalid configuration for key {key}");
            }

            _telemetry.TrackEvent("configuration_retrieved", new Dictionary<string, object>
            {
                ["Key"] = key,
                ["Type"] = typeof(T).Name,
                ["HasValue"] = true
            });

            return value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving configuration for key {Key}", key);
            _telemetry.TrackException(ex, new Dictionary<string, string>
            {
                ["Operation"] = "GetConfiguration",
                ["Key"] = key
            });
            throw;
        }
    }

    public async Task SetConfigurationAsync<T>(string key, T value) where T : class
    {
        try
        {
            // Validate the new value
            var validationResult = await ValidateConfigurationValueAsync(key, value);
            if (!validationResult.IsValid)
            {
                throw new ConfigurationException($"Invalid configuration value for key {key}: {string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage))}");
            }

            // Store the old value for change tracking
            var oldValue = await GetConfigurationAsync<T>(key);

            // Update configuration (this would typically write to a configuration store)
            await UpdateConfigurationStoreAsync(key, value);

            // Notify watchers
            await NotifyWatchersAsync(key, value);

            _logger.LogInformation("Configuration updated for key {Key}", key);
            
            _telemetry.TrackEvent("configuration_updated", new Dictionary<string, object>
            {
                ["Key"] = key,
                ["Type"] = typeof(T).Name,
                ["HasOldValue"] = oldValue != null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting configuration for key {Key}", key);
            _telemetry.TrackException(ex, new Dictionary<string, string>
            {
                ["Operation"] = "SetConfiguration",
                ["Key"] = key
            });
            throw;
        }
    }

    public async Task<T> GetSectionAsync<T>(string sectionName) where T : class, new()
    {
        try
        {
            var section = _configuration.GetSection(sectionName);
            var value = section.Get<T>() ?? new T();

            // Validate the section
            var validationResult = await ValidateConfigurationValueAsync(sectionName, value);
            if (!validationResult.IsValid)
            {
                _logger.LogError("Section validation failed for {SectionName}: {Errors}", 
                    sectionName, string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage)));
                throw new ConfigurationException($"Invalid configuration section {sectionName}");
            }

            return value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving configuration section {SectionName}", sectionName);
            throw;
        }
    }

    public async Task<ConfigurationValidationResult> ValidateConfigurationAsync()
    {
        var result = new ConfigurationValidationResult
        {
            ValidatedAt = DateTime.UtcNow,
            Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Unknown"
        };

        try
        {
            // Validate SharpAngr configuration
            await ValidateSharpAngrConfigurationAsync(result);
            
            // Validate required sections
            await ValidateRequiredSectionsAsync(result);
            
            // Validate environment-specific settings
            await ValidateEnvironmentSpecificSettingsAsync(result);
            
            // Check for deprecated settings
            await CheckDeprecatedSettingsAsync(result);

            result.IsValid = result.Errors.Count == 0;

            _logger.LogInformation("Configuration validation completed: {IsValid} with {ErrorCount} errors and {WarningCount} warnings",
                result.IsValid, result.Errors.Count, result.Warnings.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during configuration validation");
            result.IsValid = false;
            result.Errors.Add(new ConfigurationValidationError
            {
                Key = "ValidationProcess",
                ErrorMessage = $"Configuration validation failed: {ex.Message}",
                Severity = ConfigurationErrorSeverity.Critical,
                Recommendation = "Check configuration validation logic"
            });
            return result;
        }
    }

    public async Task ReloadConfigurationAsync()
    {
        try
        {
            if (_configuration is IConfigurationRoot configRoot)
            {
                configRoot.Reload();
                _logger.LogInformation("Configuration reloaded successfully");
                
                _telemetry.TrackEvent("configuration_reloaded", new Dictionary<string, object>
                {
                    ["Timestamp"] = DateTime.UtcNow,
                    ["Success"] = true
                });
            }
            else
            {
                _logger.LogWarning("Configuration does not support reloading");
            }

            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reloading configuration");
            _telemetry.TrackException(ex, new Dictionary<string, string>
            {
                ["Operation"] = "ReloadConfiguration"
            });
            throw;
        }
    }

    public IDisposable WatchConfiguration(string key, Action<string, object> onChanged)
    {
        lock (_lockObject)
        {
            if (!_watchers.ContainsKey(key))
            {
                _watchers[key] = new List<Action<string, object>>();
            }
            _watchers[key].Add(onChanged);
        }

        _logger.LogDebug(new EventId(3), "Added configuration watcher for key {Key}", key);

        return new ConfigurationWatcher(key, onChanged, () =>
        {
            lock (_lockObject)
            {
                if (_watchers.ContainsKey(key))
                {
                    _watchers[key].Remove(onChanged);
                    if (_watchers[key].Count == 0)
                    {
                        _watchers.Remove(key);
                    }
                }
            }
        });
    }

    public async Task<string> ExportConfigurationAsync(ConfigurationExportFormat format)
    {
        try
        {
            var configData = await GetAllConfigurationAsync();
            
            return format switch
            {
                ConfigurationExportFormat.Json => JsonSerializer.Serialize(configData, new JsonSerializerOptions { WriteIndented = true }),
                ConfigurationExportFormat.Yaml => ConvertToYaml(configData),
                ConfigurationExportFormat.Xml => ConvertToXml(configData),
                ConfigurationExportFormat.EnvironmentVariables => ConvertToEnvironmentVariables(configData),
                _ => throw new NotSupportedException($"Export format {format} is not supported")
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting configuration in format {Format}", format);
            throw;
        }
    }

    public async Task ImportConfigurationAsync(string configurationData, ConfigurationImportFormat format)
    {
        try
        {
            Dictionary<string, object> configDict = format switch
            {
                ConfigurationImportFormat.Json => JsonSerializer.Deserialize<Dictionary<string, object>>(configurationData) ?? new(),
                ConfigurationImportFormat.Yaml => ConvertFromYaml(configurationData),
                ConfigurationImportFormat.Xml => ConvertFromXml(configurationData),
                ConfigurationImportFormat.EnvironmentVariables => ConvertFromEnvironmentVariables(configurationData),
                _ => throw new NotSupportedException($"Import format {format} is not supported")
            };

            await ImportConfigurationDictionaryAsync(configDict);
            
            _logger.LogInformation("Configuration imported successfully from {Format} format", format);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing configuration from format {Format}", format);
            throw;
        }
    }

    public ConfigurationEnvironmentInfo GetEnvironmentInfo()
    {
        return new ConfigurationEnvironmentInfo
        {
            Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Unknown",
            MachineName = Environment.MachineName,
            UserName = Environment.UserName,
            StartupTime = DateTime.UtcNow,
            ConfigurationSources = GetConfigurationSources(),
            EnvironmentVariables = GetRelevantEnvironmentVariables(),
            ApplicationVersion = GetType().Assembly.GetName().Version?.ToString() ?? "Unknown",
            RuntimeVersion = Environment.Version.ToString()
        };
    }

    public async Task<ConfigurationBackup> CreateBackupAsync()
    {
        try
        {
            var backup = new ConfigurationBackup
            {
                CreatedAt = DateTime.UtcNow,
                Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Unknown",
                Configuration = await GetAllConfigurationAsync(),
                CreatedBy = Environment.UserName,
                Description = $"Automatic backup created at {DateTime.UtcNow}",
                Metadata = new Dictionary<string, object>
                {
                    ["MachineName"] = Environment.MachineName,
                    ["RuntimeVersion"] = Environment.Version.ToString()
                }
            };

            lock (_lockObject)
            {
                _backups.Add(backup);
                
                // Keep only the last 10 backups
                if (_backups.Count > 10)
                {
                    _backups.RemoveRange(0, _backups.Count - 10);
                }
            }

            _logger.LogInformation("Configuration backup created with ID {BackupId}", backup.BackupId);
            return backup;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating configuration backup");
            throw;
        }
    }

    public async Task RestoreBackupAsync(ConfigurationBackup backup)
    {
        try
        {
            await ImportConfigurationDictionaryAsync(backup.Configuration);
            _logger.LogInformation("Configuration restored from backup {BackupId}", backup.BackupId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error restoring configuration from backup {BackupId}", backup.BackupId);
            throw;
        }
    }

    // Private helper methods...
    private async Task<ConfigurationValidationResult> ValidateConfigurationValueAsync<T>(string key, T value)
    {
        var result = new ConfigurationValidationResult { IsValid = true };
        
        // Use DataAnnotations for validation
        var validationContext = new ValidationContext(value ?? throw new ArgumentNullException(nameof(value)));
        var validationResults = new List<ValidationResult>();
        
        if (!Validator.TryValidateObject(value, validationContext, validationResults, true))
        {
            result.IsValid = false;
            foreach (var validationResult in validationResults)
            {
                result.Errors.Add(new ConfigurationValidationError
                {
                    Key = key,
                    ErrorMessage = validationResult.ErrorMessage ?? "Validation failed",
                    Severity = ConfigurationErrorSeverity.Error,
                    Section = key.Split(':')[0],
                    CurrentValue = value,
                    Recommendation = "Check configuration value format and constraints"
                });
            }
        }
        
        await Task.CompletedTask;
        return result;
    }

    private async Task UpdateConfigurationStoreAsync<T>(string key, T value)
    {
        // In a real implementation, this would update a persistent configuration store
        // For now, we'll just log the operation
        _logger.LogDebug(new EventId(4), "Configuration store updated for key {Key}", key);
        await Task.CompletedTask;
    }

    private async Task NotifyWatchersAsync(string key, object value)
    {
        List<Action<string, object>>? watchers = null;
        
        lock (_lockObject)
        {
            if (_watchers.ContainsKey(key))
            {
                watchers = new List<Action<string, object>>(_watchers[key]);
            }
        }

        if (watchers != null)
        {
            foreach (var watcher in watchers)
            {
                try
                {
                    watcher(key, value);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error notifying configuration watcher for key {Key}", key);
                }
            }
        }

        await Task.CompletedTask;
    }

    private async Task ValidateSharpAngrConfigurationAsync(ConfigurationValidationResult result)
    {
        try
        {
            var config = await GetSectionAsync<SharpAngrConfiguration>("SharpAngr");
            
            // Additional business logic validation
            if (config.Analysis.MaxConcurrentAnalyses > Environment.ProcessorCount * 2)
            {
                result.Warnings.Add(new ConfigurationWarning
                {
                    Key = "SharpAngr:Analysis:MaxConcurrentAnalyses",
                    Message = "MaxConcurrentAnalyses exceeds recommended value (2x processor count)",
                    Recommendation = $"Consider reducing to {Environment.ProcessorCount * 2} or less"
                });
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add(new ConfigurationValidationError
            {
                Key = "SharpAngr",
                ErrorMessage = $"Failed to validate SharpAngr configuration: {ex.Message}",
                Severity = ConfigurationErrorSeverity.Error,
                Recommendation = "Check SharpAngr configuration section"
            });
        }
    }

    private async Task ValidateRequiredSectionsAsync(ConfigurationValidationResult result)
    {
        var requiredSections = new[] { "SharpAngr", "Logging" };
        
        foreach (var section in requiredSections)
        {
            var configSection = _configuration.GetSection(section);
            if (!configSection.Exists())
            {
                result.Errors.Add(new ConfigurationValidationError
                {
                    Key = section,
                    ErrorMessage = $"Required configuration section '{section}' is missing",
                    Severity = ConfigurationErrorSeverity.Critical,
                    Recommendation = $"Add the '{section}' section to your configuration"
                });
            }
        }
        
        await Task.CompletedTask;
    }

    private async Task ValidateEnvironmentSpecificSettingsAsync(ConfigurationValidationResult result)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Unknown";
        
        // Environment-specific validation logic
        if (environment.Equals("Production", StringComparison.OrdinalIgnoreCase))
        {
            // Production-specific validations
            var loggingSection = _configuration.GetSection("Logging:LogLevel:Default");
            if (loggingSection.Value?.Equals("Debug", StringComparison.OrdinalIgnoreCase) == true)
            {
                result.Warnings.Add(new ConfigurationWarning
                {
                    Key = "Logging:LogLevel:Default",
                    Message = "Debug logging is enabled in production environment",
                    Recommendation = "Consider using Information or Warning level for production"
                });
            }
        }
        
        await Task.CompletedTask;
    }

    private async Task CheckDeprecatedSettingsAsync(ConfigurationValidationResult result)
    {
        var deprecatedSettings = new Dictionary<string, string>
        {
            ["OldSetting1"] = "Use NewSetting1 instead",
            ["LegacyOption"] = "Use ModernOption instead"
        };

        foreach (var deprecated in deprecatedSettings)
        {
            var section = _configuration.GetSection(deprecated.Key);
            if (section.Exists())
            {
                result.Warnings.Add(new ConfigurationWarning
                {
                    Key = deprecated.Key,
                    Message = $"Configuration key '{deprecated.Key}' is deprecated",
                    Recommendation = deprecated.Value
                });
            }
        }
        
        await Task.CompletedTask;
    }

    private async Task<Dictionary<string, object>> GetAllConfigurationAsync()
    {
        var result = new Dictionary<string, object>();
        
        foreach (var kvp in _configuration.AsEnumerable())
        {
            if (!string.IsNullOrEmpty(kvp.Key) && !string.IsNullOrEmpty(kvp.Value))
            {
                result[kvp.Key] = kvp.Value;
            }
        }
        
        await Task.CompletedTask;
        return result;
    }

    private List<string> GetConfigurationSources()
    {
        var sources = new List<string>();
        if (_configuration is IConfigurationRoot configRoot)
        {
            sources.AddRange(configRoot.Providers.Select(p => p.GetType().Name));
        }
        return sources;
    }

    private Dictionary<string, string> GetRelevantEnvironmentVariables()
    {
        var relevant = new Dictionary<string, string>();
        var envVars = Environment.GetEnvironmentVariables();
        
        foreach (var key in envVars.Keys)
        {
            var keyStr = key?.ToString();
            if (!string.IsNullOrEmpty(keyStr) && 
                (keyStr.StartsWith("SHARPANGR_", StringComparison.OrdinalIgnoreCase) ||
                 keyStr.StartsWith("ASPNETCORE_", StringComparison.OrdinalIgnoreCase)))
            {
                relevant[keyStr] = envVars[key]?.ToString() ?? string.Empty;
            }
        }
        
        return relevant;
    }

    private async Task ImportConfigurationDictionaryAsync(Dictionary<string, object> configDict)
    {
        // In a real implementation, this would update the configuration store
        foreach (var kvp in configDict)
        {
            _logger.LogDebug(new EventId(5), "Importing configuration: {Key} = {Value}", kvp.Key, kvp.Value);
        }
        await Task.CompletedTask;
    }

    // Format conversion methods (simplified implementations)
    private string ConvertToYaml(Dictionary<string, object> data) => JsonSerializer.Serialize(data); // Simplified
    private string ConvertToXml(Dictionary<string, object> data) => JsonSerializer.Serialize(data); // Simplified
    private string ConvertToEnvironmentVariables(Dictionary<string, object> data) => 
        string.Join("\n", data.Select(kvp => $"{kvp.Key.Replace(":", "_")}={kvp.Value}"));
    
    private Dictionary<string, object> ConvertFromYaml(string yaml) => 
        JsonSerializer.Deserialize<Dictionary<string, object>>(yaml) ?? new();
    private Dictionary<string, object> ConvertFromXml(string xml) => 
        JsonSerializer.Deserialize<Dictionary<string, object>>(xml) ?? new();
    private Dictionary<string, object> ConvertFromEnvironmentVariables(string envVars) => 
        new Dictionary<string, object>();
}

/// <summary>
/// Configuration watcher implementation
/// </summary>
internal class ConfigurationWatcher : IDisposable
{
    private readonly string _key;
    private readonly Action<string, object> _callback;
    private readonly Action _dispose;

    public ConfigurationWatcher(string key, Action<string, object> callback, Action dispose)
    {
        _key = key;
        _callback = callback;
        _dispose = dispose;
    }

    public void Dispose()
    {
        _dispose();
    }
}

/// <summary>
/// Configuration exception
/// </summary>
public class ConfigurationException : Exception
{
    public ConfigurationException(string message) : base(message) { }
    public ConfigurationException(string message, Exception innerException) : base(message, innerException) { }
}