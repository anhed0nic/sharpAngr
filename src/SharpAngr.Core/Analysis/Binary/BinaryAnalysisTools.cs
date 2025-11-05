using System.Text;
using System.Text.RegularExpressions;
using SharpAngr.Core.Loading;
using SharpAngr.Core.Common;

namespace SharpAngr.Core.Analysis.Binary;

/// <summary>
/// Comprehensive binary analysis tools for extracting insights from binary files
/// including entropy analysis, string extraction, import/export analysis, and signature matching.
/// </summary>
public class BinaryAnalysisTools
{
    private readonly LoadedBinary _binary;
    private readonly Dictionary<string, ISignatureMatcher> _signatureMatchers;
    private readonly StringExtractor _stringExtractor;
    private readonly EntropyAnalyzer _entropyAnalyzer;
    private readonly ImportExportAnalyzer _importExportAnalyzer;
    
    public BinaryAnalysisTools(LoadedBinary binary)
    {
        _binary = binary;
        _signatureMatchers = new Dictionary<string, ISignatureMatcher>();
        _stringExtractor = new StringExtractor();
        _entropyAnalyzer = new EntropyAnalyzer();
        _importExportAnalyzer = new ImportExportAnalyzer();
        
        InitializeSignatureMatchers();
    }
    
    /// <summary>
    /// Perform comprehensive binary analysis
    /// </summary>
    public BinaryAnalysisResult Analyze()
    {
        var result = new BinaryAnalysisResult(_binary.Name);
        
        // Entropy analysis for packed/encrypted sections detection
        result.EntropyAnalysis = AnalyzeEntropy();
        
        // String extraction for human-readable content
        result.StringAnalysis = ExtractStrings();
        
        // Import/Export analysis for API usage patterns
        result.ImportExportAnalysis = AnalyzeImportsExports();
        
        // Signature matching for known patterns/libraries
        result.SignatureMatches = PerformSignatureMatching();
        
        // Metadata extraction
        result.Metadata = ExtractMetadata();
        
        // Security analysis
        result.SecurityAnalysis = PerformSecurityAnalysis();
        
        return result;
    }
    
    private EntropyAnalysisResult AnalyzeEntropy()
    {
        var result = new EntropyAnalysisResult();
        
        foreach (var region in _binary.MemoryRegions)
        {
            var entropy = _entropyAnalyzer.CalculateEntropy(region.Data);
            var sectionAnalysis = new SectionEntropyAnalysis
            {
                SectionName = region.Name,
                Address = region.BaseAddress,
                Size = region.Size,
                Entropy = entropy,
                IsHighEntropy = entropy > 7.0, // Threshold for potential packing/encryption
                IsSuspicious = entropy > 7.5 || entropy < 1.0
            };
            
            // Detailed entropy analysis with sliding window
            sectionAnalysis.EntropyDistribution = _entropyAnalyzer.AnalyzeEntropyDistribution(region.Data);
            
            result.SectionAnalyses.Add(sectionAnalysis);
        }
        
        result.OverallEntropy = result.SectionAnalyses.Average(s => s.Entropy);
        result.HasPackedSections = result.SectionAnalyses.Any(s => s.IsHighEntropy);
        result.SuspiciousSections = result.SectionAnalyses.Where(s => s.IsSuspicious).ToList();
        
        return result;
    }
    
    private StringAnalysisResult ExtractStrings()
    {
        var result = new StringAnalysisResult();
        
        foreach (var region in _binary.MemoryRegions)
        {
            // Extract ASCII strings
            var asciiStrings = _stringExtractor.ExtractAsciiStrings(region.Data, region.BaseAddress);
            result.AsciiStrings.AddRange(asciiStrings);
            
            // Extract Unicode strings
            var unicodeStrings = _stringExtractor.ExtractUnicodeStrings(region.Data, region.BaseAddress);
            result.UnicodeStrings.AddRange(unicodeStrings);
            
            // Extract potential URLs, file paths, registry keys
            var urlStrings = _stringExtractor.ExtractUrls(region.Data, region.BaseAddress);
            result.UrlStrings.AddRange(urlStrings);
            
            var pathStrings = _stringExtractor.ExtractFilePaths(region.Data, region.BaseAddress);
            result.FilePathStrings.AddRange(pathStrings);
            
            var regKeyStrings = _stringExtractor.ExtractRegistryKeys(region.Data, region.BaseAddress);
            result.RegistryKeyStrings.AddRange(regKeyStrings);
        }
        
        // Analyze string patterns
        result.StringPatterns = AnalyzeStringPatterns(result);
        result.PotentialCryptoStrings = FindCryptographicStrings(result);
        result.SuspiciousStrings = FindSuspiciousStrings(result);
        
        return result;
    }
    
    private ImportExportAnalysisResult AnalyzeImportsExports()
    {
        var result = new ImportExportAnalysisResult();
        
        // Analyze imports
        result.ImportedFunctions = _importExportAnalyzer.AnalyzeImports(_binary);
        result.ImportedLibraries = result.ImportedFunctions
            .GroupBy(f => f.LibraryName)
            .ToDictionary(g => g.Key, g => g.ToList());
        
        // Analyze exports
        result.ExportedFunctions = _importExportAnalyzer.AnalyzeExports(_binary);
        
        // Categorize imports by functionality
        result.CategorizedImports = CategorizeImports(result.ImportedFunctions);
        
        // Detect suspicious API usage patterns
        result.SuspiciousApiPatterns = DetectSuspiciousApiPatterns(result.ImportedFunctions);
        
        // Calculate import complexity metrics
        result.ImportComplexity = CalculateImportComplexity(result);
        
        return result;
    }
    
    private List<SignatureMatch> PerformSignatureMatching()
    {
        var matches = new List<SignatureMatch>();
        
        foreach (var matcher in _signatureMatchers.Values)
        {
            foreach (var region in _binary.MemoryRegions)
            {
                var regionMatches = matcher.FindMatches(region.Data, region.BaseAddress);
                matches.AddRange(regionMatches);
            }
        }
        
        return matches.OrderByDescending(m => m.Confidence).ToList();
    }
    
    private BinaryMetadata ExtractMetadata()
    {
        var metadata = new BinaryMetadata
        {
            FileName = _binary.Name,
            FilePath = _binary.FilePath,
            FileSize = _binary.MemoryRegions.Sum(r => (long)r.Size),
            Architecture = _binary.Architecture.Name,
            EntryPoint = _binary.EntryPoint,
            BaseAddress = _binary.BaseAddress,
            SectionCount = _binary.MemoryRegions.Count,
            HasDebugInfo = HasDebugInformation(),
            IsPackedBinary = DeterminePacking(),
            CompilerSignature = DetectCompiler(),
            BuildTimestamp = ExtractBuildTimestamp(),
            Checksum = CalculateChecksum()
        };
        
        return metadata;
    }
    
    private SecurityAnalysisResult PerformSecurityAnalysis()
    {
        var result = new SecurityAnalysisResult();
        
        // Check for common security features
        result.HasAslr = CheckAslrSupport();
        result.HasDep = CheckDepSupport();
        result.HasStackCanary = CheckStackCanaryProtection();
        result.HasSafeseh = CheckSafeSehSupport();
        result.HasCfg = CheckCfgSupport();
        
        // Analyze for potential vulnerabilities
        result.PotentialVulnerabilities = ScanForVulnerabilities();
        
        // Check for obfuscation techniques
        result.ObfuscationTechniques = DetectObfuscationTechniques();
        
        // Anti-analysis techniques
        result.AntiAnalysisTechniques = DetectAntiAnalysisTechniques();
        
        // Calculate security score
        result.SecurityScore = CalculateSecurityScore(result);
        
        return result;
    }
    
    private void InitializeSignatureMatchers()
    {
        _signatureMatchers["yara"] = new YaraSignatureMatcher();
        _signatureMatchers["peid"] = new PeidSignatureMatcher();
        _signatureMatchers["crypto"] = new CryptoSignatureMatcher();
        _signatureMatchers["malware"] = new MalwareSignatureMatcher();
        _signatureMatchers["compiler"] = new CompilerSignatureMatcher();
    }
    
    private List<StringPattern> AnalyzeStringPatterns(StringAnalysisResult stringResult)
    {
        var patterns = new List<StringPattern>();
        
        // Analyze all strings for common patterns
        var allStrings = stringResult.AsciiStrings.Concat(stringResult.UnicodeStrings).ToList();
        
        // Email patterns
        var emailPattern = new Regex(@"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Z|a-z]{2,}\b");
        var emailMatches = allStrings.Where(s => emailPattern.IsMatch(s.Content)).ToList();
        if (emailMatches.Any())
        {
            patterns.Add(new StringPattern("Email", emailMatches.Count, emailMatches.Take(10).ToList()));
        }
        
        // IP address patterns
        var ipPattern = new Regex(@"\b(?:[0-9]{1,3}\.){3}[0-9]{1,3}\b");
        var ipMatches = allStrings.Where(s => ipPattern.IsMatch(s.Content)).ToList();
        if (ipMatches.Any())
        {
            patterns.Add(new StringPattern("IP Address", ipMatches.Count, ipMatches.Take(10).ToList()));
        }
        
        // Base64 patterns
        var base64Pattern = new Regex(@"^[A-Za-z0-9+/]*={0,2}$");
        var base64Matches = allStrings.Where(s => s.Content.Length > 20 && base64Pattern.IsMatch(s.Content)).ToList();
        if (base64Matches.Any())
        {
            patterns.Add(new StringPattern("Base64", base64Matches.Count, base64Matches.Take(10).ToList()));
        }
        
        return patterns;
    }
    
    private List<ExtractedString> FindCryptographicStrings(StringAnalysisResult stringResult)
    {
        var cryptoStrings = new List<ExtractedString>();
        var allStrings = stringResult.AsciiStrings.Concat(stringResult.UnicodeStrings).ToList();
        
        var cryptoKeywords = new[] { "aes", "des", "rsa", "sha", "md5", "crypto", "cipher", "encrypt", "decrypt", "key", "hash" };
        
        foreach (var str in allStrings)
        {
            if (cryptoKeywords.Any(keyword => str.Content.ToLowerInvariant().Contains(keyword)))
            {
                cryptoStrings.Add(str);
            }
        }
        
        return cryptoStrings;
    }
    
    private List<ExtractedString> FindSuspiciousStrings(StringAnalysisResult stringResult)
    {
        var suspiciousStrings = new List<ExtractedString>();
        var allStrings = stringResult.AsciiStrings.Concat(stringResult.UnicodeStrings).ToList();
        
        var suspiciousKeywords = new[] { "keylog", "backdoor", "trojan", "virus", "malware", "payload", "shellcode", "exploit" };
        
        foreach (var str in allStrings)
        {
            if (suspiciousKeywords.Any(keyword => str.Content.ToLowerInvariant().Contains(keyword)))
            {
                suspiciousStrings.Add(str);
            }
        }
        
        return suspiciousStrings;
    }
    
    private Dictionary<string, List<ImportedFunction>> CategorizeImports(List<ImportedFunction> imports)
    {
        var categories = new Dictionary<string, List<ImportedFunction>>();
        
        var categoryMap = new Dictionary<string, string[]>
        {
            ["File Operations"] = new[] { "CreateFile", "ReadFile", "WriteFile", "DeleteFile", "CopyFile", "MoveFile" },
            ["Registry Operations"] = new[] { "RegOpenKey", "RegQueryValue", "RegSetValue", "RegDeleteKey", "RegCreateKey" },
            ["Network Operations"] = new[] { "connect", "send", "recv", "WSAStartup", "socket", "bind", "listen" },
            ["Process Operations"] = new[] { "CreateProcess", "OpenProcess", "TerminateProcess", "GetCurrentProcess" },
            ["Memory Operations"] = new[] { "VirtualAlloc", "VirtualProtect", "HeapAlloc", "malloc", "free" },
            ["Cryptography"] = new[] { "CryptEncrypt", "CryptDecrypt", "CryptGenKey", "CryptAcquireContext" },
            ["System Information"] = new[] { "GetSystemInfo", "GetVersionEx", "GetComputerName", "GetUserName" }
        };
        
        foreach (var category in categoryMap)
        {
            var categoryImports = imports.Where(imp => 
                category.Value.Any(func => imp.FunctionName.Contains(func, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            
            if (categoryImports.Any())
            {
                categories[category.Key] = categoryImports;
            }
        }
        
        return categories;
    }
    
    private List<SuspiciousApiPattern> DetectSuspiciousApiPatterns(List<ImportedFunction> imports)
    {
        var patterns = new List<SuspiciousApiPattern>();
        var functionNames = imports.Select(i => i.FunctionName.ToLowerInvariant()).ToHashSet();
        
        // Pattern: Keylogging capabilities
        var keylogFunctions = new[] { "gethookproc", "setwindowshook", "getkeystate", "getasynckeystate" };
        if (keylogFunctions.Any(f => functionNames.Contains(f)))
        {
            patterns.Add(new SuspiciousApiPattern("Keylogging", 
                imports.Where(i => keylogFunctions.Contains(i.FunctionName.ToLowerInvariant())).ToList(),
                0.8));
        }
        
        // Pattern: Code injection capabilities
        var injectionFunctions = new[] { "createremotethread", "writeprocessmemory", "virtualprotect", "loadlibrary" };
        if (injectionFunctions.Count(f => functionNames.Contains(f)) >= 2)
        {
            patterns.Add(new SuspiciousApiPattern("Code Injection",
                imports.Where(i => injectionFunctions.Contains(i.FunctionName.ToLowerInvariant())).ToList(),
                0.9));
        }
        
        // Pattern: Anti-debugging capabilities
        var debugFunctions = new[] { "isdebuggerpresent", "checkremovedebuggerport", "outputdebugstring" };
        if (debugFunctions.Any(f => functionNames.Contains(f)))
        {
            patterns.Add(new SuspiciousApiPattern("Anti-Debugging",
                imports.Where(i => debugFunctions.Contains(i.FunctionName.ToLowerInvariant())).ToList(),
                0.7));
        }
        
        return patterns;
    }
    
    private ImportComplexityMetrics CalculateImportComplexity(ImportExportAnalysisResult importResult)
    {
        return new ImportComplexityMetrics
        {
            TotalImports = importResult.ImportedFunctions.Count,
            UniqueLibraries = importResult.ImportedLibraries.Count,
            AverageImportsPerLibrary = importResult.ImportedLibraries.Any() ? 
                (double)importResult.ImportedFunctions.Count / importResult.ImportedLibraries.Count : 0,
            ComplexityScore = CalculateComplexityScore(importResult),
            DiversityIndex = CalculateDiversityIndex(importResult)
        };
    }
    
    private double CalculateComplexityScore(ImportExportAnalysisResult importResult)
    {
        // Complex scoring based on number of imports, categories, and suspicious patterns
        var baseScore = Math.Log10(importResult.ImportedFunctions.Count + 1) * 10;
        var categoryBonus = importResult.CategorizedImports.Count * 5;
        var suspiciousPenalty = importResult.SuspiciousApiPatterns.Sum(p => p.Confidence * 10);
        
        return Math.Max(0, baseScore + categoryBonus - suspiciousPenalty);
    }
    
    private double CalculateDiversityIndex(ImportExportAnalysisResult importResult)
    {
        if (!importResult.ImportedLibraries.Any()) return 0;
        
        var total = importResult.ImportedFunctions.Count;
        var diversitySum = importResult.ImportedLibraries.Values
            .Select(functions => (double)functions.Count / total)
            .Sum(p => -p * Math.Log2(p));
        
        return diversitySum;
    }
    
    // Helper methods for metadata and security analysis
    
    private bool HasDebugInformation()
    {
        // Check for debug sections or symbols
        return _binary.MemoryRegions.Any(r => r.Name.Contains("debug", StringComparison.OrdinalIgnoreCase));
    }
    
    private bool DeterminePacking()
    {
        // Simple heuristic: high entropy in executable sections
        var executableSections = _binary.MemoryRegions
            .Where(r => r.Permissions.HasFlag(MemoryPermissions.Execute));
        
        return executableSections.Any(section => 
            _entropyAnalyzer.CalculateEntropy(section.Data) > 7.0);
    }
    
    private string? DetectCompiler()
    {
        // Look for compiler signatures in the binary
        foreach (var matcher in _signatureMatchers.Values)
        {
            var matches = matcher.FindMatches(_binary.MemoryRegions.First().Data, _binary.BaseAddress);
            var compilerMatch = matches.FirstOrDefault(m => m.Category == "Compiler");
            if (compilerMatch != null)
            {
                return compilerMatch.SignatureName;
            }
        }
        
        return null;
    }
    
    private DateTime? ExtractBuildTimestamp()
    {
        // This would require parsing PE headers or other format-specific structures
        // Simplified implementation
        return null;
    }
    
    private string CalculateChecksum()
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var allData = _binary.MemoryRegions.SelectMany(r => r.Data).ToArray();
        var hash = sha256.ComputeHash(allData);
        return Convert.ToHexString(hash);
    }
    
    private bool CheckAslrSupport()
    {
        // Check binary characteristics for ASLR support
        // This would require format-specific parsing
        return false; // Simplified
    }
    
    private bool CheckDepSupport()
    {
        // Check for DEP/NX bit support
        return false; // Simplified
    }
    
    private bool CheckStackCanaryProtection()
    {
        // Look for stack protection symbols or patterns
        return false; // Simplified
    }
    
    private bool CheckSafeSehSupport()
    {
        // Check for Safe SEH support in PE files
        return false; // Simplified
    }
    
    private bool CheckCfgSupport()
    {
        // Check for Control Flow Guard support
        return false; // Simplified
    }
    
    private List<SecurityVulnerability> ScanForVulnerabilities()
    {
        var vulnerabilities = new List<SecurityVulnerability>();
        
        // Simple vulnerability patterns
        var stringResult = ExtractStrings();
        var allStrings = stringResult.AsciiStrings.Concat(stringResult.UnicodeStrings);
        
        // Check for format string vulnerabilities
        var formatStringPatterns = new[] { "%s", "%d", "%x", "%n" };
        if (allStrings.Any(s => formatStringPatterns.Any(p => s.Content.Contains(p))))
        {
            vulnerabilities.Add(new SecurityVulnerability("Potential Format String Vulnerability", 
                "Found format string specifiers", 0.6));
        }
        
        // Check for buffer overflow indicators
        var bufferFunctions = new[] { "strcpy", "strcat", "sprintf", "gets" };
        var imports = _importExportAnalyzer.AnalyzeImports(_binary);
        if (imports.Any(i => bufferFunctions.Contains(i.FunctionName, StringComparer.OrdinalIgnoreCase)))
        {
            vulnerabilities.Add(new SecurityVulnerability("Potential Buffer Overflow", 
                "Uses unsafe string functions", 0.7));
        }
        
        return vulnerabilities;
    }
    
    private List<string> DetectObfuscationTechniques()
    {
        var techniques = new List<string>();
        
        // High entropy suggests packing/encryption
        var entropyResult = AnalyzeEntropy();
        if (entropyResult.HasPackedSections)
        {
            techniques.Add("Packing/Compression");
        }
        
        // Many small functions might indicate control flow obfuscation
        var imports = _importExportAnalyzer.AnalyzeImports(_binary);
        if (imports.Count > 100)
        {
            techniques.Add("Control Flow Obfuscation");
        }
        
        return techniques;
    }
    
    private List<string> DetectAntiAnalysisTechniques()
    {
        var techniques = new List<string>();
        
        var imports = _importExportAnalyzer.AnalyzeImports(_binary);
        var functionNames = imports.Select(i => i.FunctionName.ToLowerInvariant()).ToHashSet();
        
        // Anti-debugging
        if (functionNames.Any(f => f.Contains("debug")))
        {
            techniques.Add("Anti-Debugging");
        }
        
        // VM detection
        var vmFunctions = new[] { "cpuid", "rdtsc", "querysysteminformation" };
        if (vmFunctions.Any(f => functionNames.Contains(f)))
        {
            techniques.Add("VM Detection");
        }
        
        return techniques;
    }
    
    private double CalculateSecurityScore(SecurityAnalysisResult result)
    {
        double score = 0;
        
        // Positive security features
        if (result.HasAslr) score += 20;
        if (result.HasDep) score += 20;
        if (result.HasStackCanary) score += 15;
        if (result.HasSafeseh) score += 10;
        if (result.HasCfg) score += 10;
        
        // Negative factors
        score -= result.PotentialVulnerabilities.Sum(v => v.Severity * 10);
        score -= result.ObfuscationTechniques.Count * 5;
        score -= result.AntiAnalysisTechniques.Count * 5;
        
        return Math.Max(0, Math.Min(100, score));
    }
}