using Microsoft.Extensions.Logging;
using SharpAngr.Core.Architecture;
using SharpAngr.Core.Loading;
using System.Runtime.InteropServices;
using System.Text;

namespace SharpAngr.Core.Loading;

/// <summary>
/// Basic PE (Portable Executable) loader for Windows executables and DLLs
/// </summary>
public class PeLoader : IBinaryLoader
{
    public bool CanLoad(string filePath)
    {
        if (!File.Exists(filePath))
            return false;
            
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        return extension is ".exe" or ".dll" or ".sys";
    }

    public bool CanLoad(ReadOnlySpan<byte> data)
    {
        if (data.Length < 64)
            return false;
            
        // Check DOS header signature "MZ"
        return data[0] == 0x4D && data[1] == 0x5A;
    }

    public async Task<LoadedBinary> LoadAsync(string filePath, ILogger? logger = null)
    {
        var data = await File.ReadAllBytesAsync(filePath);
        return await LoadAsync(data, Path.GetFileName(filePath), logger);
    }

    public async Task<LoadedBinary> LoadAsync(byte[] data, string name, ILogger? logger = null)
    {
        return await Task.Run(() => LoadSync(data, name, logger));
    }
    
    private LoadedBinary LoadSync(byte[] data, string name, ILogger? logger = null)
    {
        logger?.LogInformation("Loading PE binary: {Name}", name);
        
        if (!CanLoad(data))
        {
            throw new InvalidDataException("Invalid PE file format");
        }

        var reader = new BinaryReader(new MemoryStream(data));
        
        // Parse DOS header
        var dosHeader = ParseDosHeader(reader);
        
        // Parse NT headers
        reader.BaseStream.Seek(dosHeader.e_lfanew, SeekOrigin.Begin);
        var ntHeaders = ParseNtHeaders(reader);
        
        // Determine architecture
        var architecture = ntHeaders.Machine switch
        {
            0x8664 => new Amd64Architecture(), // IMAGE_FILE_MACHINE_AMD64
            0x014c => throw new NotSupportedException("x86 architecture not yet implemented"),
            0x01c4 => throw new NotSupportedException("ARM architecture not yet implemented"),
            _ => throw new NotSupportedException($"Unsupported machine type: 0x{ntHeaders.Machine:X4}")
        };
        
        logger?.LogInformation("Detected {Architecture} PE binary", architecture.Name);
        
        // Parse sections
        var sections = ParseSections(reader, ntHeaders.NumberOfSections);
        var memoryRegions = CreateMemoryRegions(sections, data, ntHeaders.ImageBase);
        
        // Parse basic symbols (exports for now)
        var symbols = ParseExports(data, ntHeaders, sections);
        var exports = symbols.Where(s => s.Type == SymbolType.Export)
                            .ToDictionary(s => s.Name, s => s.Address);
        
        logger?.LogInformation("Loaded PE with {SectionCount} sections, {SymbolCount} symbols", 
            sections.Length, symbols.Count);

        return new LoadedBinary
        {
            Name = name,
            Architecture = architecture,
            EntryPoint = ntHeaders.ImageBase + ntHeaders.AddressOfEntryPoint,
            BaseAddress = ntHeaders.ImageBase,
            MemoryRegions = memoryRegions,
            Symbols = symbols,
            Exports = exports,
            Imports = new Dictionary<string, ulong>() // TODO: Parse imports
        };
    }
    
    private DosHeader ParseDosHeader(BinaryReader reader)
    {
        reader.BaseStream.Seek(0, SeekOrigin.Begin);
        
        var dosHeader = new DosHeader
        {
            e_magic = reader.ReadUInt16(),
            e_cblp = reader.ReadUInt16(),
            e_cp = reader.ReadUInt16(),
            e_crlc = reader.ReadUInt16(),
            e_cparhdr = reader.ReadUInt16(),
            e_minalloc = reader.ReadUInt16(),
            e_maxalloc = reader.ReadUInt16(),
            e_ss = reader.ReadUInt16(),
            e_sp = reader.ReadUInt16(),
            e_csum = reader.ReadUInt16(),
            e_ip = reader.ReadUInt16(),
            e_cs = reader.ReadUInt16(),
            e_lfarlc = reader.ReadUInt16(),
            e_ovno = reader.ReadUInt16()
        };
        
        // Skip to e_lfanew
        reader.BaseStream.Seek(60, SeekOrigin.Begin);
        dosHeader.e_lfanew = reader.ReadUInt32();
        
        if (dosHeader.e_magic != 0x5A4D) // "MZ"
        {
            throw new InvalidDataException("Invalid DOS header signature");
        }
        
        return dosHeader;
    }
    
    private NtHeaders ParseNtHeaders(BinaryReader reader)
    {
        var signature = reader.ReadUInt32();
        if (signature != 0x00004550) // "PE\0\0"
        {
            throw new InvalidDataException("Invalid NT header signature");
        }
        
        var ntHeaders = new NtHeaders
        {
            Machine = reader.ReadUInt16(),
            NumberOfSections = reader.ReadUInt16(),
            TimeDateStamp = reader.ReadUInt32(),
            PointerToSymbolTable = reader.ReadUInt32(),
            NumberOfSymbols = reader.ReadUInt32(),
            SizeOfOptionalHeader = reader.ReadUInt16(),
            Characteristics = reader.ReadUInt16()
        };
        
        // Parse optional header (we only need a few fields)
        var magic = reader.ReadUInt16();
        reader.ReadByte(); // MajorLinkerVersion
        reader.ReadByte(); // MinorLinkerVersion
        reader.ReadUInt32(); // SizeOfCode
        reader.ReadUInt32(); // SizeOfInitializedData
        reader.ReadUInt32(); // SizeOfUninitializedData
        
        ntHeaders.AddressOfEntryPoint = reader.ReadUInt32();
        reader.ReadUInt32(); // BaseOfCode
        
        if (magic == 0x010b) // PE32
        {
            reader.ReadUInt32(); // BaseOfData
            ntHeaders.ImageBase = reader.ReadUInt32();
        }
        else if (magic == 0x020b) // PE32+
        {
            ntHeaders.ImageBase = reader.ReadUInt64();
        }
        else
        {
            throw new InvalidDataException($"Invalid optional header magic: 0x{magic:X4}");
        }
        
        return ntHeaders;
    }
    
    private SectionHeader[] ParseSections(BinaryReader reader, int numberOfSections)
    {
        var sections = new SectionHeader[numberOfSections];
        
        for (int i = 0; i < numberOfSections; i++)
        {
            var nameBytes = reader.ReadBytes(8);
            var name = Encoding.ASCII.GetString(nameBytes).TrimEnd('\0');
            
            sections[i] = new SectionHeader
            {
                Name = name,
                VirtualSize = reader.ReadUInt32(),
                VirtualAddress = reader.ReadUInt32(),
                SizeOfRawData = reader.ReadUInt32(),
                PointerToRawData = reader.ReadUInt32(),
                PointerToRelocations = reader.ReadUInt32(),
                PointerToLinenumbers = reader.ReadUInt32(),
                NumberOfRelocations = reader.ReadUInt16(),
                NumberOfLinenumbers = reader.ReadUInt16(),
                Characteristics = reader.ReadUInt32()
            };
        }
        
        return sections;
    }
    
    private List<MemoryRegion> CreateMemoryRegions(SectionHeader[] sections, byte[] data, ulong imageBase)
    {
        var regions = new List<MemoryRegion>();
        
        foreach (var section in sections)
        {
            if (section.SizeOfRawData == 0)
                continue;
                
            var permissions = GetSectionPermissions(section.Characteristics);
            var sectionData = new byte[section.VirtualSize];
            
            // Copy raw data from file
            var copySize = Math.Min(section.SizeOfRawData, section.VirtualSize);
            Array.Copy(data, section.PointerToRawData, sectionData, 0, copySize);
            
            var region = new MemoryRegion(
                imageBase + section.VirtualAddress,
                section.VirtualSize,
                permissions,
                sectionData,
                section.Name);
                
            regions.Add(region);
        }
        
        return regions;
    }
    
    private MemoryPermissions GetSectionPermissions(uint characteristics)
    {
        var permissions = MemoryPermissions.None;
        
        if ((characteristics & 0x40000000) != 0) // IMAGE_SCN_MEM_READ
            permissions |= MemoryPermissions.Read;
            
        if ((characteristics & 0x80000000) != 0) // IMAGE_SCN_MEM_WRITE
            permissions |= MemoryPermissions.Write;
            
        if ((characteristics & 0x20000000) != 0) // IMAGE_SCN_MEM_EXECUTE
            permissions |= MemoryPermissions.Execute;
            
        // Default to read if no permissions specified
        if (permissions == MemoryPermissions.None)
            permissions = MemoryPermissions.Read;
            
        return permissions;
    }
    
    private List<Symbol> ParseExports(byte[] data, NtHeaders ntHeaders, SectionHeader[] sections)
    {
        var symbols = new List<Symbol>();
        
        // For now, just return empty list - will implement export parsing later
        // This requires parsing the PE export directory from the data directories
        
        return symbols;
    }
}

// PE format structures
internal record DosHeader
{
    public ushort e_magic;
    public ushort e_cblp;
    public ushort e_cp;
    public ushort e_crlc;
    public ushort e_cparhdr;
    public ushort e_minalloc;
    public ushort e_maxalloc;
    public ushort e_ss;
    public ushort e_sp;
    public ushort e_csum;
    public ushort e_ip;
    public ushort e_cs;
    public ushort e_lfarlc;
    public ushort e_ovno;
    public uint e_lfanew;
}

internal record NtHeaders
{
    public ushort Machine;
    public ushort NumberOfSections;
    public uint TimeDateStamp;
    public uint PointerToSymbolTable;
    public uint NumberOfSymbols;
    public ushort SizeOfOptionalHeader;
    public ushort Characteristics;
    public uint AddressOfEntryPoint;
    public ulong ImageBase;
}

internal record SectionHeader
{
    public string Name = string.Empty;
    public uint VirtualSize;
    public uint VirtualAddress;
    public uint SizeOfRawData;
    public uint PointerToRawData;
    public uint PointerToRelocations;
    public uint PointerToLinenumbers;
    public ushort NumberOfRelocations;
    public ushort NumberOfLinenumbers;
    public uint Characteristics;
}