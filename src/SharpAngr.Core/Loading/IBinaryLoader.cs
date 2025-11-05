using Microsoft.Extensions.Logging;
using System.IO;

namespace SharpAngr.Core.Loading;

/// <summary>
/// Represents a memory region in a loaded binary
/// </summary>
public record MemoryRegion(
    ulong BaseAddress,
    ulong Size,
    MemoryPermissions Permissions,
    byte[] Data,
    string? Name = null);

/// <summary>
/// Memory permissions flags
/// </summary>
[Flags]
public enum MemoryPermissions : byte
{
    None = 0,
    Read = 1,
    Write = 2,
    Execute = 4,
    ReadWrite = Read | Write,
    ReadExecute = Read | Execute,
    ReadWriteExecute = Read | Write | Execute
}

/// <summary>
/// Represents a symbol in a binary
/// </summary>
public record Symbol(
    string Name,
    ulong Address,
    ulong Size,
    SymbolType Type);

/// <summary>
/// Types of symbols
/// </summary>
public enum SymbolType
{
    Unknown,
    Function,
    Variable,
    Section,
    Import,
    Export
}

/// <summary>
/// Binary loader interface for loading executables and libraries
/// </summary>
public interface IBinaryLoader
{
    /// <summary>
    /// Load a binary from file path
    /// </summary>
    Task<LoadedBinary> LoadAsync(string filePath, ILogger? logger = null);
    
    /// <summary>
    /// Load a binary from byte array
    /// </summary>
    Task<LoadedBinary> LoadAsync(byte[] data, string name, ILogger? logger = null);
    
    /// <summary>
    /// Check if this loader can handle the given file
    /// </summary>
    bool CanLoad(string filePath);
    
    /// <summary>
    /// Check if this loader can handle the given data
    /// </summary>
    bool CanLoad(ReadOnlySpan<byte> data);
}

/// <summary>
/// Represents a loaded binary with all its components
/// </summary>
public class LoadedBinary
{
    public string Name { get; init; } = string.Empty;
    public string FilePath { get; init; } = string.Empty;
    public IArchitecture Architecture { get; init; } = null!;
    public ulong EntryPoint { get; init; }
    public ulong BaseAddress { get; init; }
    public IReadOnlyList<MemoryRegion> MemoryRegions { get; init; } = Array.Empty<MemoryRegion>();
    public IReadOnlyList<Symbol> Symbols { get; init; } = Array.Empty<Symbol>();
    public IReadOnlyDictionary<string, ulong> Imports { get; init; } = new Dictionary<string, ulong>();
    public IReadOnlyDictionary<string, ulong> Exports { get; init; } = new Dictionary<string, ulong>();
    
    /// <summary>
    /// Read memory from the loaded binary
    /// </summary>
    public byte[]? ReadMemory(ulong address, int size)
    {
        foreach (var region in MemoryRegions)
        {
            if (address >= region.BaseAddress && address + (ulong)size <= region.BaseAddress + region.Size)
            {
                var offset = (int)(address - region.BaseAddress);
                var result = new byte[size];
                Array.Copy(region.Data, offset, result, 0, size);
                return result;
            }
        }
        return null;
    }
    
    /// <summary>
    /// Check if an address is mapped in memory
    /// </summary>
    public bool IsAddressMapped(ulong address)
    {
        return MemoryRegions.Any(r => address >= r.BaseAddress && address < r.BaseAddress + r.Size);
    }
    
    /// <summary>
    /// Get memory permissions for an address
    /// </summary>
    public MemoryPermissions GetPermissions(ulong address)
    {
        var region = MemoryRegions.FirstOrDefault(r => address >= r.BaseAddress && address < r.BaseAddress + r.Size);
        return region?.Permissions ?? MemoryPermissions.None;
    }
    
    /// <summary>
    /// Get the filename of the binary
    /// </summary>
    public string Filename => string.IsNullOrEmpty(FilePath) ? Name : Path.GetFileName(FilePath);
    
    /// <summary>
    /// Get the total size of the binary in memory
    /// </summary>
    public ulong Size => MemoryRegions.Count > 0 ? MemoryRegions.Max(r => r.BaseAddress + r.Size) - MemoryRegions.Min(r => r.BaseAddress) : 0;
    
    /// <summary>
    /// Get sections (memory regions) of the binary
    /// </summary>
    public IReadOnlyList<MemoryRegion> Sections => MemoryRegions;
    
    /// <summary>
    /// Read bytes from the binary at the specified address
    /// </summary>
    public byte[]? ReadBytes(ulong address, int count) => ReadMemory(address, count);
    
    /// <summary>
    /// Get the section containing the specified address
    /// </summary>
    public MemoryRegion? GetSectionContaining(ulong address)
    {
        return MemoryRegions.FirstOrDefault(r => address >= r.BaseAddress && address < r.BaseAddress + r.Size);
    }
    
    /// <summary>
    /// Get the symbol name at the specified address
    /// </summary>
    public string? GetSymbolName(ulong address)
    {
        var symbol = Symbols.FirstOrDefault(s => s.Address == address);
        if (symbol != null) return symbol.Name;
        
        // Check exports
        var export = Exports.FirstOrDefault(kvp => kvp.Value == address);
        if (!export.Equals(default(KeyValuePair<string, ulong>))) return export.Key;
        
        return null;
    }
}