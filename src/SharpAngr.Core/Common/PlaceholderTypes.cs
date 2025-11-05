// Global type alias to unify Function types across the codebase
global using Function = SharpAngr.Core.Analysis.ControlFlow.Function;

using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SharpAngr.Core.Analysis.ControlFlow;

// Only add types that don't already exist in the codebase

namespace SharpAngr.Core.Analysis
{
    /// <summary>
    /// Placeholder for Control Flow Graph
    /// </summary>
    public class ControlFlowGraph
    {
        public string Name { get; set; } = string.Empty;
        public List<BasicBlock> BasicBlocks { get; set; } = new();
        public ulong StartAddress { get; set; }
        public ulong EndAddress { get; set; }
        public BasicBlock? EntryBlock { get; set; }
        public List<Function> Functions { get; set; } = new();
    }

    /// <summary>
    /// Placeholder for Variable Recovery Result
    /// </summary>
    public class VariableRecoveryResult
    {
        public Dictionary<string, object> Variables { get; set; } = new();
        public bool IsComplete { get; set; }
        public DateTime AnalysisTime { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Placeholder for Decompilation Result
    /// </summary>
    public class DecompilationResult
    {
        public string SourceCode { get; set; } = string.Empty;
        public Dictionary<string, object> Metadata { get; set; } = new();
        public bool IsSuccessful { get; set; }
        public List<string> Errors { get; set; } = new();
    }

    /// <summary>
    /// Placeholder for Binary interface
    /// </summary>
    public interface IBinary
    {
        string FilePath { get; }
        byte[] Data { get; }
        Dictionary<string, object> Headers { get; }
        List<BinarySection> Sections { get; }
        IArchitecture Architecture { get; }
        ulong EntryPoint { get; }
        Dictionary<string, object> Symbols { get; }
    }

    /// <summary>
    /// Placeholder for Binary Section
    /// </summary>
    public class BinarySection
    {
        public string Name { get; set; } = string.Empty;
        public ulong Address { get; set; }
        public ulong Size { get; set; }
        public byte[] Data { get; set; } = Array.Empty<byte>();
        public Dictionary<string, object> Properties { get; set; } = new();
    }

    /// <summary>
    /// Placeholder implementation of IBinary
    /// </summary>
    public class BasicBinary : IBinary
    {
        public string FilePath { get; set; } = string.Empty;
        public byte[] Data { get; set; } = Array.Empty<byte>();
        public Dictionary<string, object> Headers { get; set; } = new();
        public List<BinarySection> Sections { get; set; } = new();
        public IArchitecture Architecture { get; set; } = new StubArchitecture();
        public ulong EntryPoint { get; set; }
        public Dictionary<string, object> Symbols { get; set; } = new();
    }

    /// <summary>
    /// Stub Architecture implementation
    /// </summary>
    public class StubArchitecture : IArchitecture
    {
        public string Name { get; set; } = "Unknown";
        public int Bits { get; set; } = 64;
        public bool BigEndian { get; set; } = false;
        public int InstructionAlignment { get; set; } = 1;
        public string ProgramCounterName { get; set; } = "pc";
        public string StackPointerName { get; set; } = "sp";
        public string? BasePointerName { get; set; } = "bp";
        public int StackAlignment { get; set; } = 8; // Default stack alignment
        public IReadOnlyList<string> RegisterNames { get; set; } = new List<string> { "pc", "sp", "bp" };
        
        public int GetRegisterSize(string registerName) => 8; // Default to 8 bytes
        public bool IsValidRegister(string registerName) => RegisterNames.Contains(registerName);
    }

    /// <summary>
    /// Validation options placeholder
    /// </summary>
    public class ValidationOptions
    {
        public bool EnableStrictMode { get; set; } = true;
        public int MaxErrors { get; set; } = 100;
        public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(5);
    }

    /// <summary>
    /// Telemetry options placeholder
    /// </summary>
    public class TelemetryOptions
    {
        public bool EnableMetrics { get; set; } = true;
        public bool EnableLogging { get; set; } = true;
        public string ServiceName { get; set; } = "SharpAngr";
    }
}

namespace SharpAngr.Core.Extensions
{
    public static partial class ServiceCollectionExtensions
    {
        public static IServiceCollection AddTelemetryManager(this IServiceCollection services)
        {
            return services;
        }

        public static IServiceCollection AddAdvancedErrorHandling(this IServiceCollection services)
        {
            return services;
        }

        public static IServiceCollection AddPerformanceMonitoring(this IServiceCollection services)
        {
            return services;
        }

        public static IServiceCollection AddAdvancedConfiguration(this IServiceCollection services)
        {
            return services;
        }
    }
}

// Global types not in a specific namespace
public enum VariableLocation
{
    Register,
    Stack,
    Memory
}

