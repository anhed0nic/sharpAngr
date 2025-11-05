using SharpAngr.Core.Memory;
using SharpAngr.Core.Symbolic;
using System.Numerics;
using Xunit;

namespace SharpAngr.Core.Tests;

public class MemoryRegionTests
{
    [Fact]
    public void MemoryRegion_CreateWithSize_InitializesCorrectly()
    {
        // Arrange & Act
        var region = new MemoryRegion(0x1000, 0x100, MemoryPermissions.ReadWrite);
        
        // Assert
        Assert.Equal(new BigInteger(0x1000), region.BaseAddress);
        Assert.Equal(0x100, region.Size);
        Assert.Equal(new BigInteger(0x1100), region.EndAddress);
        Assert.Equal(MemoryPermissions.ReadWrite, region.Permissions);
    }
    
    [Fact]
    public void MemoryRegion_CreateWithData_InitializesWithBytes()
    {
        // Arrange
        var data = new byte[] { 0xAB, 0xCD, 0xEF, 0x12 };
        
        // Act
        var region = new MemoryRegion(0x2000, data);
        
        // Assert
        Assert.Equal(new BigInteger(0x2000), region.BaseAddress);
        Assert.Equal(4, region.Size);
        
        var byte0 = region.ReadByte(0x2000);
        Assert.True(byte0.IsConcrete);
        Assert.True(byte0.TryGetConcreteValue(out var val0));
        Assert.Equal(new BigInteger(0xAB), val0);
        
        var byte3 = region.ReadByte(0x2003);
        Assert.True(byte3.IsConcrete);
        Assert.True(byte3.TryGetConcreteValue(out var val3));
        Assert.Equal(new BigInteger(0x12), val3);
    }
    
    [Fact]
    public void MemoryRegion_Contains_ChecksAddressRange()
    {
        // Arrange
        var region = new MemoryRegion(0x1000, 0x100);
        
        // Act & Assert
        Assert.True(region.Contains(0x1000));
        Assert.True(region.Contains(0x1050));
        Assert.True(region.Contains(0x10FF));
        Assert.False(region.Contains(0x0FFF));
        Assert.False(region.Contains(0x1100));
        
        Assert.True(region.Contains(0x1000, 0x100));
        Assert.True(region.Contains(0x1050, 0x50));
        Assert.False(region.Contains(0x10F0, 0x20)); // Extends beyond end
        Assert.False(region.Contains(0x0FF0, 0x20)); // Starts before region
    }
    
    [Fact]
    public void MemoryRegion_ReadWriteByte_WorksCorrectly()
    {
        // Arrange
        var region = new MemoryRegion(0x3000, 0x10);
        var value = SymbolicValueFactory.Word8(0x42);
        
        // Act
        region.WriteByte(0x3005, value);
        var readValue = region.ReadByte(0x3005);
        
        // Assert
        Assert.True(readValue.IsConcrete);
        Assert.True(readValue.TryGetConcreteValue(out var val));
        Assert.Equal(new BigInteger(0x42), val);
    }
    
    [Fact]
    public void MemoryRegion_ReadUninitializedByte_ReturnsSymbolicVariable()
    {
        // Arrange
        var region = new MemoryRegion(0x4000, 0x10);
        
        // Act
        var value = region.ReadByte(0x4008);
        
        // Assert
        Assert.False(value.IsConcrete);
        Assert.IsType<SymbolicVariable>(value);
        Assert.Equal(8, value.SizeBits);
    }
    
    [Fact]
    public void MemoryRegion_ReadOutOfBounds_ThrowsException()
    {
        // Arrange
        var region = new MemoryRegion(0x5000, 0x10);
        
        // Act & Assert
        Assert.Throws<ArgumentException>(() => region.ReadByte(0x4FFF));
        Assert.Throws<ArgumentException>(() => region.ReadByte(0x5010));
    }
    
    [Fact]
    public void MemoryRegion_WriteWithoutPermission_ThrowsException()
    {
        // Arrange
        var region = new MemoryRegion(0x6000, 0x10, MemoryPermissions.Read);
        var value = SymbolicValueFactory.Word8(0x55);
        
        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => region.WriteByte(0x6005, value));
    }
    
    [Fact]
    public void MemoryRegion_Copy_CreatesIndependentCopy()
    {
        // Arrange
        var original = new MemoryRegion(0x7000, 0x10);
        original.WriteByte(0x7005, SymbolicValueFactory.Word8(0x33));
        
        // Act
        var copy = original.Copy();
        copy.WriteByte(0x7008, SymbolicValueFactory.Word8(0x44));
        
        // Assert
        var originalVal = original.ReadByte(0x7005);
        Assert.True(originalVal.TryGetConcreteValue(out var origVal));
        Assert.Equal(new BigInteger(0x33), origVal);
        
        var copyVal = copy.ReadByte(0x7005);
        Assert.True(copyVal.TryGetConcreteValue(out var cpyVal));
        Assert.Equal(new BigInteger(0x33), cpyVal);
        
        // Original should not have the new write
        var originalNew = original.ReadByte(0x7008);
        Assert.False(originalNew.IsConcrete);
        
        // Copy should have the new write
        var copyNew = copy.ReadByte(0x7008);
        Assert.True(copyNew.TryGetConcreteValue(out var newVal));
        Assert.Equal(new BigInteger(0x44), newVal);
    }
}

public class SymbolicMemoryTests
{
    [Fact]
    public void SymbolicMemory_MapRegion_CreatesNewRegion()
    {
        // Arrange
        var memory = new SymbolicMemory();
        var baseAddr = SymbolicValueFactory.Word64(0x10000);
        
        // Act
        memory.MapRegion(baseAddr, 0x1000);
        
        // Assert
        Assert.True(memory.IsMapped(baseAddr, 0x1000));
        Assert.True(memory.IsMapped(SymbolicValueFactory.Word64(0x10500), 0x100));
        Assert.False(memory.IsMapped(SymbolicValueFactory.Word64(0x11000), 0x100));
    }
    
    [Fact]
    public void SymbolicMemory_MapOverlappingRegion_ThrowsException()
    {
        // Arrange
        var memory = new SymbolicMemory();
        memory.MapRegion(SymbolicValueFactory.Word64(0x1000), 0x1000);
        
        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => 
            memory.MapRegion(SymbolicValueFactory.Word64(0x1500), 0x1000));
    }
    
    [Fact]
    public void SymbolicMemory_ReadWriteConcrete_WorksCorrectly()
    {
        // Arrange
        var memory = new SymbolicMemory();
        memory.MapRegion(SymbolicValueFactory.Word64(0x2000), 0x1000);
        
        var address = SymbolicValueFactory.Word64(0x2100);
        var value = SymbolicValueFactory.Word32(0x12345678);
        
        // Act
        memory.Write(address, value);
        var readValue = memory.Read(address, 4);
        
        // Assert
        Assert.True(readValue.IsConcrete);
        Assert.True(readValue.TryGetConcreteValue(out var val));
        Assert.Equal(new BigInteger(0x12345678), val);
    }
    
    [Fact]
    public void SymbolicMemory_ReadMultiByteValue_HandlesEndianness()
    {
        // Arrange
        var memory = new SymbolicMemory();
        var initialData = new byte[] { 0x78, 0x56, 0x34, 0x12 }; // Little endian 0x12345678
        memory.MapRegion(SymbolicValueFactory.Word64(0x3000), 4, initialData);
        
        // Act
        var littleEndian = memory.Read(SymbolicValueFactory.Word64(0x3000), 4, Endianness.Little);
        var bigEndian = memory.Read(SymbolicValueFactory.Word64(0x3000), 4, Endianness.Big);
        
        // Assert
        Assert.True(littleEndian.TryGetConcreteValue(out var leVal));
        Assert.Equal(new BigInteger(0x12345678), leVal);
        
        Assert.True(bigEndian.TryGetConcreteValue(out var beVal));
        Assert.Equal(new BigInteger(0x78563412), beVal);
    }
    
    [Fact]
    public void SymbolicMemory_ReadFromUnmappedRegion_ThrowsException()
    {
        // Arrange
        var memory = new SymbolicMemory();
        
        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => 
            memory.Read(SymbolicValueFactory.Word64(0x8000), 4));
    }
    
    [Fact]
    public void SymbolicMemory_UnmapRegion_RemovesRegion()
    {
        // Arrange
        var memory = new SymbolicMemory();
        var baseAddr = SymbolicValueFactory.Word64(0x4000);
        memory.MapRegion(baseAddr, 0x1000);
        
        // Act
        memory.UnmapRegion(baseAddr, 0x1000);
        
        // Assert
        Assert.False(memory.IsMapped(baseAddr, 0x1000));
    }
    
    [Fact]
    public void SymbolicMemory_Copy_CreatesIndependentCopy()
    {
        // Arrange
        var original = new SymbolicMemory();
        original.MapRegion(SymbolicValueFactory.Word64(0x5000), 0x1000);
        original.Write(SymbolicValueFactory.Word64(0x5100), SymbolicValueFactory.Word32(0xDEADBEEF));
        
        // Act
        var copy = original.Copy();
        copy.Write(SymbolicValueFactory.Word64(0x5200), SymbolicValueFactory.Word32(0xCAFEBABE));
        
        // Assert
        var originalVal = original.Read(SymbolicValueFactory.Word64(0x5100), 4);
        Assert.True(originalVal.TryGetConcreteValue(out var origVal));
        Assert.Equal(new BigInteger(0xDEADBEEF), origVal);
        
        var copyVal = copy.Read(SymbolicValueFactory.Word64(0x5100), 4);
        Assert.True(copyVal.TryGetConcreteValue(out var cpyVal));
        Assert.Equal(new BigInteger(0xDEADBEEF), cpyVal);
        
        var copyNewVal = copy.Read(SymbolicValueFactory.Word64(0x5200), 4);
        Assert.True(copyNewVal.TryGetConcreteValue(out var newVal));
        Assert.Equal(new BigInteger(0xCAFEBABE), newVal);
        
        // Original should not have the new write (should throw exception)
        Assert.Throws<InvalidOperationException>(() => 
            original.Read(SymbolicValueFactory.Word64(0x5200), 4));
    }
    
    [Fact]
    public void SymbolicMemory_ReadSymbolicAddress_ReturnsSymbolicResult()
    {
        // Arrange
        var memory = new SymbolicMemory();
        memory.MapRegion(SymbolicValueFactory.Word64(0x6000), 0x1000);
        
        var symbolicAddr = new SymbolicVariable("addr", 64);
        
        // Act
        var result = memory.Read(symbolicAddr, 4);
        
        // Assert
        Assert.False(result.IsConcrete);
        Assert.IsType<SymbolicVariable>(result);
        Assert.Equal(32, result.SizeBits);
    }
}

public class BitManipulationTests
{
    [Fact]
    public void Extract_ConcreteValue_ExtractsCorrectBits()
    {
        // Arrange
        var value = SymbolicValueFactory.Word32(0x12345678);
        
        // Act
        var lowByte = SymbolicValueFactory.Extract(value, 7, 0);
        var highByte = SymbolicValueFactory.Extract(value, 31, 24);
        var middleBits = SymbolicValueFactory.Extract(value, 19, 12);
        
        // Assert
        Assert.True(lowByte.TryGetConcreteValue(out var lowVal));
        Assert.Equal(new BigInteger(0x78), lowVal);
        Assert.Equal(8, lowByte.SizeBits);
        
        Assert.True(highByte.TryGetConcreteValue(out var highVal));
        Assert.Equal(new BigInteger(0x12), highVal);
        Assert.Equal(8, highByte.SizeBits);
        
        Assert.True(middleBits.TryGetConcreteValue(out var midVal));
        Assert.Equal(new BigInteger(0x45), midVal);
        Assert.Equal(8, middleBits.SizeBits);
    }
    
    [Fact]
    public void ZExt_ConcreteValue_ZeroExtends()
    {
        // Arrange
        var value = SymbolicValueFactory.Word8(0xFF);
        
        // Act
        var extended = SymbolicValueFactory.ZExt(value, 16);
        
        // Assert
        Assert.True(extended.TryGetConcreteValue(out var extVal));
        Assert.Equal(new BigInteger(0x00FF), extVal);
        Assert.Equal(16, extended.SizeBits);
    }
    
    [Fact]
    public void SExt_ConcreteValue_SignExtends()
    {
        // Arrange
        var negativeValue = SymbolicValueFactory.Word8(0xFF); // -1 in 8-bit
        var positiveValue = SymbolicValueFactory.Word8(0x7F); // +127 in 8-bit
        
        // Act
        var negExtended = SymbolicValueFactory.SExt(negativeValue, 16);
        var posExtended = SymbolicValueFactory.SExt(positiveValue, 16);
        
        // Assert
        Assert.True(negExtended.TryGetConcreteValue(out var negVal));
        Assert.Equal(new BigInteger(0xFFFF), negVal);
        Assert.Equal(16, negExtended.SizeBits);
        
        Assert.True(posExtended.TryGetConcreteValue(out var posVal));
        Assert.Equal(new BigInteger(0x007F), posVal);
        Assert.Equal(16, posExtended.SizeBits);
    }
    
    [Fact]
    public void Extract_SymbolicValue_CreatesExpression()
    {
        // Arrange
        var symbolic = new SymbolicVariable("x", 32);
        
        // Act
        var extracted = SymbolicValueFactory.Extract(symbolic, 15, 8);
        
        // Assert
        Assert.False(extracted.IsConcrete);
        Assert.IsType<SymbolicExpression>(extracted);
        Assert.Equal(8, extracted.SizeBits);
    }
}