using SharpAngr.Core.Memory;
using SharpAngr.Core.Symbolic;
using CSEx.Core;
using System.Collections.Concurrent;
using System.Numerics;

namespace SharpAngr.Core.Execution;

/// <summary>
/// Symbolic register state implementation
/// </summary>
public class SymbolicRegisterState : IRegisterState
{
    private readonly ConcurrentDictionary<Register, ISymbolicValue> _registers;
    private readonly ArchId _architecture;
    
    public SymbolicRegisterState(ArchId architecture)
    {
        _architecture = architecture;
        _registers = new ConcurrentDictionary<Register, ISymbolicValue>();
    }
    
    /// <summary>
    /// Private constructor for copying
    /// </summary>
    private SymbolicRegisterState(ArchId architecture, ConcurrentDictionary<Register, ISymbolicValue> registers)
    {
        _architecture = architecture;
        _registers = new ConcurrentDictionary<Register, ISymbolicValue>(registers);
    }
    
    public ISymbolicValue Read(Register register)
    {
        if (_registers.TryGetValue(register, out var value))
        {
            return value;
        }
        
        // Return symbolic variable for uninitialized registers
        var regName = GetRegisterName(register);
        var regSize = GetRegisterSize(register);
        return new SymbolicVariable($"reg_{regName}", regSize);
    }
    
    public void Write(Register register, ISymbolicValue value)
    {
        var expectedSize = GetRegisterSize(register);
        if (value.SizeBits != expectedSize)
        {
            throw new ArgumentException($"Value size {value.SizeBits} does not match register size {expectedSize}");
        }
        
        _registers[register] = value;
        
        // Handle register aliasing (e.g., writing EAX should affect RAX)
        HandleRegisterAliasing(register, value);
    }
    
    public IEnumerable<SymbolicVariable> GetSymbolicVariables()
    {
        foreach (var value in _registers.Values)
        {
            if (value is SymbolicVariable variable)
                yield return variable;
            else if (value is SymbolicExpression expression)
            {
                // Recursively find symbolic variables in expressions
                foreach (var operand in expression.Operands)
                {
                    if (operand is SymbolicVariable operandVar)
                        yield return operandVar;
                }
            }
        }
    }
    
    public IRegisterState Copy()
    {
        return new SymbolicRegisterState(_architecture, _registers);
    }
    
    public void Clear()
    {
        _registers.Clear();
    }
    
    public ArchId Architecture => _architecture;
    
    public void Initialize(Dictionary<Register, ISymbolicValue>? initialValues = null)
    {
        _registers.Clear();
        
        if (initialValues != null)
        {
            foreach (var kvp in initialValues)
            {
                Write(kvp.Key, kvp.Value);
            }
        }
        
        // Initialize common registers with default values
        InitializeDefaultRegisters();
    }
    
    /// <summary>
    /// Get the name of a register for symbolic variable creation
    /// </summary>
    private string GetRegisterName(Register register)
    {
        // This is a simplified implementation - in practice, you'd use the actual register names
        return $"reg_{register.Offset}_{register.Size}";
    }
    
    /// <summary>
    /// Get the size in bits of a register
    /// </summary>
    private int GetRegisterSize(Register register)
    {
        return register.Size * 8; // Convert bytes to bits
    }
    
    /// <summary>
    /// Handle register aliasing relationships
    /// </summary>
    private void HandleRegisterAliasing(Register register, ISymbolicValue value)
    {
        // This is a simplified implementation
        // In practice, you'd need to handle complex x86/x64 register aliasing
        // For example: writing to EAX should zero-extend to RAX on x64
        
        if (_architecture == ArchId.X86_64)
        {
            HandleX64RegisterAliasing(register, value);
        }
        else if (_architecture == ArchId.X86_32)
        {
            HandleX86RegisterAliasing(register, value);
        }
        // Add other architectures as needed
    }
    
    /// <summary>
    /// Handle x64 register aliasing
    /// </summary>
    private void HandleX64RegisterAliasing(Register register, ISymbolicValue value)
    {
        // Example: writing to 32-bit register zeroes upper 32 bits of 64-bit register
        // This is a simplified example - full implementation would need complete aliasing tables
        
        if (register.Size == 4) // 32-bit register write
        {
            // Find corresponding 64-bit register and zero-extend
            var reg64 = FindParentRegister(register, 8);
            if (reg64.HasValue)
            {
                var extended = SymbolicValueFactory.ZExt(value, 64);
                _registers[reg64.Value] = extended;
            }
        }
    }
    
    /// <summary>
    /// Handle x86 register aliasing
    /// </summary>
    private void HandleX86RegisterAliasing(Register register, ISymbolicValue value)
    {
        // Similar to x64 but with 32-bit as the largest size
        // Implementation would depend on specific x86 register relationships
    }
    
    /// <summary>
    /// Find parent register of a given size
    /// </summary>
    private Register? FindParentRegister(Register childRegister, int parentSize)
    {
        // This is a placeholder - in practice, you'd need a proper register hierarchy
        // mapping based on the architecture's register file
        
        if (childRegister.Offset == 0 && parentSize > childRegister.Size)
        {
            return new Register(childRegister.Offset, parentSize);
        }
        
        return null;
    }
    
    /// <summary>
    /// Initialize common registers with default symbolic values
    /// </summary>
    private void InitializeDefaultRegisters()
    {
        // Initialize stack pointer to a concrete value
        var stackBase = _architecture switch
        {
            ArchId.X86_64 => 0x7FFF_F000_0000UL,
            ArchId.X86_32 => 0xBFFF_F000U,
            ArchId.ARM_32 => 0x8000_0000U,
            ArchId.ARM_64 => 0x0000_7FFF_F000_0000UL,
            _ => 0x1000_0000UL
        };
        
        var spSize = _architecture switch
        {
            ArchId.X86_64 or ArchId.ARM_64 => 64,
            _ => 32
        };
        
        // Create stack pointer register (this is simplified - actual SP register depends on architecture)
        var spRegister = new Register(GetStackPointerOffset(), spSize / 8);
        _registers[spRegister] = SymbolicValueFactory.Concrete(stackBase, spSize);
    }
    
    /// <summary>
    /// Get stack pointer register offset for the architecture
    /// </summary>
    private int GetStackPointerOffset()
    {
        return _architecture switch
        {
            ArchId.X86_64 => 152, // RSP offset in x64 register file
            ArchId.X86_32 => 68,  // ESP offset in x86 register file
            ArchId.ARM_32 => 52,  // SP (R13) offset in ARM register file
            ArchId.ARM_64 => 248, // SP offset in ARM64 register file
            _ => 0
        };
    }
    
    // IRegisterState interface implementation (Memory namespace)
    public ISymbolicValue Get(RegisterDef register)
    {
        // Convert RegisterDef to Register if needed
        var reg = new Register(0, register.Size); // Simplified conversion
        return Read(reg);
    }
    
    public ISymbolicValue Get(string registerName)
    {
        // Find register by name and return its value
        // This is a simplified implementation
        var reg = new Register(0, 8); // Default to 64-bit
        return Read(reg);
    }
    
    public void Set(RegisterDef register, ISymbolicValue value)
    {
        var reg = new Register(0, register.Size);
        Write(reg, value);
    }
    
    public void Set(string registerName, ISymbolicValue value)
    {
        var reg = new Register(0, 8); // Default to 64-bit  
        Write(reg, value);
    }
    
    public IEnumerable<RegisterDef> GetAllRegisters()
    {
        // Return all known registers for the architecture
        // This is a placeholder - actual implementation would return architecture-specific registers
        return Enumerable.Empty<RegisterDef>();
    }
    
    public void InitializeDefaults()
    {
        // Initialize with default register values
        Clear();
        Initialize();
    }
    
    /// <summary>
    /// Read register value (compatibility method)
    /// </summary>
    public ISymbolicValue Read(RegisterDef register)
    {
        var reg = new Register(register.Offset, register.SizeBits / 8);
        return Read(reg);
    }
    
    /// <summary>
    /// Read register value by name (compatibility method)
    /// </summary>
    public ISymbolicValue Read(string registerName)
    {
        var reg = new Register(0, 8); // Default to 64-bit
        return Read(reg);
    }
    
    /// <summary>
    /// Write register value (compatibility method)
    /// </summary>
    public void Write(RegisterDef register, ISymbolicValue value)
    {
        var reg = new Register(register.Offset, register.SizeBits / 8);
        Write(reg, value);
    }
    
    /// <summary>
    /// Write register value by name (compatibility method)
    /// </summary>
    public void Write(string registerName, ISymbolicValue value)
    {
        var reg = new Register(0, 8); // Default to 64-bit
        Write(reg, value);
    }
}

/// <summary>
/// Extension methods for register operations
/// </summary>
public static class RegisterStateExtensions
{
    /// <summary>
    /// Read a register as a concrete value if possible
    /// </summary>
    public static BigInteger? ReadConcrete(this IRegisterState registers, Register register)
    {
        var value = registers.Read(register);
        return value.TryGetConcreteValue(out var concrete) ? concrete : null;
    }
    
    /// <summary>
    /// Write a concrete value to a register
    /// </summary>
    public static void WriteConcrete(this IRegisterState registers, Register register, BigInteger value)
    {
        var regSize = register.Size * 8;
        var symbolicValue = SymbolicValueFactory.Concrete(value, regSize);
        registers.Write(register, symbolicValue);
    }
    
    /// <summary>
    /// Check if a register contains a concrete value
    /// </summary>
    public static bool IsRegisterConcrete(this IRegisterState registers, Register register)
    {
        var value = registers.Read(register);
        return value.IsConcrete;
    }
    
    /// <summary>
    /// Get all concrete register values
    /// </summary>
    public static Dictionary<Register, BigInteger> GetConcreteValues(this IRegisterState registers)
    {
        var result = new Dictionary<Register, BigInteger>();
        
        // This would need to iterate over all known registers for the architecture
        // For now, return empty dictionary - would need architecture-specific implementation
        
        return result;
    }
}