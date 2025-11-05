using SharpAngr.Core.Symbolic;

namespace SharpAngr.Core.Memory;

/// <summary>
/// Interface for symbolic memory management in binary analysis.
/// Provides symbolic read/write operations with address space management.
/// </summary>
public interface ISymbolicMemory
{
    /// <summary>
    /// Read symbolic value from memory at the given address
    /// </summary>
    /// <param name="address">Symbolic address to read from</param>
    /// <param name="sizeBytes">Number of bytes to read</param>
    /// <param name="endianness">Byte order for multi-byte reads</param>
    /// <returns>Symbolic value representing the memory contents</returns>
    ISymbolicValue Read(ISymbolicValue address, int sizeBytes, Endianness endianness = Endianness.Little);
    
    /// <summary>
    /// Write symbolic value to memory at the given address
    /// </summary>
    /// <param name="address">Symbolic address to write to</param>
    /// <param name="value">Symbolic value to write</param>
    /// <param name="endianness">Byte order for multi-byte writes</param>
    void Write(ISymbolicValue address, ISymbolicValue value, Endianness endianness = Endianness.Little);
    
    /// <summary>
    /// Store value at address (Python angr compatibility)
    /// </summary>
    /// <param name="address">Address to store at</param>
    /// <param name="value">Value to store</param>
    void Store(ulong address, ISymbolicValue value);
    
    /// <summary>
    /// Store value at symbolic address (Python angr compatibility)
    /// </summary>
    /// <param name="address">Symbolic address to store at</param>
    /// <param name="value">Value to store</param>
    void Store(ISymbolicValue address, ISymbolicValue value);
    
    /// <summary>
    /// Check if memory is mapped at the given address range
    /// </summary>
    /// <param name="address">Starting address to check</param>
    /// <param name="sizeBytes">Size of the range in bytes</param>
    /// <returns>True if the entire range is mapped</returns>
    bool IsMapped(ISymbolicValue address, int sizeBytes);
    
    /// <summary>
    /// Map a memory region with optional initial data
    /// </summary>
    /// <param name="baseAddress">Base address of the region</param>
    /// <param name="sizeBytes">Size of the region in bytes</param>
    /// <param name="initialData">Optional initial data for the region</param>
    void MapRegion(ISymbolicValue baseAddress, int sizeBytes, byte[]? initialData = null);
    
    /// <summary>
    /// Unmap a memory region
    /// </summary>
    /// <param name="baseAddress">Base address of the region to unmap</param>
    /// <param name="sizeBytes">Size of the region in bytes</param>
    void UnmapRegion(ISymbolicValue baseAddress, int sizeBytes);
    
    /// <summary>
    /// Create a copy of the memory state for path exploration
    /// </summary>
    /// <returns>Independent copy of the memory state</returns>
    ISymbolicMemory Copy();
    
    /// <summary>
    /// Clear all memory mappings and data
    /// </summary>
    void Clear();
    
    /// <summary>
    /// Get all memory constraints for constraint solving
    /// </summary>
    /// <returns>Collection of memory-related constraints</returns>
    IEnumerable<ISymbolicValue> GetConstraints();
}

/// <summary>
/// Byte order for memory operations
/// </summary>
public enum Endianness
{
    Little,
    Big
}