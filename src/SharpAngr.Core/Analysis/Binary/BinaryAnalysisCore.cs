using System.Text;
using System.Text.RegularExpressions;
using System.Numerics;
using SharpAngr.Core.Loading;

namespace SharpAngr.Core.Analysis.Binary;

/// <summary>
/// String extractor for finding and analyzing strings in binary data
/// </summary>
public class StringExtractor
{
    private const int MinStringLength = 4;
    
    public List<ExtractedString> ExtractAsciiStrings(byte[] data, BigInteger baseAddress)
    {
        var strings = new List<ExtractedString>();
        var currentString = new StringBuilder();
        var startOffset = 0;
        
        for (int i = 0; i < data.Length; i++)
        {
            var b = data[i];
            
            if (IsPrintableAscii(b))
            {
                if (currentString.Length == 0)
                    startOffset = i;
                currentString.Append((char)b);
            }
            else
            {
                if (currentString.Length >= MinStringLength)
                {
                    strings.Add(new ExtractedString
                    {
                        Content = currentString.ToString(),
                        Address = baseAddress + startOffset,
                        Length = currentString.Length,
                        Type = StringType.Ascii,
                        Encoding = Encoding.ASCII
                    });
                }
                currentString.Clear();
            }
        }
        
        // Handle string at end of data
        if (currentString.Length >= MinStringLength)
        {
            strings.Add(new ExtractedString
            {
                Content = currentString.ToString(),
                Address = baseAddress + startOffset,
                Length = currentString.Length,
                Type = StringType.Ascii,
                Encoding = Encoding.ASCII
            });
        }
        
        return strings;
    }
    
    public List<ExtractedString> ExtractUnicodeStrings(byte[] data, BigInteger baseAddress)
    {
        var strings = new List<ExtractedString>();
        var currentString = new StringBuilder();
        var startOffset = 0;
        
        for (int i = 0; i < data.Length - 1; i += 2)
        {
            var b1 = data[i];
            var b2 = data[i + 1];
            
            // Little-endian UTF-16
            var ch = (char)(b1 | (b2 << 8));
            
            if (IsPrintableUnicode(ch))
            {
                if (currentString.Length == 0)
                    startOffset = i;
                currentString.Append(ch);
            }
            else
            {
                if (currentString.Length >= MinStringLength)
                {
                    strings.Add(new ExtractedString
                    {
                        Content = currentString.ToString(),
                        Address = baseAddress + startOffset,
                        Length = currentString.Length * 2,
                        Type = StringType.Unicode,
                        Encoding = Encoding.Unicode
                    });
                }
                currentString.Clear();
            }
        }
        
        return strings;
    }
    
    public List<ExtractedString> ExtractUrls(byte[] data, BigInteger baseAddress)
    {
        var allStrings = ExtractAsciiStrings(data, baseAddress)
            .Concat(ExtractUnicodeStrings(data, baseAddress));
        
        var urlPattern = new Regex(@"https?://[^\s<>""']+|ftp://[^\s<>""']+", RegexOptions.IgnoreCase);
        var urls = new List<ExtractedString>();
        
        foreach (var str in allStrings)
        {
            var matches = urlPattern.Matches(str.Content);
            foreach (Match match in matches)
            {
                urls.Add(new ExtractedString
                {
                    Content = match.Value,
                    Address = str.Address + match.Index,
                    Length = match.Length,
                    Type = StringType.Url,
                    Encoding = str.Encoding
                });
            }
        }
        
        return urls;
    }
    
    public List<ExtractedString> ExtractFilePaths(byte[] data, BigInteger baseAddress)
    {
        var allStrings = ExtractAsciiStrings(data, baseAddress)
            .Concat(ExtractUnicodeStrings(data, baseAddress));
        
        var pathPattern = new Regex(@"[A-Za-z]:\\[^<>:""|?*\s]+|/[^<>:""|?*\s]+", RegexOptions.IgnoreCase);
        var paths = new List<ExtractedString>();
        
        foreach (var str in allStrings)
        {
            var matches = pathPattern.Matches(str.Content);
            foreach (Match match in matches)
            {
                paths.Add(new ExtractedString
                {
                    Content = match.Value,
                    Address = str.Address + match.Index,
                    Length = match.Length,
                    Type = StringType.FilePath,
                    Encoding = str.Encoding
                });
            }
        }
        
        return paths;
    }
    
    public List<ExtractedString> ExtractRegistryKeys(byte[] data, BigInteger baseAddress)
    {
        var allStrings = ExtractAsciiStrings(data, baseAddress)
            .Concat(ExtractUnicodeStrings(data, baseAddress));
        
        var regPattern = new Regex(@"HKEY_[A-Z_]+\\[^<>:""|?*\s]+", RegexOptions.IgnoreCase);
        var regKeys = new List<ExtractedString>();
        
        foreach (var str in allStrings)
        {
            var matches = regPattern.Matches(str.Content);
            foreach (Match match in matches)
            {
                regKeys.Add(new ExtractedString
                {
                    Content = match.Value,
                    Address = str.Address + match.Index,
                    Length = match.Length,
                    Type = StringType.RegistryKey,
                    Encoding = str.Encoding
                });
            }
        }
        
        return regKeys;
    }
    
    private bool IsPrintableAscii(byte b)
    {
        return b >= 32 && b <= 126;
    }
    
    private bool IsPrintableUnicode(char c)
    {
        return char.IsControl(c) == false && c != '\0' && c < 256;
    }
}

/// <summary>
/// Entropy analyzer for detecting packed or encrypted sections
/// </summary>
public class EntropyAnalyzer
{
    public double CalculateEntropy(byte[] data)
    {
        if (data.Length == 0) return 0;
        
        var frequency = new int[256];
        foreach (var b in data)
        {
            frequency[b]++;
        }
        
        double entropy = 0;
        double length = data.Length;
        
        for (int i = 0; i < 256; i++)
        {
            if (frequency[i] > 0)
            {
                double p = frequency[i] / length;
                entropy -= p * Math.Log2(p);
            }
        }
        
        return entropy;
    }
    
    public EntropyDistribution AnalyzeEntropyDistribution(byte[] data, int windowSize = 1024)
    {
        var distribution = new EntropyDistribution();
        var entropies = new List<double>();
        
        for (int i = 0; i <= data.Length - windowSize; i += windowSize / 2)
        {
            var window = data.Skip(i).Take(windowSize).ToArray();
            var entropy = CalculateEntropy(window);
            entropies.Add(entropy);
        }
        
        // Handle case where data is smaller than window size
        if (entropies.Count == 0 && data.Length > 0)
        {
            entropies.Add(CalculateEntropy(data));
        }
        
        distribution.WindowSize = windowSize;
        distribution.Values = entropies;
        distribution.Mean = entropies.Count > 0 ? entropies.Average() : 0.0;
        distribution.StandardDeviation = entropies.Count > 0 ? CalculateStandardDeviation(entropies, distribution.Mean) : 0.0;
        distribution.Variance = Math.Pow(distribution.StandardDeviation, 2);
        distribution.HighEntropyWindows = entropies.Count(e => e > 7.0);
        distribution.LowEntropyWindows = entropies.Count(e => e < 2.0);
        
        return distribution;
    }
    
    private double CalculateStandardDeviation(List<double> values, double mean)
    {
        if (values.Count <= 1) return 0;
        
        var sumSquaredDeviations = values.Sum(v => Math.Pow(v - mean, 2));
        return Math.Sqrt(sumSquaredDeviations / (values.Count - 1));
    }
}

/// <summary>
/// Import/Export analyzer for API usage analysis
/// </summary>
public class ImportExportAnalyzer
{
    public List<ImportedFunction> AnalyzeImports(LoadedBinary binary)
    {
        var imports = new List<ImportedFunction>();
        
        // This would require format-specific parsing (PE, ELF, Mach-O)
        // For now, return empty list - would be implemented based on binary format
        
        return imports;
    }
    
    public List<ExportedFunction> AnalyzeExports(LoadedBinary binary)
    {
        var exports = new List<ExportedFunction>();
        
        // Convert the binary's exports to our format
        foreach (var export in binary.Exports)
        {
            exports.Add(new ExportedFunction
            {
                FunctionName = export.Key,
                Address = new BigInteger(export.Value),
                Ordinal = null // Would need to parse from format
            });
        }
        
        return exports;
    }
}

// Data structures for binary analysis results

public class BinaryAnalysisResult
{
    public string FileName { get; }
    public EntropyAnalysisResult EntropyAnalysis { get; set; } = new();
    public StringAnalysisResult StringAnalysis { get; set; } = new();
    public ImportExportAnalysisResult ImportExportAnalysis { get; set; } = new();
    public List<SignatureMatch> SignatureMatches { get; set; } = new();
    public BinaryMetadata Metadata { get; set; } = new();
    public SecurityAnalysisResult SecurityAnalysis { get; set; } = new();
    
    public BinaryAnalysisResult(string fileName)
    {
        FileName = fileName;
    }
}

public class EntropyAnalysisResult
{
    public List<SectionEntropyAnalysis> SectionAnalyses { get; set; } = new();
    public double OverallEntropy { get; set; }
    public bool HasPackedSections { get; set; }
    public List<SectionEntropyAnalysis> SuspiciousSections { get; set; } = new();
}

public class SectionEntropyAnalysis
{
    public string SectionName { get; set; } = "";
    public BigInteger Address { get; set; }
    public BigInteger Size { get; set; }
    public double Entropy { get; set; }
    public bool IsHighEntropy { get; set; }
    public bool IsSuspicious { get; set; }
    public EntropyDistribution EntropyDistribution { get; set; } = new();
}

public class EntropyDistribution
{
    public int WindowSize { get; set; }
    public List<double> Values { get; set; } = new();
    public double Mean { get; set; }
    public double StandardDeviation { get; set; }
    public double Variance { get; set; }
    public int HighEntropyWindows { get; set; }
    public int LowEntropyWindows { get; set; }
}

public class StringAnalysisResult
{
    public List<ExtractedString> AsciiStrings { get; set; } = new();
    public List<ExtractedString> UnicodeStrings { get; set; } = new();
    public List<ExtractedString> UrlStrings { get; set; } = new();
    public List<ExtractedString> FilePathStrings { get; set; } = new();
    public List<ExtractedString> RegistryKeyStrings { get; set; } = new();
    public List<StringPattern> StringPatterns { get; set; } = new();
    public List<ExtractedString> PotentialCryptoStrings { get; set; } = new();
    public List<ExtractedString> SuspiciousStrings { get; set; } = new();
}

public class ExtractedString
{
    public string Content { get; set; } = "";
    public BigInteger Address { get; set; }
    public int Length { get; set; }
    public StringType Type { get; set; }
    public Encoding Encoding { get; set; } = Encoding.ASCII;
}

public class StringPattern
{
    public string PatternName { get; }
    public int Count { get; }
    public List<ExtractedString> Examples { get; }
    
    public StringPattern(string patternName, int count, List<ExtractedString> examples)
    {
        PatternName = patternName;
        Count = count;
        Examples = examples;
    }
}

public class ImportExportAnalysisResult
{
    public List<ImportedFunction> ImportedFunctions { get; set; } = new();
    public Dictionary<string, List<ImportedFunction>> ImportedLibraries { get; set; } = new();
    public List<ExportedFunction> ExportedFunctions { get; set; } = new();
    public Dictionary<string, List<ImportedFunction>> CategorizedImports { get; set; } = new();
    public List<SuspiciousApiPattern> SuspiciousApiPatterns { get; set; } = new();
    public ImportComplexityMetrics ImportComplexity { get; set; } = new();
}

public class ImportedFunction
{
    public string LibraryName { get; set; } = "";
    public string FunctionName { get; set; } = "";
    public BigInteger? Address { get; set; }
    public int? Ordinal { get; set; }
}

public class ExportedFunction
{
    public string FunctionName { get; set; } = "";
    public BigInteger Address { get; set; }
    public int? Ordinal { get; set; }
}

public class SuspiciousApiPattern
{
    public string PatternName { get; }
    public List<ImportedFunction> Functions { get; }
    public double Confidence { get; }
    
    public SuspiciousApiPattern(string patternName, List<ImportedFunction> functions, double confidence)
    {
        PatternName = patternName;
        Functions = functions;
        Confidence = confidence;
    }
}

public class ImportComplexityMetrics
{
    public int TotalImports { get; set; }
    public int UniqueLibraries { get; set; }
    public double AverageImportsPerLibrary { get; set; }
    public double ComplexityScore { get; set; }
    public double DiversityIndex { get; set; }
}

public class BinaryMetadata
{
    public string FileName { get; set; } = "";
    public string FilePath { get; set; } = "";
    public long FileSize { get; set; }
    public string Architecture { get; set; } = "";
    public BigInteger EntryPoint { get; set; }
    public BigInteger BaseAddress { get; set; }
    public int SectionCount { get; set; }
    public bool HasDebugInfo { get; set; }
    public bool IsPackedBinary { get; set; }
    public string? CompilerSignature { get; set; }
    public DateTime? BuildTimestamp { get; set; }
    public string Checksum { get; set; } = "";
}

public class SecurityAnalysisResult
{
    public bool HasAslr { get; set; }
    public bool HasDep { get; set; }
    public bool HasStackCanary { get; set; }
    public bool HasSafeseh { get; set; }
    public bool HasCfg { get; set; }
    public List<SecurityVulnerability> PotentialVulnerabilities { get; set; } = new();
    public List<string> ObfuscationTechniques { get; set; } = new();
    public List<string> AntiAnalysisTechniques { get; set; } = new();
    public double SecurityScore { get; set; }
}

public class SecurityVulnerability
{
    public string Type { get; }
    public string Description { get; }
    public double Severity { get; }
    
    public SecurityVulnerability(string type, string description, double severity)
    {
        Type = type;
        Description = description;
        Severity = severity;
    }
}

// Enums

public enum StringType
{
    Ascii,
    Unicode,
    Url,
    FilePath,
    RegistryKey,
    Email,
    IpAddress,
    Base64
}