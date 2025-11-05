using System.Runtime.Serialization;

namespace SharpAngr.Core.Exceptions;

/// <summary>
/// Base exception for all SharpAngr-related errors
/// </summary>
[Serializable]
public abstract class SharpAngrException : Exception
{
    public string? ErrorCode { get; protected set; }
    public string? Component { get; protected set; }
    public Dictionary<string, object> Context { get; }

    protected SharpAngrException(string message, string? errorCode = null, string? component = null) 
        : base(message)
    {
        ErrorCode = errorCode;
        Component = component;
        Context = new Dictionary<string, object>();
    }

    protected SharpAngrException(string message, Exception innerException, string? errorCode = null, string? component = null) 
        : base(message, innerException)
    {
        ErrorCode = errorCode;
        Component = component;
        Context = new Dictionary<string, object>();
    }

    protected SharpAngrException(SerializationInfo info, StreamingContext context) : base(info, context)
    {
        ErrorCode = info.GetString(nameof(ErrorCode));
        Component = info.GetString(nameof(Component));
        Context = (Dictionary<string, object>)(info.GetValue(nameof(Context), typeof(Dictionary<string, object>)) ?? new Dictionary<string, object>());
    }

    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
        info.AddValue(nameof(ErrorCode), ErrorCode);
        info.AddValue(nameof(Component), Component);
        info.AddValue(nameof(Context), Context);
    }

    public SharpAngrException WithContext(string key, object value)
    {
        Context[key] = value;
        return this;
    }
}

/// <summary>
/// Exception thrown when binary loading fails
/// </summary>
[Serializable]
public class BinaryLoadException : SharpAngrException
{
    public string? FilePath { get; }

    public BinaryLoadException(string message, string? filePath = null) 
        : base(message, "BINARY_LOAD_ERROR", "BinaryLoader")
    {
        FilePath = filePath;
    }

    public BinaryLoadException(string message, Exception innerException, string? filePath = null) 
        : base(message, innerException, "BINARY_LOAD_ERROR", "BinaryLoader")
    {
        FilePath = filePath;
    }

    protected BinaryLoadException(SerializationInfo info, StreamingContext context) : base(info, context)
    {
        FilePath = info.GetString(nameof(FilePath));
    }

    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
        info.AddValue(nameof(FilePath), FilePath);
    }
}

/// <summary>
/// Exception thrown when unsupported file format is encountered
/// </summary>
[Serializable]
public class UnsupportedFileFormatException : BinaryLoadException
{
    public string? DetectedFormat { get; }

    public UnsupportedFileFormatException(string message, string? filePath = null, string? detectedFormat = null) 
        : base(message, filePath)
    {
        ErrorCode = "UNSUPPORTED_FORMAT";
        DetectedFormat = detectedFormat;
    }

    public UnsupportedFileFormatException(string message, Exception innerException, string? filePath = null, string? detectedFormat = null) 
        : base(message, innerException, filePath)
    {
        ErrorCode = "UNSUPPORTED_FORMAT";
        DetectedFormat = detectedFormat;
    }

    protected UnsupportedFileFormatException(SerializationInfo info, StreamingContext context) : base(info, context)
    {
        DetectedFormat = info.GetString(nameof(DetectedFormat));
    }

    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
        info.AddValue(nameof(DetectedFormat), DetectedFormat);
    }
}

/// <summary>
/// Exception thrown during symbolic execution
/// </summary>
[Serializable]
public class SymbolicExecutionException : SharpAngrException
{
    public ulong? Address { get; }
    public string? InstructionContext { get; }

    public SymbolicExecutionException(string message, ulong? address = null, string? instructionContext = null) 
        : base(message, "SYMBOLIC_EXECUTION_ERROR", "SymbolicExecutionManager")
    {
        Address = address;
        InstructionContext = instructionContext;
    }

    public SymbolicExecutionException(string message, Exception innerException, ulong? address = null, string? instructionContext = null) 
        : base(message, innerException, "SYMBOLIC_EXECUTION_ERROR", "SymbolicExecutionManager")
    {
        Address = address;
        InstructionContext = instructionContext;
    }

    protected SymbolicExecutionException(SerializationInfo info, StreamingContext context) : base(info, context)
    {
        Address = (ulong?)info.GetValue(nameof(Address), typeof(ulong?));
        InstructionContext = info.GetString(nameof(InstructionContext));
    }

    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
        info.AddValue(nameof(Address), Address);
        info.AddValue(nameof(InstructionContext), InstructionContext);
    }
}

/// <summary>
/// Exception thrown during analysis operations
/// </summary>
[Serializable]
public class AnalysisException : SharpAngrException
{
    public string? AnalysisType { get; }
    public string? TargetFunction { get; }

    public AnalysisException(string message, string? analysisType = null, string? targetFunction = null) 
        : base(message, "ANALYSIS_ERROR", "AnalysisManager")
    {
        AnalysisType = analysisType;
        TargetFunction = targetFunction;
    }

    public AnalysisException(string message, Exception innerException, string? analysisType = null, string? targetFunction = null) 
        : base(message, innerException, "ANALYSIS_ERROR", "AnalysisManager")
    {
        AnalysisType = analysisType;
        TargetFunction = targetFunction;
    }

    protected AnalysisException(SerializationInfo info, StreamingContext context) : base(info, context)
    {
        AnalysisType = info.GetString(nameof(AnalysisType));
        TargetFunction = info.GetString(nameof(TargetFunction));
    }

    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
        info.AddValue(nameof(AnalysisType), AnalysisType);
        info.AddValue(nameof(TargetFunction), TargetFunction);
    }
}

/// <summary>
/// Exception thrown during constraint solving
/// </summary>
[Serializable]
public class ConstraintSolverException : SharpAngrException
{
    public int ConstraintCount { get; }
    public TimeSpan SolverTimeout { get; }

    public ConstraintSolverException(string message, int constraintCount = 0, TimeSpan solverTimeout = default) 
        : base(message, "CONSTRAINT_SOLVER_ERROR", "ConstraintSolver")
    {
        ConstraintCount = constraintCount;
        SolverTimeout = solverTimeout;
    }

    public ConstraintSolverException(string message, Exception innerException, int constraintCount = 0, TimeSpan solverTimeout = default) 
        : base(message, innerException, "CONSTRAINT_SOLVER_ERROR", "ConstraintSolver")
    {
        ConstraintCount = constraintCount;
        SolverTimeout = solverTimeout;
    }

    protected ConstraintSolverException(SerializationInfo info, StreamingContext context) : base(info, context)
    {
        ConstraintCount = info.GetInt32(nameof(ConstraintCount));
        SolverTimeout = (TimeSpan)(info.GetValue(nameof(SolverTimeout), typeof(TimeSpan)) ?? TimeSpan.Zero);
    }

    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
        info.AddValue(nameof(ConstraintCount), ConstraintCount);
        info.AddValue(nameof(SolverTimeout), SolverTimeout);
    }
}

/// <summary>
/// Exception thrown during memory operations
/// </summary>
[Serializable]
public class MemoryException : SharpAngrException
{
    public ulong? Address { get; }
    public int? Size { get; }
    public string? Operation { get; }

    public MemoryException(string message, ulong? address = null, int? size = null, string? operation = null) 
        : base(message, "MEMORY_ERROR", "SymbolicMemory")
    {
        Address = address;
        Size = size;
        Operation = operation;
    }

    public MemoryException(string message, Exception innerException, ulong? address = null, int? size = null, string? operation = null) 
        : base(message, innerException, "MEMORY_ERROR", "SymbolicMemory")
    {
        Address = address;
        Size = size;
        Operation = operation;
    }

    protected MemoryException(SerializationInfo info, StreamingContext context) : base(info, context)
    {
        Address = (ulong?)info.GetValue(nameof(Address), typeof(ulong?));
        Size = (int?)info.GetValue(nameof(Size), typeof(int?));
        Operation = info.GetString(nameof(Operation));
    }

    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
        info.AddValue(nameof(Address), Address);
        info.AddValue(nameof(Size), Size);
        info.AddValue(nameof(Operation), Operation);
    }
}