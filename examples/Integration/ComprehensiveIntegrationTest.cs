using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SharpAngr.Core.Loading;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.DataFlow;
using SharpAngr.Core.Performance;
using SharpAngr.Core.Testing;

namespace SharpAngr.Examples.Integration;

/// <summary>
/// Comprehensive integration test example demonstrating SharpAngr's capabilities.
/// This example showcases the complete analysis pipeline from binary loading to decompilation.
/// </summary>
public class ComprehensiveIntegrationTest
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ComprehensiveIntegrationTest> _logger;
    private readonly PerformanceProfiler _profiler;
    private readonly ValidationFramework _validator;

    public ComprehensiveIntegrationTest()
    {
        // Set up dependency injection
        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();
        
        _logger = _serviceProvider.GetRequiredService<ILogger<ComprehensiveIntegrationTest>>();
        _profiler = _serviceProvider.GetRequiredService<PerformanceProfiler>();
        _validator = _serviceProvider.GetRequiredService<ValidationFramework>();
    }

    /// <summary>
    /// Run the complete integration test suite
    /// </summary>
    public async Task<IntegrationTestResult> RunIntegrationTestAsync(string binaryPath)
    {
        _logger.LogInformation("Starting comprehensive integration test for: {BinaryPath}", binaryPath);
        
        var result = new IntegrationTestResult
        {
            BinaryPath = binaryPath,
            StartTime = DateTime.UtcNow
        };

        try
        {
            // Phase 1: Binary Loading and Validation
            _logger.LogInformation("Phase 1: Binary Loading and Validation");
            result.BinaryLoadingResult = await TestBinaryLoadingAsync(binaryPath);

            // Phase 2: Architecture Detection and Setup
            _logger.LogInformation("Phase 2: Architecture Detection and Setup");
            result.ArchitectureDetectionResult = await TestArchitectureDetectionAsync(result.BinaryLoadingResult.LoadedBinary);

            // Phase 3: CFG Generation and Analysis
            _logger.LogInformation("Phase 3: CFG Generation and Analysis");
            result.CFGAnalysisResult = await TestCFGGenerationAsync(result.BinaryLoadingResult.LoadedBinary);

            // Phase 4: Variable Recovery
            _logger.LogInformation("Phase 4: Variable Recovery");
            result.VariableRecoveryResult = await TestVariableRecoveryAsync(result.CFGAnalysisResult.CFG);

            // Phase 5: Decompilation
            _logger.LogInformation("Phase 5: Decompilation");
            result.DecompilationResult = await TestDecompilationAsync(
                result.CFGAnalysisResult.CFG, 
                result.VariableRecoveryResult.VariableRecovery);

            // Phase 6: Performance Analysis
            _logger.LogInformation("Phase 6: Performance Analysis");
            result.PerformanceAnalysisResult = await TestPerformanceAnalysisAsync(result.BinaryLoadingResult.LoadedBinary);

            // Phase 7: API Compatibility Validation
            _logger.LogInformation("Phase 7: API Compatibility Validation");
            result.CompatibilityValidationResult = await TestAPICompatibilityAsync(binaryPath);

            // Phase 8: Quality Assessment
            _logger.LogInformation("Phase 8: Quality Assessment");
            result.QualityAssessmentResult = await TestQualityAssessmentAsync(result);

            result.Success = CalculateOverallSuccess(result);
            _logger.LogInformation("Integration test completed. Success: {Success}", result.Success);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Integration test failed");
            result.Error = ex.Message;
            result.Success = false;
        }
        finally
        {
            result.EndTime = DateTime.UtcNow;
            result.Duration = result.EndTime - result.StartTime;
        }

        return result;
    }

    /// <summary>
    /// Test binary loading capabilities
    /// </summary>
    private async Task<BinaryLoadingTestResult> TestBinaryLoadingAsync(string binaryPath)
    {
        var result = new BinaryLoadingTestResult();

        var loadResult = await _profiler.ProfileAsync("Binary_Loading", async () =>
        {
            var loader = new BinaryLoader(_serviceProvider);
            return await Task.Run(() => loader.LoadBinary(binaryPath));
        });

        result.LoadingPerformance = loadResult;
        result.LoadedBinary = loadResult.Result as LoadedBinary;
        result.Success = result.LoadedBinary != null;

        if (result.LoadedBinary != null)
        {
            result.FileSize = new FileInfo(binaryPath).Length;
            result.DetectedFormat = result.LoadedBinary.Format?.ToString() ?? "Unknown";
            result.ArchitectureName = result.LoadedBinary.Architecture?.Name ?? "Unknown";
            result.MemoryRegionCount = result.LoadedBinary.MemoryRegions.Count;
            result.SymbolCount = result.LoadedBinary.Symbols.Count;
            result.ImportCount = result.LoadedBinary.Imports.Count;
            result.ExportCount = result.LoadedBinary.Exports.Count;

            _logger.LogInformation("Binary loaded successfully: {Format} {Architecture}, {Regions} regions, {Symbols} symbols",
                result.DetectedFormat, result.ArchitectureName, result.MemoryRegionCount, result.SymbolCount);
        }
        else
        {
            result.Error = "Failed to load binary";
            _logger.LogError("Failed to load binary: {BinaryPath}", binaryPath);
        }

        return result;
    }

    /// <summary>
    /// Test architecture detection accuracy
    /// </summary>
    private async Task<ArchitectureDetectionTestResult> TestArchitectureDetectionAsync(LoadedBinary? binary)
    {
        var result = new ArchitectureDetectionTestResult();

        if (binary?.Architecture == null)
        {
            result.Error = "No architecture detected";
            return result;
        }

        result.DetectedArchitecture = binary.Architecture.Name;
        result.BitSize = binary.Architecture.Bits;
        result.Endianness = binary.Architecture.BigEndian ? "Big" : "Little";
        result.RegisterCount = binary.Architecture.RegisterNames.Count;

        // Validate architecture consistency
        result.Success = ValidateArchitectureConsistency(binary.Architecture);

        if (result.Success)
        {
            _logger.LogInformation("Architecture detection successful: {Arch} ({Bits}-bit, {Endian} endian)",
                result.DetectedArchitecture, result.BitSize, result.Endianness);
        }
        else
        {
            result.Error = "Architecture validation failed";
            _logger.LogError("Architecture validation failed for: {Arch}", result.DetectedArchitecture);
        }

        return result;
    }

    /// <summary>
    /// Test CFG generation and analysis
    /// </summary>
    private async Task<CFGAnalysisTestResult> TestCFGGenerationAsync(LoadedBinary? binary)
    {
        var result = new CFGAnalysisTestResult();

        if (binary == null)
        {
            result.Error = "No binary available for CFG analysis";
            return result;
        }

        var cfgResult = await _profiler.ProfileAsync("CFG_Generation", async () =>
        {
            var cfg = new CFGFast(binary, _serviceProvider);
            await Task.Run(() =>
            {
                // Analyze entry function
                cfg.AnalyzeFunction(binary.EntryPoint);
                
                // Analyze additional functions if available
                foreach (var export in binary.Exports.Values.Take(5)) // Limit to first 5 exports
                {
                    try
                    {
                        cfg.AnalyzeFunction(export);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning("Failed to analyze function at {Address:X}: {Error}", export, ex.Message);
                    }
                }
            });
            
            return cfg;
        });

        result.GenerationPerformance = cfgResult;
        result.CFG = cfgResult.Result as CFGFast;
        result.Success = result.CFG != null;

        if (result.CFG != null)
        {
            result.FunctionCount = result.CFG.Functions.Count;
            result.BasicBlockCount = result.CFG.Functions.Values.Sum(f => f.BasicBlocks.Count);
            result.EdgeCount = result.CFG.Functions.Values.Sum(f => 
                f.BasicBlocks.Sum(bb => bb.Successors.Count));

            // Validate CFG structure
            result.StructuralValidation = ValidateCFGStructure(result.CFG);

            _logger.LogInformation("CFG generated: {Functions} functions, {BasicBlocks} basic blocks, {Edges} edges",
                result.FunctionCount, result.BasicBlockCount, result.EdgeCount);
        }
        else
        {
            result.Error = "CFG generation failed";
            _logger.LogError("CFG generation failed");
        }

        return result;
    }

    /// <summary>
    /// Test variable recovery capabilities
    /// </summary>
    private async Task<VariableRecoveryTestResult> TestVariableRecoveryAsync(CFGFast? cfg)
    {
        var result = new VariableRecoveryTestResult();

        if (cfg == null)
        {
            result.Error = "No CFG available for variable recovery";
            return result;
        }

        var recoveryResult = await _profiler.ProfileAsync("Variable_Recovery", async () =>
        {
            var varRecovery = new VariableRecovery(cfg, _serviceProvider);
            await Task.Run(() => varRecovery.RecoverVariables());
            return varRecovery;
        });

        result.RecoveryPerformance = recoveryResult;
        result.VariableRecovery = recoveryResult.Result as VariableRecovery;
        result.Success = result.VariableRecovery != null;

        if (result.VariableRecovery != null)
        {
            result.VariableCount = result.VariableRecovery.Variables.Count;
            result.TypedVariableCount = result.VariableRecovery.Variables.Count(v => v.Type != null);
            result.StackVariableCount = result.VariableRecovery.Variables.Count(v => v.Location == VariableLocation.Stack);
            result.RegisterVariableCount = result.VariableRecovery.Variables.Count(v => v.Location == VariableLocation.Register);
            result.GlobalVariableCount = result.VariableRecovery.Variables.Count(v => v.Location == VariableLocation.Global);

            // Calculate type coverage
            result.TypeCoveragePercentage = result.VariableCount > 0 
                ? (double)result.TypedVariableCount / result.VariableCount * 100 
                : 0;

            _logger.LogInformation("Variable recovery: {Variables} variables, {Typed} typed ({Coverage:F1}% coverage)",
                result.VariableCount, result.TypedVariableCount, result.TypeCoveragePercentage);
        }
        else
        {
            result.Error = "Variable recovery failed";
            _logger.LogError("Variable recovery failed");
        }

        return result;
    }

    /// <summary>
    /// Test decompilation quality and performance
    /// </summary>
    private async Task<DecompilationTestResult> TestDecompilationAsync(CFGFast? cfg, VariableRecovery? varRecovery)
    {
        var result = new DecompilationTestResult();

        if (cfg == null || varRecovery == null)
        {
            result.Error = "Missing prerequisites for decompilation";
            return result;
        }

        var decompiledFunctions = new List<DecompiledFunction>();

        foreach (var function in cfg.Functions.Values.Take(3)) // Test first 3 functions
        {
            var decompResult = await _profiler.ProfileAsync($"Decompile_Function_{function.Address:X}", async () =>
            {
                var decompiler = new Decompiler(cfg, varRecovery, _serviceProvider);
                return await Task.Run(() => decompiler.DecompileFunction(function));
            });

            var decompiledFunc = decompResult.Result as DecompiledFunction;
            if (decompiledFunc != null)
            {
                decompiledFunctions.Add(decompiledFunc);
                
                // Analyze decompilation quality
                var quality = AnalyzeDecompilationQuality(decompiledFunc);
                result.QualityMetrics.Add(function.Address, quality);
            }
        }

        result.DecompiledFunctions = decompiledFunctions;
        result.Success = decompiledFunctions.Any();

        if (result.Success)
        {
            result.AverageQualityScore = result.QualityMetrics.Values.Average(q => q.OverallScore);
            result.TotalLinesGenerated = decompiledFunctions.Sum(f => f.SourceCode.Split('\n').Length);

            _logger.LogInformation("Decompilation completed: {Functions} functions, {Lines} lines, avg quality {Quality:F2}",
                decompiledFunctions.Count, result.TotalLinesGenerated, result.AverageQualityScore);
        }
        else
        {
            result.Error = "No functions successfully decompiled";
            _logger.LogError("Decompilation failed - no functions processed");
        }

        return result;
    }

    /// <summary>
    /// Test performance characteristics
    /// </summary>
    private async Task<PerformanceAnalysisTestResult> TestPerformanceAnalysisAsync(LoadedBinary? binary)
    {
        var result = new PerformanceAnalysisTestResult();

        if (binary == null)
        {
            result.Error = "No binary available for performance analysis";
            return result;
        }

        // Run performance benchmark
        var benchmarkSuite = _serviceProvider.GetRequiredService<PerformanceBenchmarkSuite>();
        var benchmarkConfig = new BenchmarkConfiguration
        {
            IterationsPerTest = 3,
            TestBinaryCount = 1
        };

        var benchmarkResult = await benchmarkSuite.RunFullBenchmarkAsync(benchmarkConfig);
        result.BenchmarkResult = benchmarkResult;
        result.Success = benchmarkResult.Error == null;

        if (result.Success)
        {
            // Extract key performance metrics
            if (benchmarkResult.CFGBenchmark?.Summary != null)
            {
                result.CFGGenerationTimeMs = benchmarkResult.CFGBenchmark.Summary.AverageTimeMs;
            }

            if (benchmarkResult.VariableRecoveryBenchmark?.Summary != null)
            {
                result.VariableRecoveryTimeMs = benchmarkResult.VariableRecoveryBenchmark.Summary.AverageTimeMs;
            }

            if (benchmarkResult.DecompilationBenchmark?.Summary != null)
            {
                result.DecompilationTimeMs = benchmarkResult.DecompilationBenchmark.Summary.AverageTimeMs;
            }

            result.TotalAnalysisTimeMs = result.CFGGenerationTimeMs + result.VariableRecoveryTimeMs + result.DecompilationTimeMs;

            // Calculate performance rating
            result.PerformanceRating = CalculatePerformanceRating(result);

            _logger.LogInformation("Performance analysis: CFG {CFG}ms, Variables {Vars}ms, Decompilation {Decomp}ms, Rating: {Rating}",
                result.CFGGenerationTimeMs, result.VariableRecoveryTimeMs, result.DecompilationTimeMs, result.PerformanceRating);
        }
        else
        {
            result.Error = benchmarkResult.Error ?? "Performance benchmark failed";
            _logger.LogError("Performance analysis failed: {Error}", result.Error);
        }

        return result;
    }

    /// <summary>
    /// Test API compatibility with Python angr
    /// </summary>
    private async Task<CompatibilityValidationTestResult> TestAPICompatibilityAsync(string binaryPath)
    {
        var result = new CompatibilityValidationTestResult();

        try
        {
            // Test compatibility layer
            using var angrProject = SharpAngr.Compatibility.AngrProject.Load(binaryPath);
            
            result.ProjectLoadSuccess = angrProject != null;
            result.AnalysesNamespaceAvailable = angrProject.Analyses != null;
            result.FactoryNamespaceAvailable = angrProject.Factory != null;

            if (angrProject?.Analyses != null)
            {
                // Test CFG analysis through compatibility API
                var cfg = angrProject.Analyses.CFGFast();
                result.CFGCompatibilitySuccess = cfg != null;

                // Test variable recovery through compatibility API
                var varRecovery = angrProject.Analyses.VariableRecovery();
                result.VariableRecoveryCompatibilitySuccess = varRecovery != null;
            }

            result.Success = result.ProjectLoadSuccess && 
                           result.AnalysesNamespaceAvailable && 
                           result.FactoryNamespaceAvailable &&
                           result.CFGCompatibilitySuccess;

            _logger.LogInformation("API compatibility test: Project {Project}, Analyses {Analyses}, CFG {CFG}",
                result.ProjectLoadSuccess, result.AnalysesNamespaceAvailable, result.CFGCompatibilitySuccess);
        }
        catch (Exception ex)
        {
            result.Error = ex.Message;
            result.Success = false;
            _logger.LogError(ex, "API compatibility test failed");
        }

        return result;
    }

    /// <summary>
    /// Test overall quality assessment
    /// </summary>
    private async Task<QualityAssessmentTestResult> TestQualityAssessmentAsync(IntegrationTestResult integrationResult)
    {
        var result = new QualityAssessmentTestResult();

        // Run validation framework
        var validationConfig = new ValidationConfiguration();
        var validationResult = await _validator.RunFullValidationAsync(validationConfig);
        
        result.ValidationResult = validationResult;
        result.Success = validationResult.Success;

        if (result.Success)
        {
            // Calculate overall quality metrics
            result.OverallQualityScore = CalculateOverallQualityScore(integrationResult, validationResult);
            result.ReliabilityScore = CalculateReliabilityScore(integrationResult);
            result.PerformanceScore = CalculatePerformanceScore(integrationResult);
            result.CompatibilityScore = CalculateCompatibilityScore(integrationResult);

            _logger.LogInformation("Quality assessment: Overall {Overall:F2}, Reliability {Reliability:F2}, Performance {Performance:F2}, Compatibility {Compatibility:F2}",
                result.OverallQualityScore, result.ReliabilityScore, result.PerformanceScore, result.CompatibilityScore);
        }
        else
        {
            result.Error = "Validation failed";
            _logger.LogError("Quality assessment failed - validation errors detected");
        }

        return result;
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // Configure logging
        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        // Register SharpAngr services
        services.AddSingleton<BinaryLoader>();
        services.AddSingleton<PerformanceProfiler>();
        services.AddSingleton<PerformanceBenchmarkSuite>();
        services.AddSingleton<ValidationFramework>();

        // Add other required services
        // This would include all the SharpAngr component registrations
    }

    private bool ValidateArchitectureConsistency(IArchitecture architecture)
    {
        // Validate architecture properties are consistent
        return !string.IsNullOrEmpty(architecture.Name) &&
               architecture.Bits > 0 &&
               !string.IsNullOrEmpty(architecture.ProgramCounterName) &&
               !string.IsNullOrEmpty(architecture.StackPointerName) &&
               architecture.RegisterNames.Any();
    }

    private CFGStructuralValidation ValidateCFGStructure(CFGFast cfg)
    {
        var validation = new CFGStructuralValidation();

        foreach (var function in cfg.Functions.Values)
        {
            // Check for disconnected basic blocks
            var reachableBlocks = new HashSet<BasicBlock>();
            var queue = new Queue<BasicBlock>();
            
            if (function.BasicBlocks.Any())
            {
                queue.Enqueue(function.BasicBlocks.First());
                
                while (queue.Count > 0)
                {
                    var block = queue.Dequeue();
                    if (reachableBlocks.Add(block))
                    {
                        foreach (var successor in block.Successors)
                        {
                            queue.Enqueue(successor);
                        }
                    }
                }
            }

            validation.ConnectedComponentCount += reachableBlocks.Count;
            validation.DisconnectedBlockCount += function.BasicBlocks.Count - reachableBlocks.Count;
        }

        validation.IsStructurallyValid = validation.DisconnectedBlockCount == 0;
        return validation;
    }

    private DecompilationQuality AnalyzeDecompilationQuality(DecompiledFunction function)
    {
        var quality = new DecompilationQuality();
        
        if (!string.IsNullOrEmpty(function.SourceCode))
        {
            var lines = function.SourceCode.Split('\n');
            quality.LineCount = lines.Length;
            
            // Simple quality heuristics
            quality.HasControlFlow = function.SourceCode.Contains("if") || function.SourceCode.Contains("while") || function.SourceCode.Contains("for");
            quality.HasVariableDeclarations = function.SourceCode.Contains("int ") || function.SourceCode.Contains("void ") || function.SourceCode.Contains("char ");
            quality.HasFunctionStructure = function.SourceCode.Contains("{") && function.SourceCode.Contains("}");
            
            // Calculate overall score
            quality.OverallScore = 0;
            if (quality.HasControlFlow) quality.OverallScore += 25;
            if (quality.HasVariableDeclarations) quality.OverallScore += 25;
            if (quality.HasFunctionStructure) quality.OverallScore += 25;
            if (quality.LineCount > 5) quality.OverallScore += 25;
        }

        return quality;
    }

    private string CalculatePerformanceRating(PerformanceAnalysisTestResult result)
    {
        var totalTime = result.TotalAnalysisTimeMs;
        
        return totalTime switch
        {
            < 1000 => "Excellent",
            < 5000 => "Good",
            < 10000 => "Average",
            < 30000 => "Below Average",
            _ => "Poor"
        };
    }

    private double CalculateOverallQualityScore(IntegrationTestResult integrationResult, ValidationSuiteResult validationResult)
    {
        double score = 0;
        int components = 0;

        if (integrationResult.BinaryLoadingResult?.Success == true) { score += 100; components++; }
        if (integrationResult.CFGAnalysisResult?.Success == true) { score += 100; components++; }
        if (integrationResult.VariableRecoveryResult?.Success == true) { score += 100; components++; }
        if (integrationResult.DecompilationResult?.Success == true) { score += 100; components++; }
        if (integrationResult.CompatibilityValidationResult?.Success == true) { score += 100; components++; }
        if (validationResult.Success) { score += 100; components++; }

        return components > 0 ? score / components : 0;
    }

    private double CalculateReliabilityScore(IntegrationTestResult result)
    {
        var successCount = 0;
        var totalCount = 0;

        var results = new bool?[]
        {
            result.BinaryLoadingResult?.Success,
            result.ArchitectureDetectionResult?.Success,
            result.CFGAnalysisResult?.Success,
            result.VariableRecoveryResult?.Success,
            result.DecompilationResult?.Success,
            result.PerformanceAnalysisResult?.Success,
            result.CompatibilityValidationResult?.Success
        };

        foreach (var success in results)
        {
            if (success.HasValue)
            {
                totalCount++;
                if (success.Value) successCount++;
            }
        }

        return totalCount > 0 ? (double)successCount / totalCount * 100 : 0;
    }

    private double CalculatePerformanceScore(IntegrationTestResult result)
    {
        if (result.PerformanceAnalysisResult?.PerformanceRating == null) return 0;

        return result.PerformanceAnalysisResult.PerformanceRating switch
        {
            "Excellent" => 100,
            "Good" => 80,
            "Average" => 60,
            "Below Average" => 40,
            "Poor" => 20,
            _ => 0
        };
    }

    private double CalculateCompatibilityScore(IntegrationTestResult result)
    {
        if (result.CompatibilityValidationResult == null) return 0;

        var score = 0;
        if (result.CompatibilityValidationResult.ProjectLoadSuccess) score += 25;
        if (result.CompatibilityValidationResult.AnalysesNamespaceAvailable) score += 25;
        if (result.CompatibilityValidationResult.CFGCompatibilitySuccess) score += 25;
        if (result.CompatibilityValidationResult.VariableRecoveryCompatibilitySuccess) score += 25;

        return score;
    }

    private bool CalculateOverallSuccess(IntegrationTestResult result)
    {
        return result.BinaryLoadingResult?.Success == true &&
               result.CFGAnalysisResult?.Success == true &&
               result.VariableRecoveryResult?.Success == true &&
               result.CompatibilityValidationResult?.Success == true;
    }
}

// Result classes for integration test components
public class IntegrationTestResult
{
    public string BinaryPath { get; set; } = "";
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public TimeSpan Duration { get; set; }
    public bool Success { get; set; }
    public string? Error { get; set; }

    public BinaryLoadingTestResult? BinaryLoadingResult { get; set; }
    public ArchitectureDetectionTestResult? ArchitectureDetectionResult { get; set; }
    public CFGAnalysisTestResult? CFGAnalysisResult { get; set; }
    public VariableRecoveryTestResult? VariableRecoveryResult { get; set; }
    public DecompilationTestResult? DecompilationResult { get; set; }
    public PerformanceAnalysisTestResult? PerformanceAnalysisResult { get; set; }
    public CompatibilityValidationTestResult? CompatibilityValidationResult { get; set; }
    public QualityAssessmentTestResult? QualityAssessmentResult { get; set; }
}

public class BinaryLoadingTestResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public PerformanceResult? LoadingPerformance { get; set; }
    public LoadedBinary? LoadedBinary { get; set; }
    public long FileSize { get; set; }
    public string DetectedFormat { get; set; } = "";
    public string ArchitectureName { get; set; } = "";
    public int MemoryRegionCount { get; set; }
    public int SymbolCount { get; set; }
    public int ImportCount { get; set; }
    public int ExportCount { get; set; }
}

public class ArchitectureDetectionTestResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public string DetectedArchitecture { get; set; } = "";
    public int BitSize { get; set; }
    public string Endianness { get; set; } = "";
    public int RegisterCount { get; set; }
}

public class CFGAnalysisTestResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public PerformanceResult? GenerationPerformance { get; set; }
    public CFGFast? CFG { get; set; }
    public int FunctionCount { get; set; }
    public int BasicBlockCount { get; set; }
    public int EdgeCount { get; set; }
    public CFGStructuralValidation? StructuralValidation { get; set; }
}

public class VariableRecoveryTestResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public PerformanceResult? RecoveryPerformance { get; set; }
    public VariableRecovery? VariableRecovery { get; set; }
    public int VariableCount { get; set; }
    public int TypedVariableCount { get; set; }
    public int StackVariableCount { get; set; }
    public int RegisterVariableCount { get; set; }
    public int GlobalVariableCount { get; set; }
    public double TypeCoveragePercentage { get; set; }
}

public class DecompilationTestResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public List<DecompiledFunction> DecompiledFunctions { get; set; } = new();
    public Dictionary<ulong, DecompilationQuality> QualityMetrics { get; set; } = new();
    public double AverageQualityScore { get; set; }
    public int TotalLinesGenerated { get; set; }
}

public class PerformanceAnalysisTestResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public BenchmarkSuiteResult? BenchmarkResult { get; set; }
    public double CFGGenerationTimeMs { get; set; }
    public double VariableRecoveryTimeMs { get; set; }
    public double DecompilationTimeMs { get; set; }
    public double TotalAnalysisTimeMs { get; set; }
    public string PerformanceRating { get; set; } = "";
}

public class CompatibilityValidationTestResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public bool ProjectLoadSuccess { get; set; }
    public bool AnalysesNamespaceAvailable { get; set; }
    public bool FactoryNamespaceAvailable { get; set; }
    public bool CFGCompatibilitySuccess { get; set; }
    public bool VariableRecoveryCompatibilitySuccess { get; set; }
}

public class QualityAssessmentTestResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public ValidationSuiteResult? ValidationResult { get; set; }
    public double OverallQualityScore { get; set; }
    public double ReliabilityScore { get; set; }
    public double PerformanceScore { get; set; }
    public double CompatibilityScore { get; set; }
}

public class CFGStructuralValidation
{
    public bool IsStructurallyValid { get; set; }
    public int ConnectedComponentCount { get; set; }
    public int DisconnectedBlockCount { get; set; }
}

public class DecompilationQuality
{
    public int LineCount { get; set; }
    public bool HasControlFlow { get; set; }
    public bool HasVariableDeclarations { get; set; }
    public bool HasFunctionStructure { get; set; }
    public double OverallScore { get; set; }
}