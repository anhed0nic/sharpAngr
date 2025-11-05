using SharpAngr.Core.Loading;

namespace SharpAngr.Core.Tests;

public class LoadingTests
{
    [Fact]
    public void MemoryRegion_InitializesCorrectly()
    {
        // Arrange
        var data = new byte[] { 0x48, 0x89, 0xe5, 0xc3 }; // mov rbp, rsp; ret
        var permissions = MemoryPermissions.ReadExecute;
        var baseAddr = 0x401000UL;
        var size = 4UL;
        
        // Act
        var region = new MemoryRegion(baseAddr, size, permissions, data, ".text");
        
        // Assert
        Assert.Equal(baseAddr, region.BaseAddress);
        Assert.Equal(size, region.Size);
        Assert.Equal(permissions, region.Permissions);
        Assert.Equal(data, region.Data);
        Assert.Equal(".text", region.Name);
    }
    
    [Fact]
    public void MemoryPermissions_FlagsWorkCorrectly()
    {
        // Arrange & Act
        var readWrite = MemoryPermissions.Read | MemoryPermissions.Write;
        var readExecute = MemoryPermissions.ReadExecute;
        var all = MemoryPermissions.ReadWriteExecute;
        
        // Assert
        Assert.Equal(MemoryPermissions.ReadWrite, readWrite);
        Assert.True(readExecute.HasFlag(MemoryPermissions.Read));
        Assert.True(readExecute.HasFlag(MemoryPermissions.Execute));
        Assert.False(readExecute.HasFlag(MemoryPermissions.Write));
        
        Assert.True(all.HasFlag(MemoryPermissions.Read));
        Assert.True(all.HasFlag(MemoryPermissions.Write));
        Assert.True(all.HasFlag(MemoryPermissions.Execute));
    }
    
    [Fact]
    public void LoadedBinary_ReadMemory_ReturnsCorrectData()
    {
        // Arrange
        var data = new byte[] { 0x48, 0x89, 0xe5, 0xc3, 0x90, 0x90, 0x90, 0x90 };
        var region = new MemoryRegion(0x401000UL, (ulong)data.Length, MemoryPermissions.ReadExecute, data, ".text");
        var binary = new LoadedBinary
        {
            MemoryRegions = new[] { region }
        };
        
        // Act
        var result = binary.ReadMemory(0x401000UL, 4);
        var result2 = binary.ReadMemory(0x401002UL, 2);
        var result3 = binary.ReadMemory(0x500000UL, 4); // Invalid address
        
        // Assert
        Assert.NotNull(result);
        Assert.Equal(new byte[] { 0x48, 0x89, 0xe5, 0xc3 }, result);
        
        Assert.NotNull(result2);
        Assert.Equal(new byte[] { 0xe5, 0xc3 }, result2);
        
        Assert.Null(result3);
    }
    
    [Fact]
    public void LoadedBinary_IsAddressMapped_WorksCorrectly()
    {
        // Arrange
        var data = new byte[] { 0x48, 0x89, 0xe5, 0xc3 };
        var region = new MemoryRegion(0x401000UL, (ulong)data.Length, MemoryPermissions.ReadExecute, data, ".text");
        var binary = new LoadedBinary
        {
            MemoryRegions = new[] { region }
        };
        
        // Act & Assert
        Assert.True(binary.IsAddressMapped(0x401000UL));
        Assert.True(binary.IsAddressMapped(0x401001UL));
        Assert.True(binary.IsAddressMapped(0x401003UL));
        Assert.False(binary.IsAddressMapped(0x401004UL));
        Assert.False(binary.IsAddressMapped(0x400FFFUL));
        Assert.False(binary.IsAddressMapped(0x500000UL));
    }
    
    [Fact]
    public void LoadedBinary_GetPermissions_ReturnsCorrectPermissions()
    {
        // Arrange
        var data1 = new byte[] { 0x48, 0x89, 0xe5, 0xc3 };
        var data2 = new byte[] { 0x01, 0x02, 0x03, 0x04 };
        var region1 = new MemoryRegion(0x401000UL, (ulong)data1.Length, MemoryPermissions.ReadExecute, data1, ".text");
        var region2 = new MemoryRegion(0x403000UL, (ulong)data2.Length, MemoryPermissions.ReadWrite, data2, ".data");
        var binary = new LoadedBinary
        {
            MemoryRegions = new[] { region1, region2 }
        };
        
        // Act & Assert
        Assert.Equal(MemoryPermissions.ReadExecute, binary.GetPermissions(0x401000UL));
        Assert.Equal(MemoryPermissions.ReadWrite, binary.GetPermissions(0x403000UL));
        Assert.Equal(MemoryPermissions.None, binary.GetPermissions(0x500000UL));
    }
}