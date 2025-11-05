using SharpAngr.Core.Symbolic;
using SharpAngr.Core.Solver;
using CSEx.Core;
using Microsoft.Extensions.Logging;

namespace SharpAngr.Core.Memory;

/// <summary>
/// Interface for managing register state in symbolic execution
/// </summary>
public interface IRegisterState
{
    /// <summary>
    /// Architecture for this register state
    /// </summary>
    ArchId Architecture { get; }
    
    /// <summary>
    /// Get the value of a register
    /// </summary>
    /// <param name="register">Register to read</param>
    /// <returns>Symbolic value of the register</returns>
    ISymbolicValue Get(RegisterDef register);
    
    /// <summary>
    /// Get the value of a register by name
    /// </summary>
    /// <param name="registerName">Name of the register</param>
    /// <returns>Symbolic value of the register</returns>
    ISymbolicValue Get(string registerName);
    
    /// <summary>
    /// Set the value of a register
    /// </summary>
    /// <param name="register">Register to write</param>
    /// <param name="value">Value to set</param>
    void Set(RegisterDef register, ISymbolicValue value);
    
    /// <summary>
    /// Set the value of a register by name
    /// </summary>
    /// <param name="registerName">Name of the register</param>
    /// <param name="value">Value to set</param>
    void Set(string registerName, ISymbolicValue value);
    
    /// <summary>
    /// Get all registers for this architecture
    /// </summary>
    /// <returns>Collection of all registers</returns>
    IEnumerable<RegisterDef> GetAllRegisters();
    
    /// <summary>
    /// Create a copy of the register state
    /// </summary>
    /// <returns>Independent copy of the register state</returns>
    IRegisterState Copy();
    
    /// <summary>
    /// Clear all register values (set to symbolic variables)
    /// </summary>
    void Clear();
    
    /// <summary>
    /// Initialize registers with default values for the architecture
    /// </summary>
    void InitializeDefaults();
    
    /// <summary>
    /// Read register value (compatibility method)
    /// </summary>
    /// <param name="register">Register definition</param>
    /// <returns>Register value</returns>
    ISymbolicValue Read(RegisterDef register);
    
    /// <summary>
    /// Read register value by name (compatibility method)
    /// </summary>
    /// <param name="registerName">Register name</param>
    /// <returns>Register value</returns>
    ISymbolicValue Read(string registerName);
    
    /// <summary>
    /// Write register value (compatibility method)
    /// </summary>
    /// <param name="register">Register definition</param>
    /// <param name="value">Value to write</param>
    void Write(RegisterDef register, ISymbolicValue value);
    
    /// <summary>
    /// Write register value by name (compatibility method)
    /// </summary>
    /// <param name="registerName">Register name</param>
    /// <param name="value">Value to write</param>
    void Write(string registerName, ISymbolicValue value);
    
    /// <summary>
    /// Read register value (CSEx compatibility method)
    /// </summary>
    /// <param name="register">CSEx register</param>
    /// <returns>Register value</returns>
    ISymbolicValue Read(CSEx.Core.Register register);
    
    /// <summary>
    /// Write register value (CSEx compatibility method)
    /// </summary>
    /// <param name="register">CSEx register</param>
    /// <param name="value">Value to write</param>
    void Write(CSEx.Core.Register register, ISymbolicValue value);
}

/// <summary>
/// Represents a CPU register definition
/// </summary>
public record RegisterDef(
    string Name,
    int Offset,
    int SizeBits,
    string? ParentRegister = null)
{
    /// <summary>
    /// Size in bytes
    /// </summary>
    public int SizeBytes => (SizeBits + 7) / 8;
    
    /// <summary>
    /// Size in bytes (compatibility property)
    /// </summary>
    public int Size => SizeBytes;
    
    /// <summary>
    /// Whether this is a sub-register of another register
    /// </summary>
    public bool IsSubRegister => ParentRegister != null;
}

/// <summary>
/// Default implementation of register state
/// </summary>
public class RegisterState : IRegisterState
{
    private readonly Dictionary<string, ISymbolicValue> _registers;
    private readonly Dictionary<string, RegisterDef> _registerDefinitions;
    private readonly IConstraintSolver _solver;
    private readonly Microsoft.Extensions.Logging.ILogger? _logger;

    public ArchId Architecture { get; }

    public RegisterState(ArchId architecture, IConstraintSolver solver, 
                        Microsoft.Extensions.Logging.ILogger? logger = null)
    {
        Architecture = architecture;
        _solver = solver;
        _logger = logger;
        _registers = new Dictionary<string, ISymbolicValue>();
        _registerDefinitions = new Dictionary<string, RegisterDef>();
        
        InitializeRegisterDefinitions();
        InitializeDefaults();
    }

    public ISymbolicValue Get(RegisterDef register)
    {
        return Get(register.Name);
    }

    public ISymbolicValue Get(string registerName)
    {
        if (_registers.TryGetValue(registerName, out var value))
        {
            return value;
        }
        
        // Create symbolic variable if register not set
        if (_registerDefinitions.TryGetValue(registerName, out var regDef))
        {
            var symbolicVar = SymbolicValueFactory.Variable($"reg_{registerName}", regDef.SizeBits);
            _registers[registerName] = symbolicVar;
            return symbolicVar;
        }
        
        throw new ArgumentException($"Unknown register: {registerName}");
    }

    public void Set(RegisterDef register, ISymbolicValue value)
    {
        Set(register.Name, value);
    }

    public void Set(string registerName, ISymbolicValue value)
    {
        if (!_registerDefinitions.ContainsKey(registerName))
        {
            throw new ArgumentException($"Unknown register: {registerName}");
        }
        
        _registers[registerName] = value;
        _logger?.LogDebug(new EventId(9), "Set register {RegisterName} = {Value}", registerName, value.PrettyPrint());
    }

    public IEnumerable<RegisterDef> GetAllRegisters()
    {
        return _registerDefinitions.Values;
    }

    public IRegisterState Copy()
    {
        var copy = new RegisterState(Architecture, _solver, _logger);
        
        foreach (var kvp in _registers)
        {
            copy._registers[kvp.Key] = kvp.Value.DeepCopy();
        }
        
        return copy;
    }

    public void Clear()
    {
        _registers.Clear();
        _logger?.LogDebug(new EventId(10), "Cleared all register values for {Architecture}", Architecture);
    }

    public void InitializeDefaults()
    {
        // Initialize key registers with default values
        foreach (var reg in _registerDefinitions.Values)
        {
            if (IsKeyRegister(reg.Name))
            {
                var defaultValue = GetDefaultValue(reg);
                _registers[reg.Name] = defaultValue;
            }
        }
    }

    /// <summary>
    /// Read register value (compatibility method)
    /// </summary>
    public ISymbolicValue Read(RegisterDef register)
    {
        return Get(register);
    }

    /// <summary>
    /// Read register value by name (compatibility method)
    /// </summary>
    public ISymbolicValue Read(string registerName)
    {
        return Get(registerName);
    }

    /// <summary>
    /// Write register value (compatibility method)
    /// </summary>
    public void Write(RegisterDef register, ISymbolicValue value)
    {
        Set(register, value);
    }

    /// <summary>
    /// Write register value by name (compatibility method)
    /// </summary>
    public void Write(string registerName, ISymbolicValue value)
    {
        Set(registerName, value);
    }

    /// <summary>
    /// Read register value (CSEx compatibility method)
    /// </summary>
    public ISymbolicValue Read(CSEx.Core.Register register)
    {
        // Convert CSEx.Core.Register to RegisterDef
        var registerDef = new RegisterDef($"R{register.Offset}", register.Offset, register.Size * 8);
        return Get(registerDef);
    }

    /// <summary>
    /// Write register value (CSEx compatibility method)
    /// </summary>
    public void Write(CSEx.Core.Register register, ISymbolicValue value)
    {
        // Convert CSEx.Core.Register to RegisterDef
        var registerDef = new RegisterDef($"R{register.Offset}", register.Offset, register.Size * 8);
        Set(registerDef, value);
    }

    private void InitializeRegisterDefinitions()
    {
        switch (Architecture)
        {
            case ArchId.X86_64:
                InitializeX64Registers();
                break;
            case ArchId.X86_32:
                InitializeX86Registers();
                break;
            case ArchId.ARM_32:
                InitializeArm32Registers();
                break;
            case ArchId.ARM_64:
                InitializeArm64Registers();
                break;
        }
    }

    private void InitializeX64Registers()
    {
        // General purpose registers
        _registerDefinitions["RAX"] = new RegisterDef("RAX", 0, 64);
        _registerDefinitions["RBX"] = new RegisterDef("RBX", 8, 64);
        _registerDefinitions["RCX"] = new RegisterDef("RCX", 16, 64);
        _registerDefinitions["RDX"] = new RegisterDef("RDX", 24, 64);
        _registerDefinitions["RSI"] = new RegisterDef("RSI", 32, 64);
        _registerDefinitions["RDI"] = new RegisterDef("RDI", 40, 64);
        _registerDefinitions["RSP"] = new RegisterDef("RSP", 48, 64);
        _registerDefinitions["RBP"] = new RegisterDef("RBP", 56, 64);
        _registerDefinitions["R8"] = new RegisterDef("R8", 64, 64);
        _registerDefinitions["R9"] = new RegisterDef("R9", 72, 64);
        _registerDefinitions["R10"] = new RegisterDef("R10", 80, 64);
        _registerDefinitions["R11"] = new RegisterDef("R11", 88, 64);
        _registerDefinitions["R12"] = new RegisterDef("R12", 96, 64);
        _registerDefinitions["R13"] = new RegisterDef("R13", 104, 64);
        _registerDefinitions["R14"] = new RegisterDef("R14", 112, 64);
        _registerDefinitions["R15"] = new RegisterDef("R15", 120, 64);
        _registerDefinitions["RIP"] = new RegisterDef("RIP", 128, 64);
        _registerDefinitions["RFLAGS"] = new RegisterDef("RFLAGS", 136, 64);
    }

    private void InitializeX86Registers()
    {
        _registerDefinitions["EAX"] = new RegisterDef("EAX", 0, 32);
        _registerDefinitions["EBX"] = new RegisterDef("EBX", 4, 32);
        _registerDefinitions["ECX"] = new RegisterDef("ECX", 8, 32);
        _registerDefinitions["EDX"] = new RegisterDef("EDX", 12, 32);
        _registerDefinitions["ESI"] = new RegisterDef("ESI", 16, 32);
        _registerDefinitions["EDI"] = new RegisterDef("EDI", 20, 32);
        _registerDefinitions["ESP"] = new RegisterDef("ESP", 24, 32);
        _registerDefinitions["EBP"] = new RegisterDef("EBP", 28, 32);
        _registerDefinitions["EIP"] = new RegisterDef("EIP", 32, 32);
        _registerDefinitions["EFLAGS"] = new RegisterDef("EFLAGS", 36, 32);
    }

    private void InitializeArm32Registers()
    {
        for (int i = 0; i < 16; i++)
        {
            _registerDefinitions[$"R{i}"] = new RegisterDef($"R{i}", i * 4, 32);
        }
        _registerDefinitions["CPSR"] = new RegisterDef("CPSR", 64, 32);
    }

    private void InitializeArm64Registers()
    {
        for (int i = 0; i < 31; i++)
        {
            _registerDefinitions[$"X{i}"] = new RegisterDef($"X{i}", i * 8, 64);
        }
        _registerDefinitions["SP"] = new RegisterDef("SP", 248, 64);
        _registerDefinitions["PC"] = new RegisterDef("PC", 256, 64);
        _registerDefinitions["PSTATE"] = new RegisterDef("PSTATE", 264, 64);
    }

    private bool IsKeyRegister(string name)
    {
        return name switch
        {
            "RSP" or "ESP" or "SP" => true,
            "RBP" or "EBP" => true,
            "RIP" or "EIP" or "PC" => true,
            _ => false
        };
    }

    private ISymbolicValue GetDefaultValue(RegisterDef register)
    {
        return register.Name switch
        {
            "RSP" or "ESP" or "SP" => SymbolicValueFactory.Concrete(0x7fff0000, register.SizeBits),
            "RBP" or "EBP" => SymbolicValueFactory.Concrete(0x7fff0000, register.SizeBits),
            _ => SymbolicValueFactory.Concrete(0, register.SizeBits)
        };
    }
}