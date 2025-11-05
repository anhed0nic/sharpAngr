using System.Numerics;
using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Loading;
using SharpAngr.Core;
using Microsoft.Extensions.Logging;
using Xunit;

namespace SharpAngr.Core.Tests.Analysis;

public class CFGFastTests
{
    [Fact]
    public void CFGFast_BasicConstruction_CreatesValidCFG()
    {
        // Arrange
        var mockProject = CreateMockProject();
        var cfg = new CFGFast(mockProject);
        
        // Act
        cfg.Analyze(new[] { new BigInteger(0x1000) });
        
        // Assert
        Assert.NotEmpty(cfg.BasicBlocks);
        Assert.NotEmpty(cfg.Functions);
    }
    
    [Fact]
    public void BasicBlock_Construction_SetsCorrectProperties()
    {
        // Arrange
        var address = new BigInteger(0x1000);
        
        // Act
        var block = new BasicBlock(address);
        
        // Assert
        Assert.Equal(address, block.Address);
        Assert.Equal(0, block.Size);
        Assert.Empty(block.Instructions);
        Assert.Empty(block.Successors);
        Assert.Empty(block.Predecessors);
    }
    
    [Fact]
    public void BasicBlock_AddSuccessor_CreatesCorrectLinks()
    {
        // Arrange
        var block1 = new BasicBlock(new BigInteger(0x1000));
        var block2 = new BasicBlock(new BigInteger(0x2000));
        
        // Act
        block1.AddSuccessor(block2);
        
        // Assert
        Assert.Contains(block2, block1.Successors);
        Assert.Contains(block1, block2.Predecessors);
    }
    
    [Fact]
    public void Function_Construction_SetsCorrectProperties()
    {
        // Arrange
        var address = new BigInteger(0x1000);
        var name = "test_function";
        
        // Act
        var function = new Function(address, name);
        
        // Assert
        Assert.Equal(address, function.Address);
        Assert.Equal(name, function.Name);
        Assert.Empty(function.BasicBlocks);
        Assert.Null(function.EntryBlock);
    }
    
    [Fact]
    public void Function_AddBasicBlock_AddsBlockToFunction()
    {
        // Arrange
        var function = new Function(new BigInteger(0x1000), "test");
        var block = new BasicBlock(new BigInteger(0x1000));
        
        // Act
        function.AddBasicBlock(block);
        
        // Assert
        Assert.Contains(block, function.BasicBlocks);
        Assert.Equal(function, block.ContainingFunction);
        Assert.Equal(block, function.EntryBlock); // Block at function address becomes entry
    }
    
    private static Project CreateMockProject()
    {
        // Create a minimal mock project for testing
        var mockLoader = new MockBinaryLoader();
        var project = new Project();
        
        // We need to call the async method to load a binary
        // For testing purposes, we'll create a project directly
        return project;
    }
    
    private class MockBinaryLoader : IBinaryLoader
    {
        public async Task<LoadedBinary> LoadAsync(string filePath, ILogger? logger = null)
        {
            return new LoadedBinary
            {
                Name = "test.exe",
                FilePath = filePath,
                Architecture = new MockArchitecture(),
                EntryPoint = 0x1000,
                BaseAddress = 0x1000,
                MemoryRegions = new List<MemoryRegion>
                {
                    new MemoryRegion(0x1000, 0x1000, MemoryPermissions.ReadExecute, new byte[] { 0xC3 }, ".text")
                },
                Exports = new Dictionary<string, ulong> { { "main", 0x1000 } }
            };
        }
        
        public async Task<LoadedBinary> LoadAsync(byte[] data, string name, ILogger? logger = null)
        {
            return await LoadAsync("test.exe", logger);
        }
        
        public bool CanLoad(string filePath)
        {
            return true;
        }
        
        public bool CanLoad(ReadOnlySpan<byte> data)
        {
            return true;
        }
    }
    
    private class MockArchitecture : IArchitecture
    {
        public string Name => "Test";
        public int Bits => 64;
        public bool BigEndian => false;
        public int InstructionAlignment => 1;
        public int StackAlignment => 16;
        public string ProgramCounterName => "rip";
        public string StackPointerName => "rsp";
        public string? BasePointerName => "rbp";
        public IReadOnlyList<string> RegisterNames => new[] { "rax", "rbx", "rcx", "rdx", "rsp", "rbp", "rip" };
        
        public int GetRegisterSize(string registerName) => 8;
        public bool IsValidRegister(string registerName) => RegisterNames.Contains(registerName);
    }
}