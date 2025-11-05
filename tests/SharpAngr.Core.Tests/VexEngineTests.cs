using SharpAngr.Core.Engines;
using SharpAngr.Core.Architecture;

namespace SharpAngr.Core.Tests;

public class VexEngineTests
{
    [Fact]
    public void VexEngineFactory_CreatesAmd64Engine()
    {
        // Arrange
        var architecture = new Amd64Architecture();
        
        // Act
        var engine = VexEngineFactory.CreateEngine(architecture);
        
        // Assert
        Assert.NotNull(engine);
        Assert.IsType<Amd64VexEngine>(engine);
    }
    
    [Fact]
    public void VexEngineFactory_ThrowsForUnsupportedArchitecture()
    {
        // Arrange
        var unsupportedArch = new TestArchitecture("UNSUPPORTED");
        
        // Act & Assert
        Assert.Throws<NotSupportedException>(() => VexEngineFactory.CreateEngine(unsupportedArch));
    }
    
    [Fact]
    public void Amd64VexEngine_LiftInstruction_HandlesSimpleMovInstruction()
    {
        // Arrange
        var engine = new Amd64VexEngine();
        
        // mov rax, 0x1234567890ABCDEF
        var movInstruction = new byte[] { 0x48, 0xB8, 0xEF, 0xCD, 0xAB, 0x90, 0x78, 0x56, 0x34, 0x12 };
        var address = 0x1000UL;
        
        // Act
        var result = engine.LiftInstruction(movInstruction, address);
        
        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.IR);
        Assert.True(result.BytesLifted > 0);
        Assert.Equal(address + (ulong)result.BytesLifted, result.NextAddress);
        Assert.True(result.IR.Statements.Count > 0);
    }
    
    [Fact]
    public void Amd64VexEngine_LiftBasicBlock_HandlesMultipleInstructions()
    {
        // Arrange
        var engine = new Amd64VexEngine();
        
        // Simple instruction sequence: mov rax, rbx; add rax, rcx
        var instructions = new byte[] 
        { 
            0x48, 0x89, 0xD8,  // mov rax, rbx
            0x48, 0x01, 0xC8   // add rax, rcx
        };
        var address = 0x1000UL;
        
        // Act
        var result = engine.LiftBasicBlock(instructions, address, maxInstructions: 2);
        
        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.IR);
        Assert.True(result.BytesLifted > 0);
        Assert.Equal(address + (ulong)result.BytesLifted, result.NextAddress);
        Assert.True(result.IR.Statements.Count > 0);
    }
    
    [Fact]
    public void Amd64VexEngine_GetGuestState_ReturnsNonNull()
    {
        // Arrange
        var engine = new Amd64VexEngine();
        
        // Act
        var guestState = engine.GetGuestState();
        
        // Assert
        Assert.NotNull(guestState);
    }
}

/// <summary>
/// Test architecture for testing unsupported architectures
/// </summary>
internal class TestArchitecture : IArchitecture
{
    public TestArchitecture(string name)
    {
        Name = name;
    }
    
    public string Name { get; }
    public int Bits => 64;
    public bool BigEndian => false;
    public int InstructionAlignment => 1;
    public string ProgramCounterName => "pc";
    public string StackPointerName => "sp";
    public string? BasePointerName => "bp";
    public int StackAlignment => 8;
    public IReadOnlyList<string> RegisterNames => Array.Empty<string>();
    
    public int GetRegisterSize(string registerName) => throw new ArgumentException();
    public bool IsValidRegister(string registerName) => false;
}