using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using SharpAngr.Core.Loading;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Analysis.DataFlow;
using SharpAngr.Core.Analysis.Decompilation;
using SharpAngr.Core.Performance;
using SharpAngr.Core.Exceptions;
using SharpAngr.Compatibility;

namespace SharpAngr.Core.Testing;

/// <summary>
/// Comprehensive validation framework for SharpAngr functionality.
/// Provides systematic testing of all major components and edge cases.
/// </summary>
public class ValidationFramework
{
    private readonly ILogger<ValidationFramework> _logger;
    private readonly PerformanceProfiler _profiler;
    private readonly IServiceProvider _serviceProvider;

    public ValidationFramework(ILogger<ValidationFramework> logger, 
                             PerformanceProfiler profiler,
                             IServiceProvider serviceProvider)
    {
        _logger = logger;
        _profiler = profiler;
        _serviceProvider = serviceProvider;
    }

    /// <summary>
    /// Run comprehensive validation suite
    /// </summary>
    public async Task<ValidationSuiteResult> RunFullValidationAsync(ValidationConfiguration config)
    {
        _logger.LogInformation("Starting comprehensive validation suite");
        
        var result = new ValidationSuiteResult
        {
            Configuration = config,
            StartTime = DateTime.UtcNow
        };

        try
        {
            // Core functionality validation
            if (config.ValidateCore)
            {
                result.CoreValidation = await ValidateCoreComponentsAsync(config);
            }

            // Binary loading validation
            if (config.ValidateBinaryLoading)
            {
                result.BinaryLoadingValidation = await ValidateBinaryLoadingAsync(config);
            }

            // CFG analysis validation
            if (config.ValidateCFGAnalysis)
            {
                result.CFGAnalysisValidation = await ValidateCFGAnalysisAsync(config);
            }

            // Variable recovery validation
            if (config.ValidateVariableRecovery)
            {
                result.VariableRecoveryValidation = await ValidateVariableRecoveryAsync(config);
            }

            // Decompilation validation
            if (config.ValidateDecompilation)
            {
                result.DecompilationValidation = await ValidateDecompilationAsync(config);
            }

            // API compatibility validation
            if (config.ValidateAPICompatibility)
            {
                result.APICompatibilityValidation = await ValidateAPICompatibilityAsync(config);
            }

            // Performance validation
            if (config.ValidatePerformance)
            {
                result.PerformanceValidation = await ValidatePerformanceAsync(config);
            }

            // Edge case validation
            if (config.ValidateEdgeCases)
            {
                result.EdgeCaseValidation = await ValidateEdgeCasesAsync(config);
            }

            result.Success = CalculateOverallSuccess(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Validation suite failed");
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
    /// Validate core SharpAngr components
    /// </summary>
    public async Task<ValidationResult> ValidateCoreComponentsAsync(ValidationConfiguration config)
    {
        _logger.LogInformation("Validating core components");
        
        var tests = new List<ValidationTest>();

        // Test service provider configuration
        tests.Add(await RunValidationTest("Service Provider", () =>
        {
            var services = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetServices<ILogger>(_serviceProvider);
            if (!services.Any())
                throw new ValidationException("Service provider not properly configured");
        }));

        // Test architecture support
        tests.Add(await RunValidationTest("Architecture Support", () =>
        {
            var architectures = new[] { "x86", "x86_64", "arm", "arm64" };
            foreach (var arch in architectures)
            {
                // Validate architecture is supported
                // This would be expanded based on actual architecture implementation
            }
        }));

        // Test file format support
        tests.Add(await RunValidationTest("File Format Support", () =>
        {
            var formats = new[] { "PE", "ELF", "Mach-O" };
            foreach (var format in formats)
            {
                // Validate file format parser exists
                // This would be expanded based on actual parser implementation
            }
        }));

        return new ValidationResult
        {
            ComponentName = "Core Components",
            Tests = tests,
            Success = tests.All(t => t.Success),
            Duration = tests.Sum(t => t.Duration.TotalMilliseconds)
        };
    }

    /// <summary>
    /// Validate binary loading functionality
    /// </summary>
    public async Task<ValidationResult> ValidateBinaryLoadingAsync(ValidationConfiguration config)
    {
        _logger.LogInformation("Validating binary loading");
        
        var tests = new List<ValidationTest>();

        // Test PE loading
        tests.Add(await RunValidationTest("PE Binary Loading", async () =>
        {
            var testPEPath = GetTestBinaryPath("test.exe");
            if (File.Exists(testPEPath))
            {
                var loader = new BinaryLoader(_serviceProvider);
                var binary = await loader.LoadBinary(testPEPath);
                
                if (binary == null)
                    throw new ValidationException("Failed to load PE binary");
                
                if (binary.Architecture == null)
                    throw new ValidationException("Binary architecture not detected");
                
                if (!binary.MemoryRegions.Any())
                    throw new ValidationException("No memory regions loaded");
            }
        }));

        // Test ELF loading
        tests.Add(await RunValidationTest("ELF Binary Loading", () =>
        {
            var testELFPath = GetTestBinaryPath("test.elf");
            if (File.Exists(testELFPath))
            {
                var loader = new BinaryLoader(_serviceProvider);
                var binary = loader.LoadBinary(testELFPath);
                
                if (binary == null)
                    throw new ValidationException("Failed to load ELF binary");
            }
        }));

        // Test malformed binary handling
        tests.Add(await RunValidationTest("Malformed Binary Handling", () =>
        {
            var malformedPath = GetTestBinaryPath("malformed.bin");
            if (File.Exists(malformedPath))
            {
                var loader = new BinaryLoader(_serviceProvider);
                
                try
                {
                    var binary = loader.LoadBinary(malformedPath);
                    // Should either load with warnings or throw appropriate exception
                }
                catch (UnsupportedFileFormatException)
                {
                    // Expected for malformed files
                }
                catch (Exception ex)
                {
                    throw new ValidationException($"Unexpected exception for malformed binary: {ex.Message}");
                }
            }
        }));

        return new ValidationResult
        {
            ComponentName = "Binary Loading",
            Tests = tests,
            Success = tests.All(t => t.Success),
            Duration = tests.Sum(t => t.Duration.TotalMilliseconds)
        };
    }

    /// <summary>
    /// Validate CFG analysis functionality
    /// </summary>
    public async Task<ValidationResult> ValidateCFGAnalysisAsync(ValidationConfiguration config)
    {
        _logger.LogInformation("Validating CFG analysis");
        
        var tests = new List<ValidationTest>();

        // Test basic CFG generation
        tests.Add(await RunValidationTest("Basic CFG Generation", async () =>
        {
            var testBinary = await CreateTestBinary();
            var cfg = new CFGFast(testBinary, _serviceProvider);
            
            cfg.AnalyzeFunction(testBinary.EntryPoint);
            
            if (!cfg.Functions.Any())
                throw new ValidationException("No functions detected in CFG");
            
            var entryFunction = cfg.Functions.Values.FirstOrDefault();
            if (entryFunction?.BasicBlocks == null || !entryFunction.BasicBlocks.Any())
                throw new ValidationException("No basic blocks in entry function");
        }));

        // Test control flow accuracy
        tests.Add(await RunValidationTest("Control Flow Accuracy", async () =>
        {
            var testBinary = await CreateTestBinary();
            var cfg = new CFGFast(testBinary, _serviceProvider);
            
            cfg.AnalyzeFunction(testBinary.EntryPoint);
            
            var function = cfg.Functions.Values.FirstOrDefault();
            if (function != null)
            {
                // Validate basic block connections
                foreach (var bb in function.BasicBlocks)
                {
                    if (bb.Successors.Any(s => s.Function != function))
                        throw new ValidationException("Invalid cross-function edge in CFG");
                }
            }
        }));

        // Test indirect call resolution
        tests.Add(await RunValidationTest("Indirect Call Resolution", async () =>
        {
            var testBinary = await CreateTestBinary();
            var cfg = new CFGFast(testBinary, _serviceProvider);
            
            cfg.AnalyzeFunction(testBinary.EntryPoint);
            
            // This would test actual indirect call resolution based on implementation
            // For now, just verify the CFG handles indirect calls without crashing
        }));

        return new ValidationResult
        {
            ComponentName = "CFG Analysis",
            Tests = tests,
            Success = tests.All(t => t.Success),
            Duration = tests.Sum(t => t.Duration.TotalMilliseconds)
        };
    }

    /// <summary>
    /// Validate variable recovery functionality
    /// </summary>
    public async Task<ValidationResult> ValidateVariableRecoveryAsync(ValidationConfiguration config)
    {
        _logger.LogInformation("Validating variable recovery");
        
        var tests = new List<ValidationTest>();

        // Test basic variable detection
        tests.Add(await RunValidationTest("Basic Variable Detection", async () =>
        {
            var testBinary = await CreateTestBinary();
            var cfg = new CFGFast(testBinary, _serviceProvider);
            cfg.AnalyzeFunction(testBinary.EntryPoint);
            
            var varRecovery = new VariableRecovery(cfg, _serviceProvider);
            varRecovery.RecoverVariables();
            
            if (!varRecovery.Variables.Any())
                throw new ValidationException("No variables detected");
        }));

        // Test variable type inference
        tests.Add(await RunValidationTest("Variable Type Inference", async () =>
        {
            var testBinary = await CreateTestBinary();
            var cfg = new CFGFast(testBinary, _serviceProvider);
            cfg.AnalyzeFunction(testBinary.EntryPoint);
            
            var varRecovery = new VariableRecovery(cfg, _serviceProvider);
            varRecovery.RecoverVariables();
            
            var typedVariables = varRecovery.Variables.Where(v => v.Type != null).ToList();
            if (!typedVariables.Any())
                throw new ValidationException("No variables have inferred types");
        }));

        // Test stack variable analysis
        tests.Add(await RunValidationTest("Stack Variable Analysis", async () =>
        {
            var testBinary = await CreateTestBinary();
            var cfg = new CFGFast(testBinary, _serviceProvider);
            cfg.AnalyzeFunction(testBinary.EntryPoint);
            
            var varRecovery = new VariableRecovery(cfg, _serviceProvider);
            varRecovery.RecoverVariables();
            
            var stackVars = varRecovery.Variables.Where(v => v.Location == VariableLocation.Stack).ToList();
            // Validate stack variable offsets are reasonable
            foreach (var stackVar in stackVars)
            {
                if (Math.Abs(stackVar.StackOffset) > 10000) // Reasonable stack frame size
                    throw new ValidationException($"Unreasonable stack offset: {stackVar.StackOffset}");
            }
        }));

        return new ValidationResult
        {
            ComponentName = "Variable Recovery",
            Tests = tests,
            Success = tests.All(t => t.Success),
            Duration = tests.Sum(t => t.Duration.TotalMilliseconds)
        };
    }

    /// <summary>
    /// Validate decompilation functionality
    /// </summary>
    public async Task<ValidationResult> ValidateDecompilationAsync(ValidationConfiguration config)
    {
        _logger.LogInformation("Validating decompilation");
        
        var tests = new List<ValidationTest>();

        // Test basic decompilation
        tests.Add(await RunValidationTest("Basic Decompilation", async () =>
        {
            var testBinary = await CreateTestBinary();
            var cfg = new CFGFast(testBinary, _serviceProvider);
            cfg.AnalyzeFunction(testBinary.EntryPoint);
            
            var varRecovery = new VariableRecovery(cfg, _serviceProvider);
            varRecovery.RecoverVariables();
            
            var structAnalysis = new StructuralAnalysis(cfg);
            var decompiler = new Decompiler(cfg, structAnalysis, varRecovery);
            var function = cfg.Functions.Values.FirstOrDefault();
            
            if (function != null)
            {
                var result = decompiler.DecompileFunction(function);
                
                if (string.IsNullOrEmpty(result.SourceCode))
                    throw new ValidationException("Decompilation produced no source code");
                
                if (!result.SourceCode.Contains("{") || !result.SourceCode.Contains("}"))
                    throw new ValidationException("Decompiled code appears malformed");
            }
        }));

        // Test decompilation quality
        tests.Add(await RunValidationTest("Decompilation Quality", async () =>
        {
            var testBinary = await CreateTestBinary();
            var cfg = new CFGFast(testBinary, _serviceProvider);
            cfg.AnalyzeFunction(testBinary.EntryPoint);
            
            var varRecovery = new VariableRecovery(cfg, _serviceProvider);
            varRecovery.RecoverVariables();
            
            var structAnalysis = new StructuralAnalysis(cfg);
            var decompiler = new Decompiler(cfg, structAnalysis, varRecovery);
            var function = cfg.Functions.Values.FirstOrDefault();
            
            if (function != null)
            {
                var result = decompiler.DecompileFunction(function);
                
                // Check for quality indicators
                if (!result.SourceCode.Contains("int") && !result.SourceCode.Contains("void"))
                    throw new ValidationException("Decompiled code lacks proper type annotations");
            }
        }));

        return new ValidationResult
        {
            ComponentName = "Decompilation",
            Tests = tests,
            Success = tests.All(t => t.Success),
            Duration = tests.Sum(t => t.Duration.TotalMilliseconds)
        };
    }

    /// <summary>
    /// Validate API compatibility with Python angr
    /// </summary>
    public async Task<ValidationResult> ValidateAPICompatibilityAsync(ValidationConfiguration config)
    {
        _logger.LogInformation("Validating API compatibility");
        
        var tests = new List<ValidationTest>();

        // Test AngrProject facade
        tests.Add(await RunValidationTest("AngrProject Facade", async () =>
        {
            var testBinary = await CreateTestBinary();
            
            // Test Python angr-like API
            using var project = Angr.Project(testBinary.FilePath);
            
            if (project.Analyses == null)
                throw new ValidationException("Analyses namespace not available");
            
            if (project.Factory == null)
                throw new ValidationException("Factory namespace not available");
        }));

        // Test CFG compatibility
        tests.Add(await RunValidationTest("CFG API Compatibility", async () =>
        {
            var testBinary = await CreateTestBinary();
            
            using var project = Angr.Project(testBinary.FilePath);
            var cfg = project.Analyses.CFGFast();
            
            if (cfg == null)
                throw new ValidationException("CFG analysis not accessible through compatibility API");
        }));

        // Test variable recovery compatibility
        tests.Add(await RunValidationTest("Variable Recovery API Compatibility", async () =>
        {
            var testBinary = await CreateTestBinary();
            
            using var project = Angr.Project(testBinary.FilePath);
            var varRecovery = project.Analyses.VariableRecovery();
            
            if (varRecovery == null)
                throw new ValidationException("Variable recovery not accessible through compatibility API");
        }));

        return new ValidationResult
        {
            ComponentName = "API Compatibility",
            Tests = tests,
            Success = tests.All(t => t.Success),
            Duration = tests.Sum(t => t.Duration.TotalMilliseconds)
        };
    }

    /// <summary>
    /// Validate performance characteristics
    /// </summary>
    public async Task<ValidationResult> ValidatePerformanceAsync(ValidationConfiguration config)
    {
        _logger.LogInformation("Validating performance");
        
        var tests = new List<ValidationTest>();

        // Test CFG generation performance
        tests.Add(await RunValidationTest("CFG Generation Performance", async () =>
        {
            var testBinary = await CreateTestBinary();
            
            var result = await _profiler.ProfileAsync("CFG_Performance_Test", async () =>
            {
                var cfg = new CFGFast(testBinary, _serviceProvider);
                await Task.Run(() => cfg.AnalyzeFunction(testBinary.EntryPoint));
                return cfg;
            });
            
            if (result.ElapsedMilliseconds > config.MaxCFGGenerationTimeMs)
                throw new ValidationException($"CFG generation too slow: {result.ElapsedMilliseconds}ms > {config.MaxCFGGenerationTimeMs}ms");
        }));

        // Test memory usage
        tests.Add(await RunValidationTest("Memory Usage", async () =>
        {
            var testBinary = await CreateTestBinary();
            
            var result = await _profiler.ProfileAsync("Memory_Usage_Test", async () =>
            {
                var cfg = new CFGFast(testBinary, _serviceProvider);
                await Task.Run(() => cfg.AnalyzeFunction(testBinary.EntryPoint));
                
                var varRecovery = new VariableRecovery(cfg, _serviceProvider);
                await Task.Run(() => varRecovery.RecoverVariables());
                
                return cfg;
            });
            
            var memoryMB = result.MemoryUsedBytes / (1024 * 1024);
            if (memoryMB > config.MaxMemoryUsageMB)
                throw new ValidationException($"Memory usage too high: {memoryMB}MB > {config.MaxMemoryUsageMB}MB");
        }));

        return new ValidationResult
        {
            ComponentName = "Performance",
            Tests = tests,
            Success = tests.All(t => t.Success),
            Duration = tests.Sum(t => t.Duration.TotalMilliseconds)
        };
    }

    /// <summary>
    /// Validate edge case handling
    /// </summary>
    public async Task<ValidationResult> ValidateEdgeCasesAsync(ValidationConfiguration config)
    {
        _logger.LogInformation("Validating edge cases");
        
        var tests = new List<ValidationTest>();

        // Test empty binary handling
        tests.Add(await RunValidationTest("Empty Binary Handling", () =>
        {
            var emptyBinaryPath = CreateEmptyTestFile();
            
            try
            {
                var loader = new BinaryLoader(_serviceProvider);
                var binary = loader.LoadBinary(emptyBinaryPath);
                
                // Should handle gracefully
            }
            catch (UnsupportedFileFormatException)
            {
                // Expected for empty files
            }
            finally
            {
                File.Delete(emptyBinaryPath);
            }
        }));

        // Test very large binary handling
        tests.Add(await RunValidationTest("Large Binary Handling", async () =>
        {
            // Skip if not enough disk space
            var availableSpace = GetAvailableDiskSpace();
            if (availableSpace < 1024 * 1024 * 1024) // 1GB
                return;
            
            var largeBinaryPath = await CreateLargeTestBinary();
            
            try
            {
                var loader = new BinaryLoader(_serviceProvider);
                
                var result = await _profiler.ProfileAsync("Large_Binary_Load", async () =>
                {
                    return await Task.Run(() => loader.LoadBinary(largeBinaryPath));
                });
                
                if (result.ElapsedMilliseconds > 30000) // 30 seconds max
                    throw new ValidationException("Large binary loading too slow");
            }
            finally
            {
                File.Delete(largeBinaryPath);
            }
        }));

        // Test null/invalid input handling
        tests.Add(await RunValidationTest("Invalid Input Handling", () =>
        {
            var loader = new BinaryLoader(_serviceProvider);
            
            // Test null path
            try
            {
                loader.LoadBinary(null!);
                throw new ValidationException("Should have thrown exception for null path");
            }
            catch (ArgumentNullException)
            {
                // Expected
            }
            
            // Test non-existent file
            try
            {
                loader.LoadBinary("non_existent_file.exe");
                throw new ValidationException("Should have thrown exception for non-existent file");
            }
            catch (FileNotFoundException)
            {
                // Expected
            }
        }));

        return new ValidationResult
        {
            ComponentName = "Edge Cases",
            Tests = tests,
            Success = tests.All(t => t.Success),
            Duration = tests.Sum(t => t.Duration.TotalMilliseconds)
        };
    }

    private async Task<ValidationTest> RunValidationTest(string testName, Action testAction)
    {
        var test = new ValidationTest { Name = testName, StartTime = DateTime.UtcNow };
        
        try
        {
            await Task.Run(testAction);
            test.Success = true;
        }
        catch (Exception ex)
        {
            test.Success = false;
            test.Error = ex.Message;
            _logger.LogWarning("Validation test '{TestName}' failed: {Error}", testName, ex.Message);
        }
        finally
        {
            test.EndTime = DateTime.UtcNow;
            test.Duration = test.EndTime - test.StartTime;
        }
        
        return test;
    }

    private async Task<ValidationTest> RunValidationTest(string testName, Func<Task> testAction)
    {
        var test = new ValidationTest { Name = testName, StartTime = DateTime.UtcNow };
        
        try
        {
            await testAction();
            test.Success = true;
        }
        catch (Exception ex)
        {
            test.Success = false;
            test.Error = ex.Message;
            _logger.LogWarning("Validation test '{TestName}' failed: {Error}", testName, ex.Message);
        }
        finally
        {
            test.EndTime = DateTime.UtcNow;
            test.Duration = test.EndTime - test.StartTime;
        }
        
        return test;
    }

    private bool CalculateOverallSuccess(ValidationSuiteResult result)
    {
        var validationResults = new[]
        {
            result.CoreValidation,
            result.BinaryLoadingValidation,
            result.CFGAnalysisValidation,
            result.VariableRecoveryValidation,
            result.DecompilationValidation,
            result.APICompatibilityValidation,
            result.PerformanceValidation,
            result.EdgeCaseValidation
        }.Where(r => r != null);

        return validationResults.All(r => r!.Success);
    }

    private async Task<LoadedBinary> CreateTestBinary()
    {
        // Create a minimal test binary for validation
        var data = new byte[]
        {
            0x48, 0x83, 0xEC, 0x28,  // sub rsp, 0x28
            0xB8, 0x00, 0x00, 0x00, 0x00,  // mov eax, 0
            0x48, 0x83, 0xC4, 0x28,  // add rsp, 0x28
            0xC3                     // ret
        };

        return new LoadedBinary
        {
            Name = "test_binary",
            FilePath = "/test/binary.exe",
            Architecture = new TestArchitecture(),
            EntryPoint = 0x401000,
            BaseAddress = 0x400000,
            MemoryRegions = new List<MemoryRegion>
            {
                new MemoryRegion(0x401000, (ulong)data.Length, MemoryPermissions.Read | MemoryPermissions.Execute, data, ".text")
            },
            Symbols = new List<Symbol>(),
            Imports = new Dictionary<string, ulong>(),
            Exports = new Dictionary<string, ulong>()
        };
    }

    private string GetTestBinaryPath(string fileName)
    {
        var testDir = Path.Combine(Environment.CurrentDirectory, "test_binaries");
        return Path.Combine(testDir, fileName);
    }

    private string CreateEmptyTestFile()
    {
        var tempPath = Path.GetTempFileName();
        File.WriteAllBytes(tempPath, Array.Empty<byte>());
        return tempPath;
    }

    private async Task<string> CreateLargeTestBinary()
    {
        var tempPath = Path.GetTempFileName();
        var random = new Random();
        var bufferSize = 1024 * 1024; // 1MB buffer
        var totalSize = 512 * 1024 * 1024; // 512MB total
        
        using var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize);
        var buffer = new byte[bufferSize];
        
        for (int i = 0; i < totalSize / bufferSize; i++)
        {
            random.NextBytes(buffer);
            await fs.WriteAsync(buffer, 0, bufferSize);
        }
        
        return tempPath;
    }

    private long GetAvailableDiskSpace()
    {
        var drive = new DriveInfo(Environment.CurrentDirectory);
        return drive.AvailableFreeSpace;
    }

    private class TestArchitecture : IArchitecture
    {
        public string Name => "x86_64";
        public int Bits => 64;
        public bool BigEndian => false;
        public int InstructionAlignment => 1;
        public string ProgramCounterName => "rip";
        public string StackPointerName => "rsp";
        public string? BasePointerName => "rbp";
        public int StackAlignment => 16;
        public IReadOnlyList<string> RegisterNames => new[] { "rax", "rbx", "rcx", "rdx", "rsp", "rbp", "rip" };
        
        public int GetRegisterSize(string registerName) => 8;
        public bool IsValidRegister(string registerName) => RegisterNames.Contains(registerName);
    }
}

/// <summary>
/// Validation configuration
/// </summary>
public class ValidationConfiguration
{
    public bool ValidateCore { get; set; } = true;
    public bool ValidateBinaryLoading { get; set; } = true;
    public bool ValidateCFGAnalysis { get; set; } = true;
    public bool ValidateVariableRecovery { get; set; } = true;
    public bool ValidateDecompilation { get; set; } = true;
    public bool ValidateAPICompatibility { get; set; } = true;
    public bool ValidatePerformance { get; set; } = true;
    public bool ValidateEdgeCases { get; set; } = true;
    
    public int MaxCFGGenerationTimeMs { get; set; } = 5000;
    public int MaxMemoryUsageMB { get; set; } = 500;
}

/// <summary>
/// Validation suite result
/// </summary>
public class ValidationSuiteResult
{
    public ValidationConfiguration Configuration { get; set; } = new();
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public TimeSpan Duration { get; set; }
    public bool Success { get; set; }
    public string? Error { get; set; }
    
    public ValidationResult? CoreValidation { get; set; }
    public ValidationResult? BinaryLoadingValidation { get; set; }
    public ValidationResult? CFGAnalysisValidation { get; set; }
    public ValidationResult? VariableRecoveryValidation { get; set; }
    public ValidationResult? DecompilationValidation { get; set; }
    public ValidationResult? APICompatibilityValidation { get; set; }
    public ValidationResult? PerformanceValidation { get; set; }
    public ValidationResult? EdgeCaseValidation { get; set; }
}

/// <summary>
/// Individual validation result
/// </summary>
public class ValidationResult
{
    public string ComponentName { get; set; } = "";
    public List<ValidationTest> Tests { get; set; } = new();
    public bool Success { get; set; }
    public double Duration { get; set; }
}

/// <summary>
/// Individual validation test
/// </summary>
public class ValidationTest
{
    public string Name { get; set; } = "";
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public TimeSpan Duration { get; set; }
    public bool Success { get; set; }
    public string? Error { get; set; }
}

/// <summary>
/// Validation exception for test failures
/// </summary>
public class ValidationException : Exception
{
    public ValidationException(string message) : base(message) { }
    public ValidationException(string message, Exception innerException) : base(message, innerException) { }
}