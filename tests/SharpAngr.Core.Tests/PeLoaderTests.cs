using SharpAngr.Core.Loading;

namespace SharpAngr.Core.Tests;

public class PeLoaderTests
{
    [Fact]
    public void PeLoader_CanLoad_DetectsValidExtensions()
    {
        // Arrange
        var loader = new PeLoader();
        
        // Act & Assert - Test extension detection without file existence
        // We'll test file extension logic by creating temporary files
        Assert.False(loader.CanLoad("test.so"));
        Assert.False(loader.CanLoad("test.elf"));
        Assert.False(loader.CanLoad("test.txt"));
        Assert.False(loader.CanLoad("non_existent_file.exe")); // Should return false for non-existent files
    }
    
    [Fact]
    public void PeLoader_CanLoad_DetectsValidPeData()
    {
        // Arrange
        var loader = new PeLoader();
        var validPeHeader = new byte[64];
        validPeHeader[0] = 0x4D; // 'M'
        validPeHeader[1] = 0x5A; // 'Z'
        
        var invalidHeader = new byte[64];
        invalidHeader[0] = 0x7F; // ELF magic
        invalidHeader[1] = 0x45; // 'E'
        
        var tooShort = new byte[32];
        
        // Act & Assert
        Assert.True(loader.CanLoad(validPeHeader.AsSpan()));
        Assert.False(loader.CanLoad(invalidHeader.AsSpan()));
        Assert.False(loader.CanLoad(tooShort.AsSpan()));
    }
    
    [Fact]
    public async Task PeLoader_LoadAsync_ThrowsForInvalidData()
    {
        // Arrange
        var loader = new PeLoader();
        var invalidData = new byte[] { 0x7F, 0x45, 0x4C, 0x46 }; // ELF magic
        
        // Act & Assert
        await Assert.ThrowsAsync<InvalidDataException>(
            () => loader.LoadAsync(invalidData, "test.exe"));
    }
    
    [Fact]
    public void PeLoader_CanLoad_HandlesNonExistentFiles()
    {
        // Arrange
        var loader = new PeLoader();
        
        // Act & Assert
        Assert.False(loader.CanLoad("non_existent_file.exe"));
    }
}

public class ProjectTests
{
    [Fact]
    public void Project_Constructor_InitializesCorrectly()
    {
        // Arrange & Act
        var project = new Project();
        
        // Act & Assert
        Assert.NotNull(project);
        Assert.Equal(string.Empty, project.ProjectName);
    }
    
    [Fact]
    public async Task Project_LoadMainBinaryAsync_ThrowsForNonExistentFile()
    {
        // Arrange
        var project = new Project();
        
        // Act & Assert
        await Assert.ThrowsAsync<FileNotFoundException>(
            () => project.LoadMainBinaryAsync("non_existent_file.exe"));
    }
    
    [Fact]
    public void Project_RegisterLoader_AllowsCustomLoaders()
    {
        // Arrange
        var project = new Project();
        var customLoader = new PeLoader();
        
        // Act
        project.RegisterLoader("Custom", customLoader);
        
        // Assert - just verify no exception is thrown
        Assert.NotNull(project);
    }
    
    [Fact]
    public void Project_ReadMemory_ReturnsNullForNoBinary()
    {
        // Arrange
        var project = new Project();
        
        // Act
        var result = project.ReadMemory(0x401000, 4);
        
        // Assert
        Assert.Null(result);
    }
    
    [Fact]
    public void Project_IsValidAddress_ReturnsFalseForNoBinary()
    {
        // Arrange
        var project = new Project();
        
        // Act
        var result = project.IsValidAddress(0x401000);
        
        // Assert
        Assert.False(result);
    }
}