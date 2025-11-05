using System;
using System.Numerics;
using SharpAngr.Core.Memory;
using SharpAngr.Core.Symbolic;

var memory = new SymbolicMemory();
var initialData = new byte[] { 0x78, 0x56, 0x34, 0x12 }; // Little endian 0x12345678
memory.MapRegion(SymbolicValueFactory.Word64(0x3000), 4, initialData);

// Test reading individual bytes
for (int i = 0; i < 4; i++)
{
    var addr = SymbolicValueFactory.Word64(0x3000 + (ulong)i);
    var byteval = memory.Read(addr, 1);
    Console.WriteLine($"Byte {i}: 0x{byteval.TryGetConcreteValue(out var val) ? val.ToString("X2") : "SYMBOLIC"}");
}

// Test little endian read
var littleEndian = memory.Read(SymbolicValueFactory.Word64(0x3000), 4, Endianness.Little);
Console.WriteLine($"Little Endian IsConcrete: {littleEndian.IsConcrete}");
if (littleEndian.TryGetConcreteValue(out var leVal))
{
    Console.WriteLine($"Little Endian Value: 0x{leVal:X8}");
}
else
{
    Console.WriteLine("Little Endian Value: SYMBOLIC");
}

// Test big endian read
var bigEndian = memory.Read(SymbolicValueFactory.Word64(0x3000), 4, Endianness.Big);
Console.WriteLine($"Big Endian IsConcrete: {bigEndian.IsConcrete}");
if (bigEndian.TryGetConcreteValue(out var beVal))
{
    Console.WriteLine($"Big Endian Value: 0x{beVal:X8}");
}
else
{
    Console.WriteLine("Big Endian Value: SYMBOLIC");
}