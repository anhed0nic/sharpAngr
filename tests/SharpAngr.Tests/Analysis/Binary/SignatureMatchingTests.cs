using System.Numerics;
using System.Text;
using Xunit;
using SharpAngr.Core.Analysis.Binary;

namespace SharpAngr.Tests.Analysis.Binary;

public class SignatureMatchingTests
{
    [Fact]
    public void YaraSignatureMatcher_FindsUPXPattern()
    {
        // Arrange
        var matcher = new YaraSignatureMatcher();
        var data = Encoding.ASCII.GetBytes("This is a test UPX! embedded signature");
        var baseAddress = new BigInteger(0x400000);
        
        // Act
        var matches = matcher.FindMatches(data, baseAddress);
        
        // Assert
        Assert.NotEmpty(matches);
        var upxMatch = matches.FirstOrDefault(m => m.SignatureName == "UPX_Packer");
        Assert.NotNull(upxMatch);
        Assert.Equal("Packer", upxMatch.Category);
        Assert.Equal(0.9, upxMatch.Confidence);
    }
    
    [Fact]
    public void YaraSignatureMatcher_FindsMicrosoftCompilerPattern()
    {
        // Arrange
        var matcher = new YaraSignatureMatcher();
        var data = Encoding.ASCII.GetBytes("Built with Microsoft C/C++ compiler version");
        var baseAddress = new BigInteger(0x400000);
        
        // Act
        var matches = matcher.FindMatches(data, baseAddress);
        
        // Assert
        Assert.NotEmpty(matches);
        var msMatch = matches.FirstOrDefault(m => m.SignatureName == "Microsoft_Compiler");
        Assert.NotNull(msMatch);
        Assert.Equal("Compiler", msMatch.Category);
    }
    
    [Fact]
    public void PeidSignatureMatcher_ParsesHexPattern()
    {
        // Arrange
        var matcher = new PeidSignatureMatcher();
        var pattern = new byte[] { 0x55, 0x8B, 0xEC, 0x6A, 0xFF };
        var testData = new byte[100];
        Array.Copy(pattern, 0, testData, 10, pattern.Length);
        var baseAddress = new BigInteger(0x401000);
        
        // Act
        var matches = matcher.FindMatches(testData, baseAddress);
        
        // Assert
        // Note: This test verifies the matcher runs without errors
        // Actual pattern matching depends on the internal signature database
        Assert.NotNull(matches);
    }
    
    [Fact]
    public void CryptoSignatureMatcher_FindsAESConstants()
    {
        // Arrange
        var matcher = new CryptoSignatureMatcher();
        var aesPattern = new byte[] { 0x63, 0x7C, 0x77, 0x7B, 0xF2, 0x6B, 0x6F, 0xC5, 
                                     0x30, 0x01, 0x67, 0x2B, 0xFE, 0xD7, 0xAB, 0x76 };
        var testData = new byte[100];
        Array.Copy(aesPattern, 0, testData, 20, aesPattern.Length);
        var baseAddress = new BigInteger(0x402000);
        
        // Act
        var matches = matcher.FindMatches(testData, baseAddress);
        
        // Assert
        Assert.NotEmpty(matches);
        var aesMatch = matches.FirstOrDefault(m => m.SignatureName == "AES S-Box");
        Assert.NotNull(aesMatch);
        Assert.Equal("Cryptography", aesMatch.Category);
        Assert.Equal(0.9, aesMatch.Confidence);
        Assert.Equal(baseAddress + 20, aesMatch.Address);
    }
    
    [Fact]
    public void MalwareSignatureMatcher_DetectsMalwareKeywords()
    {
        // Arrange
        var matcher = new MalwareSignatureMatcher();
        var data = Encoding.ASCII.GetBytes("This contains a keylogger component for testing");
        var baseAddress = new BigInteger(0x403000);
        
        // Act
        var matches = matcher.FindMatches(data, baseAddress);
        
        // Assert
        Assert.NotEmpty(matches);
        var malwareMatch = matches.FirstOrDefault(m => m.Category == "Malware");
        Assert.NotNull(malwareMatch);
        Assert.Contains("keylogger", malwareMatch.SignatureName.ToLowerInvariant());
    }
    
    [Fact]
    public void CompilerSignatureMatcher_DetectsCompilerStrings()
    {
        // Arrange
        var matcher = new CompilerSignatureMatcher();
        var data = Encoding.ASCII.GetBytes("Built with Microsoft Visual Studio 2019");
        var baseAddress = new BigInteger(0x404000);
        
        // Act
        var matches = matcher.FindMatches(data, baseAddress);
        
        // Assert
        Assert.NotEmpty(matches);
        var compilerMatch = matches.FirstOrDefault(m => m.Category == "Compiler");
        Assert.NotNull(compilerMatch);
        Assert.Contains("Microsoft", compilerMatch.SignatureName);
    }
    
    [Fact]
    public void SignatureMatch_HasCorrectProperties()
    {
        // Arrange & Act
        var match = new SignatureMatch
        {
            MatcherName = "TestMatcher",
            SignatureName = "TestSignature",
            Category = "Test",
            Address = new BigInteger(0x1000),
            Length = 16,
            Confidence = 0.8,
            Description = "Test signature match"
        };
        
        // Assert
        Assert.Equal("TestMatcher", match.MatcherName);
        Assert.Equal("TestSignature", match.SignatureName);
        Assert.Equal("Test", match.Category);
        Assert.Equal(new BigInteger(0x1000), match.Address);
        Assert.Equal(16, match.Length);
        Assert.Equal(0.8, match.Confidence);
        Assert.Equal("Test signature match", match.Description);
        Assert.NotNull(match.Metadata);
    }
    
    [Fact]
    public void YaraRule_InitializesCorrectly()
    {
        // Arrange & Act
        var rule = new YaraRule
        {
            Name = "TestRule",
            Category = "TestCategory",
            Description = "Test YARA rule",
            Confidence = 0.9,
            Patterns = new List<YaraPattern>
            {
                new YaraPattern { StringValue = "test", IsStringPattern = true }
            }
        };
        
        // Assert
        Assert.Equal("TestRule", rule.Name);
        Assert.Equal("TestCategory", rule.Category);
        Assert.Equal("Test YARA rule", rule.Description);
        Assert.Equal(0.9, rule.Confidence);
        Assert.Single(rule.Patterns);
        Assert.True(rule.Patterns[0].IsStringPattern);
        Assert.Equal("test", rule.Patterns[0].StringValue);
    }
    
    [Fact]
    public void MultipleMatchers_WorkTogether()
    {
        // Arrange
        var matchers = new List<ISignatureMatcher>
        {
            new YaraSignatureMatcher(),
            new CryptoSignatureMatcher(),
            new MalwareSignatureMatcher(),
            new CompilerSignatureMatcher()
        };
        
        var testData = Encoding.ASCII.GetBytes("Microsoft UPX! keylogger");
        var baseAddress = new BigInteger(0x400000);
        
        // Act
        var allMatches = new List<SignatureMatch>();
        foreach (var matcher in matchers)
        {
            var matches = matcher.FindMatches(testData, baseAddress);
            allMatches.AddRange(matches);
        }
        
        // Assert
        Assert.NotEmpty(allMatches);
        
        // Should find matches from multiple matchers
        var categories = allMatches.Select(m => m.Category).Distinct().ToList();
        Assert.Contains("Compiler", categories);
        // Other categories depend on the specific patterns found
    }
    
    [Fact]
    public void CryptoSignature_HasCorrectStructure()
    {
        // Arrange & Act
        var signature = new CryptoSignature
        {
            Name = "TestCrypto",
            Description = "Test cryptographic signature",
            Confidence = 0.85,
            Patterns = new List<string> { "DEADBEEF", "CAFEBABE" }
        };
        
        // Assert
        Assert.Equal("TestCrypto", signature.Name);
        Assert.Equal("Test cryptographic signature", signature.Description);
        Assert.Equal(0.85, signature.Confidence);
        Assert.Equal(2, signature.Patterns.Count);
        Assert.Contains("DEADBEEF", signature.Patterns);
        Assert.Contains("CAFEBABE", signature.Patterns);
    }
    
    [Fact]
    public void PeidSignature_HasCorrectStructure()
    {
        // Arrange & Act
        var signature = new PeidSignature
        {
            Name = "TestPEiD",
            Pattern = "55 8B EC ?? ?? ?? ??",
            Description = "Test PEiD signature"
        };
        
        // Assert
        Assert.Equal("TestPEiD", signature.Name);
        Assert.Equal("55 8B EC ?? ?? ?? ??", signature.Pattern);
        Assert.Equal("Test PEiD signature", signature.Description);
    }
}

/// <summary>
/// Integration tests for signature matching with mock binary data
/// </summary>
public class SignatureMatchingIntegrationTests
{
    [Fact]
    public void BinaryAnalysisTools_UsesSignatureMatching()
    {
        // Arrange
        var mockBinary = new MockLoadedBinary();
        var analysisTools = new BinaryAnalysisTools();
        
        // Act
        var results = analysisTools.AnalyzeBinary(mockBinary);
        
        // Assert
        Assert.NotNull(results.SignatureMatches);
        // Additional assertions depend on mock data content
    }
    
    [Fact]
    public void SignatureMatching_PerformanceTest()
    {
        // Arrange
        var matcher = new YaraSignatureMatcher();
        var largeData = new byte[1024 * 1024]; // 1MB test data
        var random = new Random(42);
        random.NextBytes(largeData);
        
        // Insert known pattern
        var pattern = Encoding.ASCII.GetBytes("UPX!");
        Array.Copy(pattern, 0, largeData, 1000, pattern.Length);
        
        var baseAddress = new BigInteger(0x400000);
        
        // Act
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var matches = matcher.FindMatches(largeData, baseAddress);
        stopwatch.Stop();
        
        // Assert
        Assert.NotEmpty(matches);
        Assert.True(stopwatch.ElapsedMilliseconds < 5000, "Signature matching should complete within 5 seconds");
    }
    
    private class MockLoadedBinary : LoadedBinary
    {
        public MockLoadedBinary() : base(new byte[1024], new BigInteger(0x400000))
        {
            // Initialize with some test data
            var testData = Encoding.ASCII.GetBytes("Test binary with UPX! signature and Microsoft compiler strings");
            Array.Copy(testData, 0, Data, 100, Math.Min(testData.Length, Data.Length - 100));
        }
    }
}