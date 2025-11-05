using System.Numerics;
using System.Text;
using Xunit;
using SharpAngr.Core.Analysis.Binary;
using SharpAngr.Core.Loading;
using SharpAngr.Core;

namespace SharpAngr.Core.Tests.Analysis.Binary;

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
}

public class BinaryAnalysisToolsTests
{
    [Fact]
    public void BinaryAnalysisTools_AnalyzesEntropy()
    {
        // Arrange
        var testData = new byte[1024];
        new Random(42).NextBytes(testData); // High entropy data
        var mockBinary = CreateMockBinary(testData);
        var tools = new BinaryAnalysisTools(mockBinary);
        
        // Act
        var results = tools.Analyze();
        
        // Assert
        Assert.NotNull(results);
        Assert.NotNull(results.EntropyAnalysis);
        Assert.True(results.EntropyAnalysis.OverallEntropy > 0);
    }
    
    [Fact]
    public void BinaryAnalysisTools_ExtractsStrings()
    {
        // Arrange
        var testString = "Hello World Test String";
        var testData = new byte[1024];
        var stringBytes = Encoding.ASCII.GetBytes(testString);
        Array.Copy(stringBytes, 0, testData, 100, stringBytes.Length);
        var mockBinary = CreateMockBinary(testData);
        var tools = new BinaryAnalysisTools(mockBinary);
        
        // Act
        var results = tools.Analyze();
        
        // Assert
        Assert.NotNull(results.StringAnalysis);
        Assert.Contains(results.StringAnalysis.AsciiStrings, s => s.Content.Contains("Hello World"));
    }
    
    [Fact]
    public void BinaryAnalysisTools_PerformsSignatureMatching()
    {
        // Arrange
        var testData = Encoding.ASCII.GetBytes("Test data with UPX! signature and Microsoft compiler info");
        var mockBinary = CreateMockBinary(testData);
        var tools = new BinaryAnalysisTools(mockBinary);
        
        // Act
        var results = tools.Analyze();
        
        // Assert
        Assert.NotNull(results.SignatureMatches);
        Assert.Contains(results.SignatureMatches, m => m.SignatureName == "UPX_Packer");
    }
    
    private LoadedBinary CreateMockBinary(byte[] data)
    {
        var memoryRegion = new MemoryRegion(
            BaseAddress: 0x400000,
            Size: (ulong)data.Length,
            Permissions: MemoryPermissions.Read | MemoryPermissions.Execute,
            Data: data,
            Name: ".text"
        );
        
        return new LoadedBinary
        {
            Name = "test.exe",
            FilePath = "C:\\test\\test.exe",
            Architecture = new MockArchitecture(),
            EntryPoint = 0x401000,
            BaseAddress = 0x400000,
            MemoryRegions = new List<MemoryRegion> { memoryRegion },
            Symbols = new List<Symbol>(),
            Imports = new Dictionary<string, ulong>(),
            Exports = new Dictionary<string, ulong>()
        };
    }
}

// Mock classes for testing
internal class MockArchitecture : IArchitecture
{
    public string Name => "x86_64";
    public int Bits => 64;
    public bool BigEndian => false;
    public int InstructionAlignment => 1;
    public int StackAlignment => 16;
    public string ProgramCounterName => "rip";
    public string StackPointerName => "rsp";
    public string? BasePointerName => "rbp";
    public IReadOnlyList<string> RegisterNames => new List<string> { "rax", "rbx", "rcx", "rdx", "rsp", "rbp", "rip" };
    
    public int GetRegisterSize(string registerName) => 8;
    public bool IsValidRegister(string registerName) => RegisterNames.Contains(registerName);
}