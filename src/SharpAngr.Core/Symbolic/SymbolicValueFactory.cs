using System.Numerics;
using SharpAngr.Core.Symbolic;

namespace SharpAngr.Core.Symbolic;

/// <summary>
/// Factory and utility methods for creating symbolic values and expressions
/// </summary>
public static class SymbolicValueFactory
{
    /// <summary>
    /// Create a concrete bit vector from a value
    /// </summary>
    public static ConcreteBitVector Concrete(BigInteger value, int bits) => new(value, bits);
    public static ConcreteBitVector Concrete(ulong value, int bits) => new(value, bits);
    public static ConcreteBitVector Concrete(long value, int bits) => new(value, bits);
    
    /// <summary>
    /// Create common concrete values
    /// </summary>
    public static ConcreteBitVector Byte(byte value) => ConcreteBitVector.Byte(value);
    public static ConcreteBitVector Word8(byte value) => ConcreteBitVector.Byte(value);
    public static ConcreteBitVector Word16(ushort value) => ConcreteBitVector.Word16(value);
    public static ConcreteBitVector Word32(uint value) => ConcreteBitVector.Word32(value);
    public static ConcreteBitVector Word64(ulong value) => ConcreteBitVector.Word64(value);
    
    /// <summary>
    /// Create symbolic variable
    /// </summary>
    public static SymbolicVariable Variable(string name, int bits) => new(name, bits);
    
    /// <summary>
    /// Create arithmetic operations
    /// </summary>
    public static ISymbolicValue Add(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        
        // Concrete optimization: if both operands are concrete, compute the result
        if (left.IsConcrete && right.IsConcrete && 
            left.TryGetConcreteValue(out var leftVal) && right.TryGetConcreteValue(out var rightVal))
        {
            return new ConcreteBitVector(leftVal + rightVal, left.SizeBits);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.Add, left.SizeBits, left, right);
    }
    
    public static ISymbolicValue Sub(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        
        if (left.IsConcrete && right.IsConcrete && 
            left.TryGetConcreteValue(out var leftVal) && right.TryGetConcreteValue(out var rightVal))
        {
            return new ConcreteBitVector(leftVal - rightVal, left.SizeBits);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.Sub, left.SizeBits, left, right);
    }
    
    public static ISymbolicValue Mul(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        
        if (left.IsConcrete && right.IsConcrete && 
            left.TryGetConcreteValue(out var leftVal) && right.TryGetConcreteValue(out var rightVal))
        {
            return new ConcreteBitVector(leftVal * rightVal, left.SizeBits);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.Mul, left.SizeBits, left, right);
    }
    
    public static ISymbolicValue UDiv(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        return new SymbolicExpression(SymbolicExpression.Operation.UDiv, left.SizeBits, left, right);
    }
    
    public static ISymbolicValue SDiv(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        return new SymbolicExpression(SymbolicExpression.Operation.SDiv, left.SizeBits, left, right);
    }
    
    /// <summary>
    /// Create bitwise operations
    /// </summary>
    public static ISymbolicValue And(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        
        if (left.IsConcrete && right.IsConcrete && 
            left.TryGetConcreteValue(out var leftVal) && right.TryGetConcreteValue(out var rightVal))
        {
            return new ConcreteBitVector(leftVal & rightVal, left.SizeBits);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.And, left.SizeBits, left, right);
    }
    
    public static ISymbolicValue Or(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        
        if (left.IsConcrete && right.IsConcrete && 
            left.TryGetConcreteValue(out var leftVal) && right.TryGetConcreteValue(out var rightVal))
        {
            return new ConcreteBitVector(leftVal | rightVal, left.SizeBits);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.Or, left.SizeBits, left, right);
    }
    
    public static ISymbolicValue Xor(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        
        if (left.IsConcrete && right.IsConcrete && 
            left.TryGetConcreteValue(out var leftVal) && right.TryGetConcreteValue(out var rightVal))
        {
            return new ConcreteBitVector(leftVal ^ rightVal, left.SizeBits);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.Xor, left.SizeBits, left, right);
    }
    
    public static ISymbolicValue Not(ISymbolicValue operand)
    {
        if (operand.IsConcrete && operand.TryGetConcreteValue(out var value))
        {
            var mask = (BigInteger.One << operand.SizeBits) - 1;
            return new ConcreteBitVector((~value) & mask, operand.SizeBits);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.Not, operand.SizeBits, operand);
    }
    
    /// <summary>
    /// Create shift operations
    /// </summary>
    public static ISymbolicValue Shl(ISymbolicValue value, ISymbolicValue shift)
    {
        ValidateSameSizes(value, shift);
        
        if (value.IsConcrete && shift.IsConcrete && 
            value.TryGetConcreteValue(out var valueVal) && shift.TryGetConcreteValue(out var shiftVal))
        {
            var result = valueVal << (int)shiftVal;
            return new ConcreteBitVector(result, value.SizeBits);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.Shl, value.SizeBits, value, shift);
    }
    
    public static ISymbolicValue LShr(ISymbolicValue value, ISymbolicValue shift)
    {
        ValidateSameSizes(value, shift);
        
        if (value.IsConcrete && shift.IsConcrete && 
            value.TryGetConcreteValue(out var valueVal) && shift.TryGetConcreteValue(out var shiftVal))
        {
            var result = valueVal >> (int)shiftVal;
            return new ConcreteBitVector(result, value.SizeBits);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.LShr, value.SizeBits, value, shift);
    }
    
    public static ISymbolicValue AShr(ISymbolicValue value, ISymbolicValue shift)
    {
        ValidateSameSizes(value, shift);
        return new SymbolicExpression(SymbolicExpression.Operation.AShr, value.SizeBits, value, shift);
    }
    
    /// <summary>
    /// Create bit manipulation operations
    /// </summary>
    public static ISymbolicValue Extract(ISymbolicValue value, int highBit, int lowBit)
    {
        if (highBit < lowBit)
            throw new ArgumentException("High bit must be >= low bit");
        if (lowBit < 0 || highBit >= value.SizeBits)
            throw new ArgumentException("Bit indices out of range");
            
        var resultBits = highBit - lowBit + 1;
        
        if (value.IsConcrete && value.TryGetConcreteValue(out var concreteVal))
        {
            // Extract bits using mask and shift
            var mask = (BigInteger.One << resultBits) - 1;
            var extracted = (concreteVal >> lowBit) & mask;
            return new ConcreteBitVector(extracted, resultBits);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.Extract, resultBits, value, 
            new ConcreteBitVector(highBit, 32), new ConcreteBitVector(lowBit, 32));
    }
    
    public static ISymbolicValue ZExt(ISymbolicValue value, int newSizeBits)
    {
        if (newSizeBits <= value.SizeBits)
            throw new ArgumentException("New size must be larger than current size");
            
        if (value.IsConcrete && value.TryGetConcreteValue(out var concreteVal))
        {
            return new ConcreteBitVector(concreteVal, newSizeBits);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.ZExt, newSizeBits, value, 
            new ConcreteBitVector(newSizeBits, 32));
    }
    
    public static ISymbolicValue SExt(ISymbolicValue value, int newSizeBits)
    {
        if (newSizeBits <= value.SizeBits)
            throw new ArgumentException("New size must be larger than current size");
            
        if (value.IsConcrete && value.TryGetConcreteValue(out var concreteVal))
        {
            // Sign extend by checking the sign bit
            var signBit = (concreteVal >> (value.SizeBits - 1)) & 1;
            if (signBit == 1)
            {
                // Negative number - extend with 1s
                var mask = ((BigInteger.One << newSizeBits) - 1) ^ ((BigInteger.One << value.SizeBits) - 1);
                var extended = concreteVal | mask;
                return new ConcreteBitVector(extended, newSizeBits);
            }
            else
            {
                // Positive number - just zero extend
                return new ConcreteBitVector(concreteVal, newSizeBits);
            }
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.SExt, newSizeBits, value, 
            new ConcreteBitVector(newSizeBits, 32));
    }

    /// <summary>
    /// Create comparison operations (return 1-bit results)
    /// </summary>
    public static ISymbolicValue Eq(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        
        if (left.IsConcrete && right.IsConcrete && 
            left.TryGetConcreteValue(out var leftVal) && right.TryGetConcreteValue(out var rightVal))
        {
            return new ConcreteBitVector(leftVal == rightVal ? 1 : 0, 1);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.Eq, 1, left, right);
    }
    
    public static ISymbolicValue Ne(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        
        if (left.IsConcrete && right.IsConcrete && 
            left.TryGetConcreteValue(out var leftVal) && right.TryGetConcreteValue(out var rightVal))
        {
            return new ConcreteBitVector(leftVal != rightVal ? 1 : 0, 1);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.Ne, 1, left, right);
    }
    
    public static ISymbolicValue ULt(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        
        if (left.IsConcrete && right.IsConcrete && 
            left.TryGetConcreteValue(out var leftVal) && right.TryGetConcreteValue(out var rightVal))
        {
            return new ConcreteBitVector(leftVal < rightVal ? 1 : 0, 1);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.ULt, 1, left, right);
    }
    
    public static ISymbolicValue ULe(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        
        if (left.IsConcrete && right.IsConcrete && 
            left.TryGetConcreteValue(out var leftVal) && right.TryGetConcreteValue(out var rightVal))
        {
            return new ConcreteBitVector(leftVal <= rightVal ? 1 : 0, 1);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.ULe, 1, left, right);
    }
    
    public static ISymbolicValue UGt(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        
        if (left.IsConcrete && right.IsConcrete && 
            left.TryGetConcreteValue(out var leftVal) && right.TryGetConcreteValue(out var rightVal))
        {
            return new ConcreteBitVector(leftVal > rightVal ? 1 : 0, 1);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.UGt, 1, left, right);
    }
    
    public static ISymbolicValue UGe(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        
        if (left.IsConcrete && right.IsConcrete && 
            left.TryGetConcreteValue(out var leftVal) && right.TryGetConcreteValue(out var rightVal))
        {
            return new ConcreteBitVector(leftVal >= rightVal ? 1 : 0, 1);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.UGe, 1, left, right);
    }
    
    public static ISymbolicValue SLt(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        return new SymbolicExpression(SymbolicExpression.Operation.SLt, 1, left, right);
    }
    
    public static ISymbolicValue SLe(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        return new SymbolicExpression(SymbolicExpression.Operation.SLe, 1, left, right);
    }
    
    public static ISymbolicValue SGt(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        return new SymbolicExpression(SymbolicExpression.Operation.SGt, 1, left, right);
    }
    
    public static ISymbolicValue SGe(ISymbolicValue left, ISymbolicValue right)
    {
        ValidateSameSizes(left, right);
        return new SymbolicExpression(SymbolicExpression.Operation.SGe, 1, left, right);
    }
    
    /// <summary>
    /// Create size extension operations
    /// </summary>
    public static ISymbolicValue ZeroExtend(ISymbolicValue value, int newSizeBits)
    {
        if (newSizeBits <= value.SizeBits)
            throw new ArgumentException("New size must be larger than current size");
            
        if (value.IsConcrete && value.TryGetConcreteValue(out var val))
        {
            return new ConcreteBitVector(val, newSizeBits);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.ZExt, newSizeBits, value);
    }
    
    public static ISymbolicValue SignExtend(ISymbolicValue value, int newSizeBits)
    {
        if (newSizeBits <= value.SizeBits)
            throw new ArgumentException("New size must be larger than current size");
            
        return new SymbolicExpression(SymbolicExpression.Operation.SExt, newSizeBits, value);
    }
    
    /// <summary>
    /// Concatenate two bit vectors
    /// </summary>
    public static ISymbolicValue Concat(ISymbolicValue high, ISymbolicValue low)
    {
        var newSize = high.SizeBits + low.SizeBits;
        
        if (high.IsConcrete && low.IsConcrete && 
            high.TryGetConcreteValue(out var highVal) && low.TryGetConcreteValue(out var lowVal))
        {
            var result = (highVal << low.SizeBits) | lowVal;
            return new ConcreteBitVector(result, newSize);
        }
        
        return new SymbolicExpression(SymbolicExpression.Operation.Concat, newSize, high, low);
    }
    
    private static void ValidateSameSizes(ISymbolicValue left, ISymbolicValue right)
    {
        if (left.SizeBits != right.SizeBits)
        {
            throw new ArgumentException($"Operand size mismatch: {left.SizeBits} vs {right.SizeBits}");
        }
    }
}