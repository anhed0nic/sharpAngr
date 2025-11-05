using System.Numerics;

namespace SharpAngr.Core.API;

/// <summary>
/// Global configuration for SharpAngr with Python angr-like options
/// </summary>
public static class SharpAngrConfig
{
    /// <summary>
    /// Global analysis options
    /// </summary>
    public static class Analysis
    {
        /// <summary>
        /// CFG construction options
        /// </summary>
        public static class CFG
        {
            public static bool DefaultNormalize { get; set; } = false;
            public static bool DefaultResolveIndirectJumps { get; set; } = false;
            public static bool DefaultForceCompleteScan { get; set; } = true;
            public static bool DefaultDataReferences { get; set; } = false;
            public static bool DefaultCrossReferences { get; set; } = false;
            public static int MaxFunctionSize { get; set; } = 0x10000; // 64KB max function size
            public static int MaxBasicBlocks { get; set; } = 10000;
        }
        
        /// <summary>
        /// Variable recovery options
        /// </summary>
        public static class VariableRecovery
        {
            public static bool UseTypeInference { get; set; } = true;
            public static bool RecoverStackVariables { get; set; } = true;
            public static bool RecoverGlobalVariables { get; set; } = true;
            public static int MaxVariableSize { get; set; } = 1024;
        }
        
        /// <summary>
        /// Decompilation options
        /// </summary>
        public static class Decompiler
        {
            public static bool OptimizeExpressions { get; set; } = true;
            public static bool RecoverStructures { get; set; } = true;
            public static bool InferTypes { get; set; } = true;
            public static string OutputLanguage { get; set; } = "C";
            public static bool GenerateComments { get; set; } = true;
        }
        
        /// <summary>
        /// Security analysis options
        /// </summary>
        public static class Security
        {
            public static bool DetectBufferOverflows { get; set; } = true;
            public static bool CheckStackIntegrity { get; set; } = true;
            public static bool AnalyzeReturnAddresses { get; set; } = true;
            public static bool ValidateCallConventions { get; set; } = true;
        }
    }
    
    /// <summary>
    /// Execution engine options
    /// </summary>
    public static class Execution
    {
        public static bool UseVEXOptimizations { get; set; } = true;
        public static bool EnableHooks { get; set; } = true;
        public static bool TrackMemoryAccess { get; set; } = true;
        public static int MaxExecutionSteps { get; set; } = 100000;
        public static int MaxSimulationTime { get; set; } = 300; // seconds
    }
    
    /// <summary>
    /// Memory model options
    /// </summary>
    public static class Memory
    {
        public static bool LazyMemoryLoading { get; set; } = true;
        public static bool CacheMemoryPages { get; set; } = true;
        public static int MaxMemoryUsage { get; set; } = 1024 * 1024 * 1024; // 1GB
        public static bool ValidateMemoryAccess { get; set; } = true;
    }
    
    /// <summary>
    /// Performance options
    /// </summary>
    public static class Performance
    {
        public static bool EnableParallelAnalysis { get; set; } = true;
        public static int MaxThreads { get; set; } = Environment.ProcessorCount;
        public static bool EnableAnalysisCaching { get; set; } = true;
        public static bool OptimizeMemoryUsage { get; set; } = true;
        public static TimeSpan AnalysisTimeout { get; set; } = TimeSpan.FromMinutes(30);
    }
    
    /// <summary>
    /// Logging and debugging options
    /// </summary>
    public static class Logging
    {
        public static bool EnableDebugLogging { get; set; } = false;
        public static bool LogAnalysisProgress { get; set; } = true;
        public static bool LogPerformanceMetrics { get; set; } = false;
        public static bool EnableVerboseOutput { get; set; } = false;
        public static string LogLevel { get; set; } = "Info";
    }
    
    /// <summary>
    /// Reset all options to defaults
    /// </summary>
    public static void ResetToDefaults()
    {
        // CFG defaults
        Analysis.CFG.DefaultNormalize = false;
        Analysis.CFG.DefaultResolveIndirectJumps = false;
        Analysis.CFG.DefaultForceCompleteScan = true;
        Analysis.CFG.DefaultDataReferences = false;
        Analysis.CFG.DefaultCrossReferences = false;
        Analysis.CFG.MaxFunctionSize = 0x10000;
        Analysis.CFG.MaxBasicBlocks = 10000;
        
        // Variable recovery defaults
        Analysis.VariableRecovery.UseTypeInference = true;
        Analysis.VariableRecovery.RecoverStackVariables = true;
        Analysis.VariableRecovery.RecoverGlobalVariables = true;
        Analysis.VariableRecovery.MaxVariableSize = 1024;
        
        // Decompiler defaults
        Analysis.Decompiler.OptimizeExpressions = true;
        Analysis.Decompiler.RecoverStructures = true;
        Analysis.Decompiler.InferTypes = true;
        Analysis.Decompiler.OutputLanguage = "C";
        Analysis.Decompiler.GenerateComments = true;
        
        // Security defaults
        Analysis.Security.DetectBufferOverflows = true;
        Analysis.Security.CheckStackIntegrity = true;
        Analysis.Security.AnalyzeReturnAddresses = true;
        Analysis.Security.ValidateCallConventions = true;
        
        // Execution defaults
        Execution.UseVEXOptimizations = true;
        Execution.EnableHooks = true;
        Execution.TrackMemoryAccess = true;
        Execution.MaxExecutionSteps = 100000;
        Execution.MaxSimulationTime = 300;
        
        // Memory defaults
        Memory.LazyMemoryLoading = true;
        Memory.CacheMemoryPages = true;
        Memory.MaxMemoryUsage = 1024 * 1024 * 1024;
        Memory.ValidateMemoryAccess = true;
        
        // Performance defaults
        Performance.EnableParallelAnalysis = true;
        Performance.MaxThreads = Environment.ProcessorCount;
        Performance.EnableAnalysisCaching = true;
        Performance.OptimizeMemoryUsage = true;
        Performance.AnalysisTimeout = TimeSpan.FromMinutes(30);
        
        // Logging defaults
        Logging.EnableDebugLogging = false;
        Logging.LogAnalysisProgress = true;
        Logging.LogPerformanceMetrics = false;
        Logging.EnableVerboseOutput = false;
        Logging.LogLevel = "Info";
    }
}

/// <summary>
/// Configuration builder for fluent API
/// </summary>
public class SharpAngrConfigBuilder
{
    private readonly Dictionary<string, object> _config = new();
    
    /// <summary>
    /// Configure CFG analysis
    /// </summary>
    public SharpAngrConfigBuilder WithCFG(Action<CFGConfigBuilder> configure)
    {
        var builder = new CFGConfigBuilder();
        configure(builder);
        _config["CFG"] = builder.Build();
        return this;
    }
    
    /// <summary>
    /// Configure variable recovery
    /// </summary>
    public SharpAngrConfigBuilder WithVariableRecovery(Action<VariableRecoveryConfigBuilder> configure)
    {
        var builder = new VariableRecoveryConfigBuilder();
        configure(builder);
        _config["VariableRecovery"] = builder.Build();
        return this;
    }
    
    /// <summary>
    /// Configure decompiler
    /// </summary>
    public SharpAngrConfigBuilder WithDecompiler(Action<DecompilerConfigBuilder> configure)
    {
        var builder = new DecompilerConfigBuilder();
        configure(builder);
        _config["Decompiler"] = builder.Build();
        return this;
    }
    
    /// <summary>
    /// Configure security analysis
    /// </summary>
    public SharpAngrConfigBuilder WithSecurity(Action<SecurityConfigBuilder> configure)
    {
        var builder = new SecurityConfigBuilder();
        configure(builder);
        _config["Security"] = builder.Build();
        return this;
    }
    
    /// <summary>
    /// Configure performance options
    /// </summary>
    public SharpAngrConfigBuilder WithPerformance(Action<PerformanceConfigBuilder> configure)
    {
        var builder = new PerformanceConfigBuilder();
        configure(builder);
        _config["Performance"] = builder.Build();
        return this;
    }
    
    /// <summary>
    /// Apply configuration to global settings
    /// </summary>
    public void Apply()
    {
        foreach (var (key, value) in _config)
        {
            ApplyConfiguration(key, value);
        }
    }
    
    private void ApplyConfiguration(string key, object config)
    {
        switch (key)
        {
            case "CFG":
                if (config is CFGConfig cfg)
                {
                    SharpAngrConfig.Analysis.CFG.DefaultNormalize = cfg.Normalize;
                    SharpAngrConfig.Analysis.CFG.DefaultResolveIndirectJumps = cfg.ResolveIndirectJumps;
                    SharpAngrConfig.Analysis.CFG.DefaultForceCompleteScan = cfg.ForceCompleteScan;
                    SharpAngrConfig.Analysis.CFG.MaxFunctionSize = cfg.MaxFunctionSize;
                }
                break;
                
            case "VariableRecovery":
                if (config is VariableRecoveryConfig vr)
                {
                    SharpAngrConfig.Analysis.VariableRecovery.UseTypeInference = vr.UseTypeInference;
                    SharpAngrConfig.Analysis.VariableRecovery.RecoverStackVariables = vr.RecoverStackVariables;
                    SharpAngrConfig.Analysis.VariableRecovery.MaxVariableSize = vr.MaxVariableSize;
                }
                break;
                
            case "Decompiler":
                if (config is DecompilerConfig dc)
                {
                    SharpAngrConfig.Analysis.Decompiler.OptimizeExpressions = dc.OptimizeExpressions;
                    SharpAngrConfig.Analysis.Decompiler.RecoverStructures = dc.RecoverStructures;
                    SharpAngrConfig.Analysis.Decompiler.OutputLanguage = dc.OutputLanguage;
                }
                break;
                
            case "Security":
                if (config is SecurityConfig sc)
                {
                    SharpAngrConfig.Analysis.Security.DetectBufferOverflows = sc.DetectBufferOverflows;
                    SharpAngrConfig.Analysis.Security.CheckStackIntegrity = sc.CheckStackIntegrity;
                }
                break;
                
            case "Performance":
                if (config is PerformanceConfig pc)
                {
                    SharpAngrConfig.Performance.EnableParallelAnalysis = pc.EnableParallelAnalysis;
                    SharpAngrConfig.Performance.MaxThreads = pc.MaxThreads;
                    SharpAngrConfig.Performance.AnalysisTimeout = pc.AnalysisTimeout;
                }
                break;
        }
    }
}

#region Configuration Builders

public class CFGConfigBuilder
{
    private bool _normalize = false;
    private bool _resolveIndirectJumps = false;
    private bool _forceCompleteScan = true;
    private int _maxFunctionSize = 0x10000;
    
    public CFGConfigBuilder Normalize(bool enable = true)
    {
        _normalize = enable;
        return this;
    }
    
    public CFGConfigBuilder ResolveIndirectJumps(bool enable = true)
    {
        _resolveIndirectJumps = enable;
        return this;
    }
    
    public CFGConfigBuilder ForceCompleteScan(bool enable = true)
    {
        _forceCompleteScan = enable;
        return this;
    }
    
    public CFGConfigBuilder MaxFunctionSize(int size)
    {
        _maxFunctionSize = size;
        return this;
    }
    
    internal CFGConfig Build() => new()
    {
        Normalize = _normalize,
        ResolveIndirectJumps = _resolveIndirectJumps,
        ForceCompleteScan = _forceCompleteScan,
        MaxFunctionSize = _maxFunctionSize
    };
}

public class VariableRecoveryConfigBuilder
{
    private bool _useTypeInference = true;
    private bool _recoverStackVariables = true;
    private int _maxVariableSize = 1024;
    
    public VariableRecoveryConfigBuilder UseTypeInference(bool enable = true)
    {
        _useTypeInference = enable;
        return this;
    }
    
    public VariableRecoveryConfigBuilder RecoverStackVariables(bool enable = true)
    {
        _recoverStackVariables = enable;
        return this;
    }
    
    public VariableRecoveryConfigBuilder MaxVariableSize(int size)
    {
        _maxVariableSize = size;
        return this;
    }
    
    internal VariableRecoveryConfig Build() => new()
    {
        UseTypeInference = _useTypeInference,
        RecoverStackVariables = _recoverStackVariables,
        MaxVariableSize = _maxVariableSize
    };
}

public class DecompilerConfigBuilder
{
    private bool _optimizeExpressions = true;
    private bool _recoverStructures = true;
    private string _outputLanguage = "C";
    
    public DecompilerConfigBuilder OptimizeExpressions(bool enable = true)
    {
        _optimizeExpressions = enable;
        return this;
    }
    
    public DecompilerConfigBuilder RecoverStructures(bool enable = true)
    {
        _recoverStructures = enable;
        return this;
    }
    
    public DecompilerConfigBuilder OutputLanguage(string language)
    {
        _outputLanguage = language;
        return this;
    }
    
    internal DecompilerConfig Build() => new()
    {
        OptimizeExpressions = _optimizeExpressions,
        RecoverStructures = _recoverStructures,
        OutputLanguage = _outputLanguage
    };
}

public class SecurityConfigBuilder
{
    private bool _detectBufferOverflows = true;
    private bool _checkStackIntegrity = true;
    
    public SecurityConfigBuilder DetectBufferOverflows(bool enable = true)
    {
        _detectBufferOverflows = enable;
        return this;
    }
    
    public SecurityConfigBuilder CheckStackIntegrity(bool enable = true)
    {
        _checkStackIntegrity = enable;
        return this;
    }
    
    internal SecurityConfig Build() => new()
    {
        DetectBufferOverflows = _detectBufferOverflows,
        CheckStackIntegrity = _checkStackIntegrity
    };
}

public class PerformanceConfigBuilder
{
    private bool _enableParallelAnalysis = true;
    private int _maxThreads = Environment.ProcessorCount;
    private TimeSpan _analysisTimeout = TimeSpan.FromMinutes(30);
    
    public PerformanceConfigBuilder EnableParallelAnalysis(bool enable = true)
    {
        _enableParallelAnalysis = enable;
        return this;
    }
    
    public PerformanceConfigBuilder MaxThreads(int threads)
    {
        _maxThreads = threads;
        return this;
    }
    
    public PerformanceConfigBuilder AnalysisTimeout(TimeSpan timeout)
    {
        _analysisTimeout = timeout;
        return this;
    }
    
    internal PerformanceConfig Build() => new()
    {
        EnableParallelAnalysis = _enableParallelAnalysis,
        MaxThreads = _maxThreads,
        AnalysisTimeout = _analysisTimeout
    };
}

#endregion

#region Configuration Classes

internal class CFGConfig
{
    public bool Normalize { get; set; }
    public bool ResolveIndirectJumps { get; set; }
    public bool ForceCompleteScan { get; set; }
    public int MaxFunctionSize { get; set; }
}

internal class VariableRecoveryConfig
{
    public bool UseTypeInference { get; set; }
    public bool RecoverStackVariables { get; set; }
    public int MaxVariableSize { get; set; }
}

internal class DecompilerConfig
{
    public bool OptimizeExpressions { get; set; }
    public bool RecoverStructures { get; set; }
    public string OutputLanguage { get; set; } = "C";
}

internal class SecurityConfig
{
    public bool DetectBufferOverflows { get; set; }
    public bool CheckStackIntegrity { get; set; }
}

internal class PerformanceConfig
{
    public bool EnableParallelAnalysis { get; set; }
    public int MaxThreads { get; set; }
    public TimeSpan AnalysisTimeout { get; set; }
}

#endregion