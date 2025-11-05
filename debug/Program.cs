using System;
using System.Numerics;
using SharpAngr.Core.Memory;
using SharpAngr.Core.Symbolic;

// Test the exact scenario from the failing test
var original = new SymbolicMemory();
original.MapRegion(SymbolicValueFactory.Word64(0x5000), 0x1000);
original.Write(SymbolicValueFactory.Word64(0x5100), SymbolicValueFactory.Word32(0xDEADBEEF));

Console.WriteLine("=== Original after initial write ===");
var originalVal = original.Read(SymbolicValueFactory.Word64(0x5100), 4);
Console.WriteLine($"Original 0x5100: {(originalVal.TryGetConcreteValue(out var val1) ? $"0x{val1:X8}" : "FAIL")}");

// Copy
var copy = original.Copy();

// Write to copy at new address
copy.Write(SymbolicValueFactory.Word64(0x5200), SymbolicValueFactory.Word32(0xCAFEBABE));

Console.WriteLine("\n=== After copy and copy write ===");

// Check original still has original value
var originalVal2 = original.Read(SymbolicValueFactory.Word64(0x5100), 4);
Console.WriteLine($"Original 0x5100: {(originalVal2.TryGetConcreteValue(out var val2) ? $"0x{val2:X8}" : "FAIL")}");

// Check copy has both values
var copyVal1 = copy.Read(SymbolicValueFactory.Word64(0x5100), 4);
Console.WriteLine($"Copy 0x5100: {(copyVal1.TryGetConcreteValue(out var val3) ? $"0x{val3:X8}" : "FAIL")}");

var copyVal2 = copy.Read(SymbolicValueFactory.Word64(0x5200), 4);
Console.WriteLine($"Copy 0x5200: {(copyVal2.TryGetConcreteValue(out var val4) ? $"0x{val4:X8}" : "FAIL")}");

// This should throw an exception because original doesn't have data at 0x5200
Console.WriteLine("\n=== Testing original read at 0x5200 (should throw) ===");
try
{
    var originalVal3 = original.Read(SymbolicValueFactory.Word64(0x5200), 4);
    Console.WriteLine($"ERROR: Original 0x5200 should have thrown but got: {(originalVal3.TryGetConcreteValue(out var val5) ? $"0x{val5:X8}" : "SYMBOLIC")}");
}
catch (Exception ex)
{
    Console.WriteLine($"SUCCESS: Original 0x5200 threw exception: {ex.GetType().Name}");
}