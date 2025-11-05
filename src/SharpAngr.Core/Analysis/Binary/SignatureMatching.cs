using System.Numerics;
using System.Text.RegularExpressions;
using SharpAngr.Core.Loading;

namespace SharpAngr.Core.Analysis.Binary;

/// <summary>
/// Interface for signature matching implementations
/// </summary>
public interface ISignatureMatcher
{
    List<SignatureMatch> FindMatches(byte[] data, BigInteger baseAddress);
    string MatcherName { get; }
    string Version { get; }
}

/// <summary>
/// Represents a signature match result
/// </summary>
public class SignatureMatch
{
    public string MatcherName { get; set; } = "";
    public string SignatureName { get; set; } = "";
    public string Category { get; set; } = "";
    public BigInteger Address { get; set; }
    public int Length { get; set; }
    public double Confidence { get; set; }
    public string Description { get; set; } = "";
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// YARA-style signature matcher for pattern detection
/// </summary>
public class YaraSignatureMatcher : ISignatureMatcher
{
    public string MatcherName => "YARA";
    public string Version => "1.0";
    
    private readonly List<YaraRule> _rules;
    
    public YaraSignatureMatcher()
    {
        _rules = InitializeRules();
    }
    
    public List<SignatureMatch> FindMatches(byte[] data, BigInteger baseAddress)
    {
        var matches = new List<SignatureMatch>();
        
        foreach (var rule in _rules)
        {
            var ruleMatches = FindRuleMatches(data, baseAddress, rule);
            matches.AddRange(ruleMatches);
        }
        
        return matches;
    }
    
    private List<SignatureMatch> FindRuleMatches(byte[] data, BigInteger baseAddress, YaraRule rule)
    {
        var matches = new List<SignatureMatch>();
        
        foreach (var pattern in rule.Patterns)
        {
            var patternMatches = FindPatternMatches(data, baseAddress, pattern, rule);
            matches.AddRange(patternMatches);
        }
        
        return matches;
    }
    
    private List<SignatureMatch> FindPatternMatches(byte[] data, BigInteger baseAddress, 
        YaraPattern pattern, YaraRule rule)
    {
        var matches = new List<SignatureMatch>();
        
        if (pattern.IsHexPattern)
        {
            var hexMatches = FindHexPattern(data, pattern.HexBytes);
            foreach (var offset in hexMatches)
            {
                matches.Add(new SignatureMatch
                {
                    MatcherName = MatcherName,
                    SignatureName = rule.Name,
                    Category = rule.Category,
                    Address = baseAddress + offset,
                    Length = pattern.HexBytes.Length,
                    Confidence = rule.Confidence,
                    Description = rule.Description
                });
            }
        }
        else if (pattern.IsStringPattern)
        {
            var stringMatches = FindStringPattern(data, pattern.StringValue);
            foreach (var offset in stringMatches)
            {
                matches.Add(new SignatureMatch
                {
                    MatcherName = MatcherName,
                    SignatureName = rule.Name,
                    Category = rule.Category,
                    Address = baseAddress + offset,
                    Length = pattern.StringValue.Length,
                    Confidence = rule.Confidence,
                    Description = rule.Description
                });
            }
        }
        
        return matches;
    }
    
    private List<int> FindHexPattern(byte[] data, byte[] pattern)
    {
        var matches = new List<int>();
        
        for (int i = 0; i <= data.Length - pattern.Length; i++)
        {
            bool match = true;
            for (int j = 0; j < pattern.Length; j++)
            {
                if (data[i + j] != pattern[j])
                {
                    match = false;
                    break;
                }
            }
            
            if (match)
            {
                matches.Add(i);
            }
        }
        
        return matches;
    }
    
    private List<int> FindStringPattern(byte[] data, string pattern)
    {
        var matches = new List<int>();
        var patternBytes = System.Text.Encoding.ASCII.GetBytes(pattern);
        
        return FindHexPattern(data, patternBytes);
    }
    
    private List<YaraRule> InitializeRules()
    {
        return new List<YaraRule>
        {
            new YaraRule
            {
                Name = "UPX_Packer",
                Category = "Packer",
                Description = "UPX executable packer",
                Confidence = 0.9,
                Patterns = new List<YaraPattern>
                {
                    new YaraPattern { StringValue = "UPX!", IsStringPattern = true }
                }
            },
            new YaraRule
            {
                Name = "Microsoft_Compiler",
                Category = "Compiler",
                Description = "Microsoft Visual C++ compiler",
                Confidence = 0.8,
                Patterns = new List<YaraPattern>
                {
                    new YaraPattern { StringValue = "Microsoft C/C++", IsStringPattern = true }
                }
            },
            new YaraRule
            {
                Name = "VMware_Detection",
                Category = "Anti-Analysis",
                Description = "VMware detection strings",
                Confidence = 0.7,
                Patterns = new List<YaraPattern>
                {
                    new YaraPattern { StringValue = "VMware", IsStringPattern = true },
                    new YaraPattern { StringValue = "VBOX", IsStringPattern = true }
                }
            }
        };
    }
}

/// <summary>
/// PEiD-style signature matcher for compiler and packer detection
/// </summary>
public class PeidSignatureMatcher : ISignatureMatcher
{
    public string MatcherName => "PEiD";
    public string Version => "1.0";
    
    private readonly List<PeidSignature> _signatures;
    
    public PeidSignatureMatcher()
    {
        _signatures = InitializeSignatures();
    }
    
    public List<SignatureMatch> FindMatches(byte[] data, BigInteger baseAddress)
    {
        var matches = new List<SignatureMatch>();
        
        // PEiD signatures typically match at entry point or specific offsets
        foreach (var signature in _signatures)
        {
            var signatureMatches = FindSignatureMatches(data, baseAddress, signature);
            matches.AddRange(signatureMatches);
        }
        
        return matches;
    }
    
    private List<SignatureMatch> FindSignatureMatches(byte[] data, BigInteger baseAddress, PeidSignature signature)
    {
        var matches = new List<SignatureMatch>();
        var pattern = ParsePeidPattern(signature.Pattern);
        
        if (pattern != null)
        {
            var offsets = FindHexPattern(data, pattern);
            foreach (var offset in offsets)
            {
                matches.Add(new SignatureMatch
                {
                    MatcherName = MatcherName,
                    SignatureName = signature.Name,
                    Category = "Compiler/Packer",
                    Address = baseAddress + offset,
                    Length = pattern.Length,
                    Confidence = 0.8,
                    Description = signature.Description
                });
            }
        }
        
        return matches;
    }
    
    private byte[]? ParsePeidPattern(string pattern)
    {
        // Simplified PEiD pattern parser
        // Real implementation would handle wildcards (??) and jumps
        try
        {
            var cleanPattern = pattern.Replace(" ", "").Replace("??", "00"); // Simplified
            var bytes = new List<byte>();
            
            for (int i = 0; i < cleanPattern.Length; i += 2)
            {
                if (i + 1 < cleanPattern.Length)
                {
                    var hex = cleanPattern.Substring(i, 2);
                    bytes.Add(Convert.ToByte(hex, 16));
                }
            }
            
            return bytes.ToArray();
        }
        catch
        {
            return null;
        }
    }
    
    private List<int> FindHexPattern(byte[] data, byte[] pattern)
    {
        var matches = new List<int>();
        
        for (int i = 0; i <= data.Length - pattern.Length; i++)
        {
            bool match = true;
            for (int j = 0; j < pattern.Length; j++)
            {
                if (data[i + j] != pattern[j])
                {
                    match = false;
                    break;
                }
            }
            
            if (match)
            {
                matches.Add(i);
            }
        }
        
        return matches;
    }
    
    private List<PeidSignature> InitializeSignatures()
    {
        return new List<PeidSignature>
        {
            new PeidSignature
            {
                Name = "Microsoft Visual C++ 6.0",
                Pattern = "55 8B EC 6A FF 68 ?? ?? ?? ?? 68 ?? ?? ?? ?? 64 A1 00 00 00 00",
                Description = "Microsoft Visual C++ 6.0 compiler"
            },
            new PeidSignature
            {
                Name = "UPX 0.89.6 - 1.02 / 1.05 - 2.90",
                Pattern = "60 BE ?? ?? ?? ?? 8D BE ?? ?? ?? ?? 57 83 CD FF EB 10 90 90 90",
                Description = "UPX packer versions 0.89.6 - 2.90"
            },
            new PeidSignature
            {
                Name = "Borland Delphi 6.0 - 7.0",
                Pattern = "55 8B EC 83 C4 F0 B8 ?? ?? ?? ?? E8 ?? ?? ?? ?? E8 ?? ?? ?? ??",
                Description = "Borland Delphi 6.0 - 7.0 compiler"
            }
        };
    }
}

/// <summary>
/// Cryptographic signature matcher for detecting crypto algorithms
/// </summary>
public class CryptoSignatureMatcher : ISignatureMatcher
{
    public string MatcherName => "Crypto";
    public string Version => "1.0";
    
    private readonly List<CryptoSignature> _signatures;
    
    public CryptoSignatureMatcher()
    {
        _signatures = InitializeCryptoSignatures();
    }
    
    public List<SignatureMatch> FindMatches(byte[] data, BigInteger baseAddress)
    {
        var matches = new List<SignatureMatch>();
        
        foreach (var signature in _signatures)
        {
            var signatureMatches = FindCryptoSignatureMatches(data, baseAddress, signature);
            matches.AddRange(signatureMatches);
        }
        
        return matches;
    }
    
    private List<SignatureMatch> FindCryptoSignatureMatches(byte[] data, BigInteger baseAddress, 
        CryptoSignature signature)
    {
        var matches = new List<SignatureMatch>();
        
        foreach (var pattern in signature.Patterns)
        {
            var patternBytes = HexStringToBytes(pattern);
            if (patternBytes != null)
            {
                var offsets = FindHexPattern(data, patternBytes);
                foreach (var offset in offsets)
                {
                    matches.Add(new SignatureMatch
                    {
                        MatcherName = MatcherName,
                        SignatureName = signature.Name,
                        Category = "Cryptography",
                        Address = baseAddress + offset,
                        Length = patternBytes.Length,
                        Confidence = signature.Confidence,
                        Description = signature.Description
                    });
                }
            }
        }
        
        return matches;
    }
    
    private byte[]? HexStringToBytes(string hex)
    {
        try
        {
            var cleanHex = hex.Replace(" ", "");
            var bytes = new byte[cleanHex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = Convert.ToByte(cleanHex.Substring(i * 2, 2), 16);
            }
            return bytes;
        }
        catch
        {
            return null;
        }
    }
    
    private List<int> FindHexPattern(byte[] data, byte[] pattern)
    {
        var matches = new List<int>();
        
        for (int i = 0; i <= data.Length - pattern.Length; i++)
        {
            bool match = true;
            for (int j = 0; j < pattern.Length; j++)
            {
                if (data[i + j] != pattern[j])
                {
                    match = false;
                    break;
                }
            }
            
            if (match)
            {
                matches.Add(i);
            }
        }
        
        return matches;
    }
    
    private List<CryptoSignature> InitializeCryptoSignatures()
    {
        return new List<CryptoSignature>
        {
            new CryptoSignature
            {
                Name = "AES S-Box",
                Description = "AES encryption S-box constants",
                Confidence = 0.9,
                Patterns = new List<string>
                {
                    "63 7C 77 7B F2 6B 6F C5 30 01 67 2B FE D7 AB 76"
                }
            },
            new CryptoSignature
            {
                Name = "MD5 Constants",
                Description = "MD5 hash algorithm constants",
                Confidence = 0.8,
                Patterns = new List<string>
                {
                    "67 45 23 01 EF CD AB 89 98 BA DC FE 10 32 54 76"
                }
            },
            new CryptoSignature
            {
                Name = "RSA Public Key",
                Description = "RSA public key structure",
                Confidence = 0.7,
                Patterns = new List<string>
                {
                    "30 82 01 0A 02 82 01 01 00" // ASN.1 RSA public key header
                }
            }
        };
    }
}

/// <summary>
/// Malware signature matcher for detecting malicious patterns
/// </summary>
public class MalwareSignatureMatcher : ISignatureMatcher
{
    public string MatcherName => "Malware";
    public string Version => "1.0";
    
    public List<SignatureMatch> FindMatches(byte[] data, BigInteger baseAddress)
    {
        var matches = new List<SignatureMatch>();
        
        // Simple string-based malware detection
        var stringExtractor = new StringExtractor();
        var strings = stringExtractor.ExtractAsciiStrings(data, baseAddress);
        
        var malwareKeywords = new[]
        {
            "keylogger", "backdoor", "trojan", "rootkit", "botnet",
            "payload", "shellcode", "exploit", "malware"
        };
        
        foreach (var str in strings)
        {
            foreach (var keyword in malwareKeywords)
            {
                if (str.Content.ToLowerInvariant().Contains(keyword))
                {
                    matches.Add(new SignatureMatch
                    {
                        MatcherName = MatcherName,
                        SignatureName = $"Malware Keyword: {keyword}",
                        Category = "Malware",
                        Address = str.Address,
                        Length = str.Length,
                        Confidence = 0.6,
                        Description = $"Contains malware-related keyword: {keyword}"
                    });
                }
            }
        }
        
        return matches;
    }
}

/// <summary>
/// Compiler signature matcher for detecting compilation tools
/// </summary>
public class CompilerSignatureMatcher : ISignatureMatcher
{
    public string MatcherName => "Compiler";
    public string Version => "1.0";
    
    public List<SignatureMatch> FindMatches(byte[] data, BigInteger baseAddress)
    {
        var matches = new List<SignatureMatch>();
        
        var stringExtractor = new StringExtractor();
        var strings = stringExtractor.ExtractAsciiStrings(data, baseAddress);
        
        var compilerSignatures = new Dictionary<string, string>
        {
            ["Microsoft"] = "Microsoft Visual C++",
            ["GCC"] = "GNU Compiler Collection",
            ["Borland"] = "Borland C++ Compiler",
            ["Intel"] = "Intel C++ Compiler",
            ["Clang"] = "Clang/LLVM Compiler"
        };
        
        foreach (var str in strings)
        {
            foreach (var signature in compilerSignatures)
            {
                if (str.Content.Contains(signature.Key, StringComparison.OrdinalIgnoreCase))
                {
                    matches.Add(new SignatureMatch
                    {
                        MatcherName = MatcherName,
                        SignatureName = signature.Value,
                        Category = "Compiler",
                        Address = str.Address,
                        Length = str.Length,
                        Confidence = 0.7,
                        Description = $"Compiled with {signature.Value}"
                    });
                }
            }
        }
        
        return matches;
    }
}

// Supporting data structures

public class YaraRule
{
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Description { get; set; } = "";
    public double Confidence { get; set; }
    public List<YaraPattern> Patterns { get; set; } = new();
}

public class YaraPattern
{
    public bool IsHexPattern { get; set; }
    public bool IsStringPattern { get; set; }
    public byte[] HexBytes { get; set; } = Array.Empty<byte>();
    public string StringValue { get; set; } = "";
}

public class PeidSignature
{
    public string Name { get; set; } = "";
    public string Pattern { get; set; } = "";
    public string Description { get; set; } = "";
}

public class CryptoSignature
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public double Confidence { get; set; }
    public List<string> Patterns { get; set; } = new();
}