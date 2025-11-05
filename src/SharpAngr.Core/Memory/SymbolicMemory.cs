using SharpAngr.Core.Symbolic;
using SharpAngr.Core.Solver;
using Microsoft.Extensions.Logging;
using System.Numerics;

namespace SharpAngr.Core.Memory;

/// <summary>
/// Symbolic memory implementation with address space management
/// </summary>
public class SymbolicMemory : ISymbolicMemory
{
    private readonly List<MemoryRegion> _regions;
    private readonly List<ISymbolicValue> _constraints;
    private readonly IConstraintSolver? _solver;
    private readonly ILogger<SymbolicMemory>? _logger;
    
    public SymbolicMemory(IConstraintSolver? solver = null, ILogger<SymbolicMemory>? logger = null)
    {
        _regions = new List<MemoryRegion>();
        _constraints = new List<ISymbolicValue>();
        _solver = solver;
        _logger = logger;
    }
    
    /// <summary>
    /// Private constructor for copying
    /// </summary>
    private SymbolicMemory(List<MemoryRegion> regions, List<ISymbolicValue> constraints)
    {
        _regions = regions;
        _constraints = constraints;
    }
    
    public ISymbolicValue Read(ISymbolicValue address, int sizeBytes, Endianness endianness = Endianness.Little)
    {
        if (sizeBytes <= 0)
            throw new ArgumentException("Size must be positive", nameof(sizeBytes));
            
        // Handle concrete addresses
        if (address.IsConcrete && address.TryGetConcreteValue(out var concreteAddr))
        {
            return ReadConcrete(concreteAddr, sizeBytes, endianness);
        }
        
        // Handle symbolic addresses - this is more complex and requires constraint generation
        return ReadSymbolic(address, sizeBytes, endianness);
    }
    
    public void Write(ISymbolicValue address, ISymbolicValue value, Endianness endianness = Endianness.Little)
    {
        var expectedBits = ((ISymbolicValue)value).SizeBytes * 8;
        if (value.SizeBits != expectedBits)
            throw new ArgumentException($"Value size mismatch: expected {expectedBits} bits, got {value.SizeBits} bits");
            
        // Handle concrete addresses
        if (address.IsConcrete && address.TryGetConcreteValue(out var concreteAddr))
        {
            WriteConcrete(concreteAddr, value, endianness);
            return;
        }
        
        // Handle symbolic addresses
        WriteSymbolic(address, value, endianness);
    }
    
    public bool IsMapped(ISymbolicValue address, int sizeBytes)
    {
        if (!address.IsConcrete || !address.TryGetConcreteValue(out var concreteAddr))
        {
            // For symbolic addresses, we can't determine mapping definitively
            return false;
        }
        
        var region = FindRegion(concreteAddr);
        return region != null && region.Contains(concreteAddr, sizeBytes);
    }
    
    public void MapRegion(ISymbolicValue baseAddress, int sizeBytes, byte[]? initialData = null)
    {
        if (!baseAddress.IsConcrete || !baseAddress.TryGetConcreteValue(out var concreteBase))
            throw new ArgumentException("Base address must be concrete for mapping", nameof(baseAddress));
            
        if (sizeBytes <= 0)
            throw new ArgumentException("Size must be positive", nameof(sizeBytes));
            
        // Check for overlapping regions
        var newRegion = new MemoryRegion(concreteBase, sizeBytes);
        foreach (var existingRegion in _regions)
        {
            if (RegionsOverlap(existingRegion, newRegion))
                throw new InvalidOperationException($"Region [0x{concreteBase:X}, 0x{concreteBase + sizeBytes:X}) overlaps with existing region");
        }
        
        // Create the new region
        MemoryRegion region;
        if (initialData != null)
        {
            if (initialData.Length != sizeBytes)
                throw new ArgumentException("Initial data size must match region size", nameof(initialData));
            region = new MemoryRegion(concreteBase, initialData);
        }
        else
        {
            region = new MemoryRegion(concreteBase, sizeBytes);
        }
        
        _regions.Add(region);
        _regions.Sort((a, b) => a.BaseAddress.CompareTo(b.BaseAddress)); // Keep regions sorted
    }
    
    public void UnmapRegion(ISymbolicValue baseAddress, int sizeBytes)
    {
        if (!baseAddress.IsConcrete || !baseAddress.TryGetConcreteValue(out var concreteBase))
            throw new ArgumentException("Base address must be concrete for unmapping", nameof(baseAddress));
            
        var region = _regions.FirstOrDefault(r => r.BaseAddress == concreteBase && r.Size == sizeBytes);
        if (region == null)
            throw new ArgumentException($"No region found at 0x{concreteBase:X} with size {sizeBytes}");
            
        _regions.Remove(region);
    }
    
    public ISymbolicMemory Copy()
    {
        var copiedRegions = _regions.Select(r => r.Copy()).ToList();
        var copiedConstraints = new List<ISymbolicValue>(_constraints);
        return new SymbolicMemory(copiedRegions, copiedConstraints);
    }
    
    public IEnumerable<ISymbolicValue> GetConstraints()
    {
        return _constraints.AsReadOnly();
    }
    
    public void Clear()
    {
        _regions.Clear();
        _constraints.Clear();
        Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(_logger, "Cleared all memory regions and constraints");
    }
    
    /// <summary>
    /// Read from concrete address
    /// </summary>
    private ISymbolicValue ReadConcrete(BigInteger address, int sizeBytes, Endianness endianness)
    {
        var region = FindRegion(address);
        if (region == null)
            throw new InvalidOperationException($"No mapped region found for address 0x{address:X}");
            
        if (!region.Contains(address, sizeBytes))
            throw new InvalidOperationException($"Address range [0x{address:X}, 0x{address + sizeBytes:X}) extends beyond region");
        
        // Check if all bytes have been written to (for multi-byte reads)
        if (sizeBytes > 1)
        {
            for (int i = 0; i < sizeBytes; i++)
            {
                if (!region.HasDataAt(address + i))
                    throw new InvalidOperationException($"No data at address 0x{address + i:X} - reading uninitialized memory");
            }
        }
        
        if (sizeBytes == 1)
        {
            return region.ReadByte(address);
        }
        
        // Read multiple bytes and combine them
        var bytes = new List<ISymbolicValue>();
        for (int i = 0; i < sizeBytes; i++)
        {
            bytes.Add(region.ReadByte(address + i));
        }
        
        // Combine bytes according to endianness
        return CombineBytes(bytes, endianness);
    }
    
    /// <summary>
    /// Write to concrete address
    /// </summary>
    private void WriteConcrete(BigInteger address, ISymbolicValue value, Endianness endianness)
    {
        var sizeBytes = ((ISymbolicValue)value).SizeBytes;
        var region = FindRegion(address);
        if (region == null)
            throw new InvalidOperationException($"No mapped region found for address 0x{address:X}");
            
        if (!region.Contains(address, sizeBytes))
            throw new InvalidOperationException($"Address range [0x{address:X}, 0x{address + sizeBytes:X}) extends beyond region");
        
        if (sizeBytes == 1)
        {
            region.WriteByte(address, value);
            return;
        }
        
        // Split multi-byte value into individual bytes
        var bytes = SplitIntoBytes(value, endianness);
        for (int i = 0; i < bytes.Count; i++)
        {
            region.WriteByte(address + i, bytes[i]);
        }
    }
    
    /// <summary>
    /// Read from symbolic address (generates constraints)
    /// </summary>
    private ISymbolicValue ReadSymbolic(ISymbolicValue address, int sizeBytes, Endianness endianness)
    {
        // For symbolic addresses, we need to generate a symbolic variable representing the result
        // and add constraints that relate it to the possible values at different concrete addresses
        
        var resultVar = new SymbolicVariable($"read_{address.GetHashCode():X}_{sizeBytes}", sizeBytes * 8);
        
        // Add constraints for each possible region this could read from
        foreach (var region in _regions)
        {
            // Create constraint: if address is in this region, then result equals read from region
            var inRegion = SymbolicValueFactory.And(
                SymbolicValueFactory.UGe(address, SymbolicValueFactory.Word64((ulong)region.BaseAddress)),
                SymbolicValueFactory.ULt(address, SymbolicValueFactory.Word64((ulong)region.EndAddress))
            );
            
            // This is a simplified version - full implementation would need more sophisticated constraint generation
            _constraints.Add(inRegion);
        }
        
        return resultVar;
    }
    
    /// <summary>
    /// Write to symbolic address (generates constraints)
    /// </summary>
    private void WriteSymbolic(ISymbolicValue address, ISymbolicValue value, Endianness endianness)
    {
        // For symbolic addresses, we need to generate constraints that update memory conditionally
        // This is a complex operation that requires careful constraint management
        
        foreach (var region in _regions)
        {
            // Create constraint: if address is in this region, then memory is updated
            var inRegion = SymbolicValueFactory.And(
                SymbolicValueFactory.UGe(address, SymbolicValueFactory.Word64((ulong)region.BaseAddress)),
                SymbolicValueFactory.ULt(address, SymbolicValueFactory.Word64((ulong)region.EndAddress))
            );
            
            _constraints.Add(inRegion);
        }
    }
    
    /// <summary>
    /// Find the memory region containing the given address
    /// </summary>
    private MemoryRegion? FindRegion(BigInteger address)
    {
        return _regions.FirstOrDefault(r => r.Contains(address));
    }
    
    /// <summary>
    /// Check if two memory regions overlap
    /// </summary>
    private static bool RegionsOverlap(MemoryRegion a, MemoryRegion b)
    {
        return a.BaseAddress < b.EndAddress && b.BaseAddress < a.EndAddress;
    }
    
    /// <summary>
    /// Combine multiple byte values into a single multi-byte value
    /// </summary>
    private ISymbolicValue CombineBytes(List<ISymbolicValue> bytes, Endianness endianness)
    {
        if (bytes.Count == 1)
            return bytes[0];
            
        var totalBits = bytes.Count * 8;
        
        // All bytes should be 8-bit values
        foreach (var b in bytes)
        {
            if (b.SizeBits != 8)
                throw new ArgumentException($"All bytes must be 8-bit values, got {b.SizeBits} bits");
        }
        
        // Order bytes according to endianness
        var orderedBytes = endianness == Endianness.Little ? bytes : bytes.AsEnumerable().Reverse().ToList();
        
        // Combine using shifts and OR operations
        ISymbolicValue result = SymbolicValueFactory.ZExt(orderedBytes[0], totalBits);
        for (int i = 1; i < orderedBytes.Count; i++)
        {
            var shifted = SymbolicValueFactory.Shl(
                SymbolicValueFactory.ZExt(orderedBytes[i], totalBits),
                SymbolicValueFactory.Word32((uint)(i * 8))
            );
            result = SymbolicValueFactory.Or(result, shifted);
        }
        
        return result;
    }
    
    /// <summary>
    /// Split a multi-byte value into individual bytes
    /// </summary>
    private List<ISymbolicValue> SplitIntoBytes(ISymbolicValue value, Endianness endianness)
    {
        var sizeBytes = ((ISymbolicValue)value).SizeBytes;
        var bytes = new List<ISymbolicValue>();
        
        for (int i = 0; i < sizeBytes; i++)
        {
            var shift = SymbolicValueFactory.Word32((uint)(i * 8));
            var shifted = SymbolicValueFactory.LShr(value, shift);
            var byteValue = SymbolicValueFactory.Extract(shifted, 7, 0); // Extract bits 7:0
            bytes.Add(byteValue);
        }
        
        return endianness == Endianness.Little ? bytes : bytes.AsEnumerable().Reverse().ToList();
    }
    
    /// <summary>
    /// Store value at concrete address (Python angr compatibility)
    /// </summary>
    public void Store(ulong address, ISymbolicValue value)
    {
        var addressValue = SymbolicValueFactory.Concrete(address, 64);
        Write(addressValue, value);
    }
    
    /// <summary>
    /// Store value at symbolic address (Python angr compatibility)
    /// </summary>
    public void Store(ISymbolicValue address, ISymbolicValue value)
    {
        Write(address, value);
    }
}