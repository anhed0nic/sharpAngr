using SharpAngr.Core.Symbolic;
using System.Numerics;

namespace SharpAngr.Core.Memory;

/// <summary>
/// Represents a contiguous region of symbolic memory
/// </summary>
public class MemoryRegion
{
    private readonly Dictionary<BigInteger, ISymbolicValue> _data;
    
    /// <summary>
    /// Base address of this memory region
    /// </summary>
    public BigInteger BaseAddress { get; }
    
    /// <summary>
    /// Size of this memory region in bytes
    /// </summary>
    public int Size { get; }
    
    /// <summary>
    /// End address (exclusive) of this memory region
    /// </summary>
    public BigInteger EndAddress => BaseAddress + Size;
    
    /// <summary>
    /// Permissions for this memory region
    /// </summary>
    public MemoryPermissions Permissions { get; set; }
    
    /// <summary>
    /// Whether this region contains data (readable but not executable)
    /// </summary>
    public bool IsData => Permissions.HasFlag(MemoryPermissions.Read) && !Permissions.HasFlag(MemoryPermissions.Execute);
    
    /// <summary>
    /// Whether this region is executable
    /// </summary>
    public bool IsExecutable => Permissions.HasFlag(MemoryPermissions.Execute);
    
    public MemoryRegion(BigInteger baseAddress, int size, MemoryPermissions permissions = MemoryPermissions.ReadWrite)
    {
        BaseAddress = baseAddress;
        Size = size;
        Permissions = permissions;
        _data = new Dictionary<BigInteger, ISymbolicValue>();
    }
    
    /// <summary>
    /// Initialize region with concrete data
    /// </summary>
    /// <param name="baseAddress">Base address of the region</param>
    /// <param name="initialData">Initial concrete data</param>
    /// <param name="permissions">Memory permissions</param>
    public MemoryRegion(BigInteger baseAddress, byte[] initialData, MemoryPermissions permissions = MemoryPermissions.ReadWrite)
        : this(baseAddress, initialData.Length, permissions)
    {
        for (int i = 0; i < initialData.Length; i++)
        {
            _data[BaseAddress + i] = new ConcreteBitVector(initialData[i], 8);
        }
    }
    
    /// <summary>
    /// Check if an address is within this region
    /// </summary>
    /// <param name="address">Address to check</param>
    /// <returns>True if address is within this region</returns>
    public bool Contains(BigInteger address)
    {
        return address >= BaseAddress && address < EndAddress;
    }
    
    /// <summary>
    /// Check if an address range is fully within this region
    /// </summary>
    /// <param name="address">Starting address</param>
    /// <param name="sizeBytes">Size of the range</param>
    /// <returns>True if entire range is within this region</returns>
    public bool Contains(BigInteger address, int sizeBytes)
    {
        return address >= BaseAddress && (address + sizeBytes) <= EndAddress;
    }
    
    /// <summary>
    /// Check if an address has been written to (has concrete data)
    /// </summary>
    /// <param name="address">Address to check</param>
    /// <returns>True if address has been written to</returns>
    public bool HasDataAt(BigInteger address)
    {
        return _data.ContainsKey(address);
    }
    
    /// <summary>
    /// Read a byte from this region
    /// </summary>
    /// <param name="address">Address to read from</param>
    /// <returns>Symbolic value representing the byte</returns>
    public ISymbolicValue ReadByte(BigInteger address)
    {
        if (!Contains(address))
            throw new ArgumentException($"Address 0x{address:X} is not within region [0x{BaseAddress:X}, 0x{EndAddress:X})");
            
        if (!Permissions.HasFlag(MemoryPermissions.Read))
            throw new InvalidOperationException($"No read permission for region at 0x{BaseAddress:X}");
        
        if (_data.TryGetValue(address, out var value))
            return value;
            
        // Return symbolic variable for uninitialized memory
        return new SymbolicVariable($"mem_{address:X}", 8);
    }
    
    /// <summary>
    /// Write a byte to this region
    /// </summary>
    /// <param name="address">Address to write to</param>
    /// <param name="value">Symbolic value to write</param>
    public void WriteByte(BigInteger address, ISymbolicValue value)
    {
        if (!Contains(address))
            throw new ArgumentException($"Address 0x{address:X} is not within region [0x{BaseAddress:X}, 0x{EndAddress:X})");
            
        if (!Permissions.HasFlag(MemoryPermissions.Write))
            throw new InvalidOperationException($"No write permission for region at 0x{BaseAddress:X}");
            
        if (value.SizeBits != 8)
            throw new ArgumentException($"Value must be 8 bits, got {value.SizeBits} bits");
        
        _data[address] = value;
    }
    
    /// <summary>
    /// Create a copy of this memory region
    /// </summary>
    /// <returns>Independent copy of the region</returns>
    public MemoryRegion Copy()
    {
        var copy = new MemoryRegion(BaseAddress, Size, Permissions);
        foreach (var kvp in _data)
        {
            copy._data[kvp.Key] = kvp.Value; // Symbolic values are immutable, so shallow copy is fine
        }
        return copy;
    }
    
    /// <summary>
    /// Get all symbolic variables used in this region
    /// </summary>
    /// <returns>Collection of symbolic variables</returns>
    public IEnumerable<SymbolicVariable> GetSymbolicVariables()
    {
        foreach (var value in _data.Values)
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
                    // Could recursively explore deeper expressions if needed
                }
            }
        }
    }
}

/// <summary>
/// Memory access permissions
/// </summary>
[Flags]
public enum MemoryPermissions
{
    None = 0,
    Read = 1,
    Write = 2,
    Execute = 4,
    ReadWrite = Read | Write,
    ReadExecute = Read | Execute,
    ReadWriteExecute = Read | Write | Execute
}