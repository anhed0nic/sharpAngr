using SharpAngr.Core.Architecture;

namespace SharpAngr.Core.Tests;

public class ArchitectureTests
{
    [Fact]
    public void Amd64Architecture_HasCorrectBasicProperties()
    {
        // Arrange
        var arch = new Amd64Architecture();
        
        // Act & Assert
        Assert.Equal("AMD64", arch.Name);
        Assert.Equal(64, arch.Bits);
        Assert.False(arch.BigEndian);
        Assert.Equal(1, arch.InstructionAlignment);
        Assert.Equal("rip", arch.ProgramCounterName);
        Assert.Equal("rsp", arch.StackPointerName);
        Assert.Equal("rbp", arch.BasePointerName);
    }
    
    [Fact]
    public void Amd64Architecture_ValidatesRegistersCorrectly()
    {
        // Arrange
        var arch = new Amd64Architecture();
        
        // Act & Assert
        Assert.True(arch.IsValidRegister("rax"));
        Assert.True(arch.IsValidRegister("eax"));
        Assert.True(arch.IsValidRegister("ax"));
        Assert.True(arch.IsValidRegister("al"));
        Assert.True(arch.IsValidRegister("xmm0"));
        Assert.False(arch.IsValidRegister("invalid_register"));
        Assert.False(arch.IsValidRegister(""));
    }
    
    [Fact]
    public void Amd64Architecture_ReturnsCorrectRegisterSizes()
    {
        // Arrange
        var arch = new Amd64Architecture();
        
        // Act & Assert
        Assert.Equal(8, arch.GetRegisterSize("rax"));
        Assert.Equal(4, arch.GetRegisterSize("eax"));
        Assert.Equal(2, arch.GetRegisterSize("ax"));
        Assert.Equal(1, arch.GetRegisterSize("al"));
        Assert.Equal(16, arch.GetRegisterSize("xmm0"));
        Assert.Equal(32, arch.GetRegisterSize("ymm0"));
        
        // Test case insensitivity
        Assert.Equal(8, arch.GetRegisterSize("RAX"));
        Assert.Equal(4, arch.GetRegisterSize("EAX"));
    }
    
    [Fact]
    public void Amd64Architecture_ThrowsForInvalidRegister()
    {
        // Arrange
        var arch = new Amd64Architecture();
        
        // Act & Assert
        Assert.Throws<ArgumentException>(() => arch.GetRegisterSize("invalid_register"));
    }
}
