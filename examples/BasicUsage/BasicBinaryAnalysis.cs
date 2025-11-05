using SharpAngr;
using System;
using System.Linq;

namespace SharpAngr.Examples.BasicUsage;

/// <summary>
/// Simple binary analysis example showing basic SharpAngr usage.
/// This example demonstrates how to load a binary and extract basic information.
/// </summary>
public class BasicBinaryAnalysis
{
    public static async Task Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: BasicBinaryAnalysis <binary_path>");
            Console.WriteLine("Example: BasicBinaryAnalysis sample.exe");
            return;
        }

        var binaryPath = args[0];
        
        if (!File.Exists(binaryPath))
        {
            Console.WriteLine($"Error: File '{binaryPath}' not found.");
            return;
        }

        try
        {
            await AnalyzeBinary(binaryPath);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error analyzing binary: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
        }
    }

    static async Task AnalyzeBinary(string binaryPath)
    {
        Console.WriteLine("=== SharpAngr Basic Binary Analysis ===");
        Console.WriteLine($"Analyzing: {binaryPath}");
        Console.WriteLine();

        // Load the binary
        using var project = SharpAngr.Project.Load(binaryPath);

        // Display basic binary information
        DisplayBinaryInfo(project);

        // Perform control flow analysis
        await PerformControlFlowAnalysis(project);

        // Analyze imports and exports
        AnalyzeImportsExports(project);

        // Look for interesting strings
        AnalyzeStrings(project);

        Console.WriteLine("=== Analysis Complete ===");
    }

    static void DisplayBinaryInfo(Project project)
    {
        Console.WriteLine("=== Binary Information ===");
        Console.WriteLine($"File: {Path.GetFileName(project.BinaryPath)}");
        Console.WriteLine($"Format: {project.BinaryFormat}");
        Console.WriteLine($"Architecture: {project.Architecture.Name} ({project.Architecture.Bits}-bit)");
        Console.WriteLine($"Endianness: {(project.Architecture.BigEndian ? "Big" : "Little")} Endian");
        Console.WriteLine($"Entry Point: 0x{project.EntryPoint:X}");
        Console.WriteLine($"Base Address: 0x{project.BaseAddress:X}");
        Console.WriteLine($"File Size: {new FileInfo(project.BinaryPath).Length:N0} bytes");
        Console.WriteLine();

        // Display memory regions
        Console.WriteLine("Memory Regions:");
        foreach (var region in project.MemoryRegions.Take(10))
        {
            var permissions = region.Permissions.ToString().Replace(", ", "");
            Console.WriteLine($"  0x{region.StartAddress:X8} - 0x{region.EndAddress:X8} " +
                            $"({region.Size:N0} bytes) [{permissions}] {region.Name}");
        }
        
        if (project.MemoryRegions.Count > 10)
        {
            Console.WriteLine($"  ... and {project.MemoryRegions.Count - 10} more regions");
        }
        Console.WriteLine();
    }

    static async Task PerformControlFlowAnalysis(Project project)
    {
        Console.WriteLine("=== Control Flow Analysis ===");
        
        // Generate CFG
        var cfg = project.Analyses.CFGFast();
        
        Console.WriteLine($"Functions discovered: {cfg.Functions.Count}");
        Console.WriteLine($"Basic blocks discovered: {cfg.BasicBlocks.Count}");
        Console.WriteLine();

        // Display top 10 largest functions
        var topFunctions = cfg.Functions.Values
            .OrderByDescending(f => f.Size)
            .Take(10);

        Console.WriteLine("Largest Functions:");
        foreach (var function in topFunctions)
        {
            var name = function.Name ?? $"sub_{function.Address:X}";
            Console.WriteLine($"  0x{function.Address:X8}: {name}");
            Console.WriteLine($"    Size: {function.Size} bytes");
            Console.WriteLine($"    Basic blocks: {function.BasicBlocks.Count}");
            Console.WriteLine($"    Call sites: {function.CallSites.Count}");
            
            if (function.CalledFunctions.Any())
            {
                Console.WriteLine($"    Calls {function.CalledFunctions.Count} other functions");
            }
            Console.WriteLine();
        }

        // Analyze entry function in detail
        var entryFunction = cfg.GetFunction(project.EntryPoint);
        if (entryFunction != null)
        {
            Console.WriteLine("Entry Function Analysis:");
            Console.WriteLine($"  Address: 0x{entryFunction.Address:X}");
            Console.WriteLine($"  Name: {entryFunction.Name ?? "main"}");
            Console.WriteLine($"  Basic blocks: {entryFunction.BasicBlocks.Count}");
            
            // Show first few instructions
            var instructions = entryFunction.GetInstructions().Take(10);
            Console.WriteLine("  First instructions:");
            foreach (var instr in instructions)
            {
                Console.WriteLine($"    0x{instr.Address:X}: {instr.Mnemonic} {instr.Operands}");
            }
            Console.WriteLine();
        }
    }

    static void AnalyzeImportsExports(Project project)
    {
        Console.WriteLine("=== Imports and Exports ===");
        
        // Display imports
        if (project.Imports.Any())
        {
            Console.WriteLine($"Imported functions: {project.Imports.Count}");
            var topImports = project.Imports.Take(15);
            foreach (var import in topImports)
            {
                Console.WriteLine($"  {import.Key} @ 0x{import.Value:X}");
            }
            if (project.Imports.Count > 15)
            {
                Console.WriteLine($"  ... and {project.Imports.Count - 15} more imports");
            }
        }
        else
        {
            Console.WriteLine("No imports found (likely a statically linked binary)");
        }
        Console.WriteLine();

        // Display exports
        if (project.Exports.Any())
        {
            Console.WriteLine($"Exported functions: {project.Exports.Count}");
            var topExports = project.Exports.Take(10);
            foreach (var export in topExports)
            {
                Console.WriteLine($"  {export.Key} @ 0x{export.Value:X}");
            }
            if (project.Exports.Count > 10)
            {
                Console.WriteLine($"  ... and {project.Exports.Count - 10} more exports");
            }
        }
        else
        {
            Console.WriteLine("No exports found");
        }
        Console.WriteLine();
    }

    static void AnalyzeStrings(Project project)
    {
        Console.WriteLine("=== String Analysis ===");
        
        // Extract strings from readable memory regions
        var strings = new List<(ulong Address, string Value)>();
        
        foreach (var region in project.MemoryRegions)
        {
            if (region.Permissions.HasFlag(MemoryPermissions.Read) && 
                !region.Permissions.HasFlag(MemoryPermissions.Execute))
            {
                var extractedStrings = ExtractStringsFromMemory(region);
                strings.AddRange(extractedStrings);
            }
        }

        if (strings.Any())
        {
            var interestingStrings = strings
                .Where(s => s.Value.Length >= 4 && IsInterestingString(s.Value))
                .OrderByDescending(s => s.Value.Length)
                .Take(20);

            Console.WriteLine($"Found {strings.Count} strings, showing {interestingStrings.Count()} interesting ones:");
            
            foreach (var (address, value) in interestingStrings)
            {
                var displayValue = value.Length > 50 ? value.Substring(0, 47) + "..." : value;
                Console.WriteLine($"  0x{address:X}: \"{displayValue}\"");
            }
        }
        else
        {
            Console.WriteLine("No readable strings found");
        }
        Console.WriteLine();
    }

    static List<(ulong Address, string Value)> ExtractStringsFromMemory(MemoryRegion region)
    {
        var strings = new List<(ulong, string)>();
        var data = region.Data;
        var currentString = new List<byte>();
        var startAddress = region.StartAddress;

        for (int i = 0; i < data.Length; i++)
        {
            byte b = data[i];
            
            // Check for printable ASCII characters
            if (b >= 32 && b <= 126)
            {
                currentString.Add(b);
            }
            else if (b == 0 && currentString.Count >= 4) // Null terminator
            {
                var stringValue = System.Text.Encoding.ASCII.GetString(currentString.ToArray());
                var stringAddress = startAddress + (ulong)(i - currentString.Count);
                strings.Add((stringAddress, stringValue));
                currentString.Clear();
            }
            else
            {
                currentString.Clear();
            }
        }

        return strings;
    }

    static bool IsInterestingString(string value)
    {
        // Filter for potentially interesting strings
        var lowerValue = value.ToLowerInvariant();
        
        // Skip common noise
        if (lowerValue.All(c => c == ' ' || c == '\t'))
            return false;
            
        // Look for potentially interesting content
        var interestingPatterns = new[]
        {
            "http", "https", "ftp", "file://",  // URLs
            ".exe", ".dll", ".sys", ".bat",     // File extensions
            "password", "pass", "key", "secret", // Security-related
            "error", "fail", "success",         // Error messages
            "temp", "tmp", "log",              // File paths
            "registry", "reg", "hkey",         // Registry
            "kernel", "driver", "service",     // System components
            "malloc", "free", "printf"         // C runtime functions
        };

        return interestingPatterns.Any(pattern => lowerValue.Contains(pattern)) ||
               value.Contains("\\") || value.Contains("/") || // Paths
               value.Contains("@") ||                         // Email-like
               (value.Length > 10 && value.Any(char.IsUpper) && value.Any(char.IsLower)); // Mixed case
    }
}

// Supporting classes for the example
public static class ProjectExtensions
{
    public static void PrintSummary(this Project project)
    {
        Console.WriteLine($"Binary: {Path.GetFileName(project.BinaryPath)}");
        Console.WriteLine($"Architecture: {project.Architecture.Name}");
        Console.WriteLine($"Entry Point: 0x{project.EntryPoint:X}");
        Console.WriteLine($"Imports: {project.Imports.Count}");
        Console.WriteLine($"Exports: {project.Exports.Count}");
        Console.WriteLine($"Memory Regions: {project.MemoryRegions.Count}");
    }
}