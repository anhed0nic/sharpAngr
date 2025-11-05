using Microsoft.Z3;
using System.Numerics;

namespace SharpAngr.Core.Symbolic;

/// <summary>
/// Base interface for all symbolic values in the symbolic execution engine
/// </summary>
public interface ISymbolicValue : IEquatable<ISymbolicValue>
{
    /// <summary>
    /// Size in bits of this symbolic value
    /// </summary>
    int SizeBits { get; }
    
    /// <summary>
    /// Size in bytes of this symbolic value
    /// </summary>
    int SizeBytes => (SizeBits + 7) / 8;
    
    /// <summary>
    /// Whether this value is concrete (not symbolic)
    /// </summary>
    bool IsConcrete { get; }
    
    /// <summary>
    /// Get the underlying value (concrete if IsConcrete, otherwise null)
    /// </summary>
    BigInteger? Value => TryGetConcreteValue(out var value) ? value : null;
    
    /// <summary>
    /// Get the Z3 expression representing this value
    /// </summary>
    Expr GetZ3Expression(Context context);
    
    /// <summary>
    /// Try to get the concrete value if this is a concrete value
    /// </summary>
    bool TryGetConcreteValue(out BigInteger value);
    
    /// <summary>
    /// Get the concrete value if this is concrete, otherwise null
    /// </summary>
    ulong? GetConcrete() => TryGetConcreteValue(out var value) ? (ulong)value : null;
    
    /// <summary>
    /// Create a deep copy of this symbolic value
    /// </summary>
    ISymbolicValue DeepCopy();
    
    /// <summary>
    /// Pretty print this value for debugging
    /// </summary>
    string PrettyPrint();
}

/// <summary>
/// Concrete bit vector value
/// </summary>
public class ConcreteBitVector : ISymbolicValue
{
    private readonly BigInteger _value;
    private readonly int _sizeBits;

    public ConcreteBitVector(BigInteger value, int sizeBits)
    {
        if (sizeBits <= 0)
            throw new ArgumentException("Size must be positive", nameof(sizeBits));
            
        _sizeBits = sizeBits;
        
        // Mask the value to the specified size
        var mask = (BigInteger.One << sizeBits) - 1;
        _value = value & mask;
    }

    public ConcreteBitVector(ulong value, int sizeBits) : this(new BigInteger(value), sizeBits) { }
    public ConcreteBitVector(long value, int sizeBits) : this(new BigInteger(value), sizeBits) { }
    public ConcreteBitVector(uint value) : this(new BigInteger(value), 32) { }
    public ConcreteBitVector(ulong value) : this(new BigInteger(value), 64) { }
    public ConcreteBitVector(byte value) : this(new BigInteger(value), 8) { }

    public int SizeBits => _sizeBits;
    public bool IsConcrete => true;
    public BigInteger Value => _value;

    public Expr GetZ3Expression(Context context)
    {
        return context.MkBV(_value.ToString(), (uint)_sizeBits);
    }

    public bool TryGetConcreteValue(out BigInteger value)
    {
        value = _value;
        return true;
    }

    public ISymbolicValue DeepCopy()
    {
        return new ConcreteBitVector(_value, _sizeBits);
    }

    public string PrettyPrint()
    {
        if (_sizeBits <= 64)
        {
            return $"0x{_value:X}:{_sizeBits}";
        }
        return $"{_value}:{_sizeBits}";
    }

    public bool Equals(ISymbolicValue? other)
    {
        return other is ConcreteBitVector concrete && 
               concrete._value == _value && 
               concrete._sizeBits == _sizeBits;
    }

    public override bool Equals(object? obj) => Equals(obj as ISymbolicValue);

    public override int GetHashCode() => HashCode.Combine(_value, _sizeBits);

    public override string ToString() => PrettyPrint();
    
    // Convenience methods for common operations
    public static ConcreteBitVector Zero(int bits) => new(BigInteger.Zero, bits);
    public static ConcreteBitVector One(int bits) => new(BigInteger.One, bits);
    public static ConcreteBitVector AllOnes(int bits) => new((BigInteger.One << bits) - 1, bits);
    
    // Common sizes
    public static ConcreteBitVector Byte(byte value) => new(value);
    public static ConcreteBitVector Word16(ushort value) => new(value, 16);
    public static ConcreteBitVector Word32(uint value) => new(value);
    public static ConcreteBitVector Word64(ulong value) => new(value);
}

/// <summary>
/// Symbolic variable
/// </summary>
public class SymbolicVariable : ISymbolicValue
{
    private readonly string _name;
    private readonly int _sizeBits;
    private readonly Guid _id;

    public SymbolicVariable(string name, int sizeBits)
    {
        if (string.IsNullOrEmpty(name))
            throw new ArgumentException("Name cannot be null or empty", nameof(name));
        if (sizeBits <= 0)
            throw new ArgumentException("Size must be positive", nameof(sizeBits));
            
        _name = name;
        _sizeBits = sizeBits;
        _id = Guid.NewGuid();
    }

    public string Name => _name;
    public Guid Id => _id;
    public int SizeBits => _sizeBits;
    public bool IsConcrete => false;

    public Expr GetZ3Expression(Context context)
    {
        return context.MkBVConst(_name + "_" + _id.ToString("N")[..8], (uint)_sizeBits);
    }

    public bool TryGetConcreteValue(out BigInteger value)
    {
        value = BigInteger.Zero;
        return false;
    }

    public ISymbolicValue DeepCopy()
    {
        // Symbolic variables are immutable, so we can return the same instance
        return this;
    }

    public string PrettyPrint()
    {
        return $"{_name}:{_sizeBits}";
    }

    public bool Equals(ISymbolicValue? other)
    {
        return other is SymbolicVariable variable && variable._id == _id;
    }

    public override bool Equals(object? obj) => Equals(obj as ISymbolicValue);

    public override int GetHashCode() => _id.GetHashCode();

    public override string ToString() => PrettyPrint();
}

/// <summary>
/// Symbolic expression (operation on symbolic values)
/// </summary>
public class SymbolicExpression : ISymbolicValue
{
    public enum Operation
    {
        Add, Sub, Mul, UDiv, SDiv, URem, SRem,
        And, Or, Xor, Not,
        Shl, LShr, AShr,
        Concat, Extract,
        ZExt, SExt,
        Eq, Ne, ULt, ULe, UGt, UGe, SLt, SLe, SGt, SGe,
        Ite  // If-then-else
    }

    private readonly Operation _operation;
    private readonly ISymbolicValue[] _operands;
    private readonly int _sizeBits;

    public SymbolicExpression(Operation operation, int sizeBits, params ISymbolicValue[] operands)
    {
        if (operands == null || operands.Length == 0)
            throw new ArgumentException("At least one operand required", nameof(operands));
            
        _operation = operation;
        _operands = operands;
        _sizeBits = sizeBits;
    }

    public Operation Op => _operation;
    public IReadOnlyList<ISymbolicValue> Operands => _operands;
    public int SizeBits => _sizeBits;
    public bool IsConcrete => false; // Expressions are never concrete

    public Expr GetZ3Expression(Context context)
    {
        var operandExprs = _operands.Select(op => op.GetZ3Expression(context)).ToArray();
        
        return _operation switch
        {
            Operation.Add => context.MkBVAdd((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.Sub => context.MkBVSub((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.Mul => context.MkBVMul((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.UDiv => context.MkBVUDiv((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.SDiv => context.MkBVSDiv((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.URem => context.MkBVURem((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.SRem => context.MkBVSRem((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.And => context.MkBVAND((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.Or => context.MkBVOR((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.Xor => context.MkBVXOR((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.Not => context.MkBVNot((BitVecExpr)operandExprs[0]),
            Operation.Shl => context.MkBVSHL((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.LShr => context.MkBVLSHR((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.AShr => context.MkBVASHR((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.Eq => context.MkEq(operandExprs[0], operandExprs[1]),
            Operation.Ne => context.MkNot(context.MkEq(operandExprs[0], operandExprs[1])),
            Operation.ULt => context.MkBVULT((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.ULe => context.MkBVULE((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.UGt => context.MkBVUGT((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.UGe => context.MkBVUGE((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.SLt => context.MkBVSLT((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.SLe => context.MkBVSLE((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.SGt => context.MkBVSGT((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            Operation.SGe => context.MkBVSGE((BitVecExpr)operandExprs[0], (BitVecExpr)operandExprs[1]),
            _ => throw new NotSupportedException($"Operation {_operation} not yet implemented")
        };
    }

    public bool TryGetConcreteValue(out BigInteger value)
    {
        value = BigInteger.Zero;
        return false;
    }

    public ISymbolicValue DeepCopy()
    {
        var newOperands = _operands.Select(op => op.DeepCopy()).ToArray();
        return new SymbolicExpression(_operation, _sizeBits, newOperands);
    }

    public string PrettyPrint()
    {
        if (_operands.Length == 1)
        {
            return $"{_operation}({_operands[0].PrettyPrint()})";
        }
        else if (_operands.Length == 2)
        {
            return $"({_operands[0].PrettyPrint()} {_operation} {_operands[1].PrettyPrint()})";
        }
        else
        {
            var operandStrings = string.Join(", ", _operands.Select(op => op.PrettyPrint()));
            return $"{_operation}({operandStrings})";
        }
    }

    public bool Equals(ISymbolicValue? other)
    {
        return other is SymbolicExpression expr &&
               expr._operation == _operation &&
               expr._sizeBits == _sizeBits &&
               expr._operands.SequenceEqual(_operands);
    }

    public override bool Equals(object? obj) => Equals(obj as ISymbolicValue);

    public override int GetHashCode()
    {
        var hash = HashCode.Combine(_operation, _sizeBits);
        foreach (var operand in _operands)
        {
            hash = HashCode.Combine(hash, operand.GetHashCode());
        }
        return hash;
    }

    public override string ToString() => PrettyPrint();
}