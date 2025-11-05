using SharpAngr.Core.Symbolic;
using SharpAngr.Core.Solver;
using System.Numerics;

namespace SharpAngr.Core.Tests;

public class SymbolicValueTests
{
    [Fact]
    public void ConcreteBitVector_CreatesCorrectly()
    {
        // Arrange & Act
        var value = new ConcreteBitVector(0x1234, 16);
        
        // Assert
        Assert.Equal(16, value.SizeBits);
        Assert.Equal(2, ((ISymbolicValue)value).SizeBytes);
        Assert.True(value.IsConcrete);
        Assert.True(value.TryGetConcreteValue(out var val));
        Assert.Equal(new BigInteger(0x1234), val);
        Assert.Equal("0x1234:16", value.PrettyPrint());
    }
    
    [Fact]
    public void ConcreteBitVector_MasksValueCorrectly()
    {
        // Arrange & Act - value larger than bit size should be masked
        var value = new ConcreteBitVector(0xFFFF1234, 16);
        
        // Assert
        Assert.True(value.TryGetConcreteValue(out var val));
        Assert.Equal(new BigInteger(0x1234), val);
    }
    
    [Fact]
    public void SymbolicVariable_CreatesCorrectly()
    {
        // Arrange & Act
        var variable = new SymbolicVariable("x", 32);
        
        // Assert
        Assert.Equal("x", variable.Name);
        Assert.Equal(32, variable.SizeBits);
        Assert.Equal(4, ((ISymbolicValue)variable).SizeBytes);
        Assert.False(variable.IsConcrete);
        Assert.False(variable.TryGetConcreteValue(out _));
        Assert.Equal("x:32", variable.PrettyPrint());
    }
    
    [Fact]
    public void SymbolicVariable_HasUniqueId()
    {
        // Arrange & Act
        var var1 = new SymbolicVariable("x", 32);
        var var2 = new SymbolicVariable("x", 32);
        
        // Assert
        Assert.NotEqual(var1.Id, var2.Id);
        Assert.False(var1.Equals(var2));
    }
    
    [Fact]
    public void SymbolicExpression_CreatesCorrectly()
    {
        // Arrange
        var left = new ConcreteBitVector(10, 32);
        var right = new ConcreteBitVector(20, 32);
        
        // Act
        var expr = new SymbolicExpression(SymbolicExpression.Operation.Add, 32, left, right);
        
        // Assert
        Assert.Equal(SymbolicExpression.Operation.Add, expr.Op);
        Assert.Equal(32, expr.SizeBits);
        Assert.Equal(4, ((ISymbolicValue)expr).SizeBytes);
        Assert.False(expr.IsConcrete);
        Assert.Equal(2, expr.Operands.Count);
        Assert.Equal("(0x0A:32 Add 0x14:32)", expr.PrettyPrint());
    }
}

public class SymbolicValueFactoryTests
{
    [Fact]
    public void Add_ConcreteValues_ReturnsConcreteResult()
    {
        // Arrange
        var left = SymbolicValueFactory.Word32(10);
        var right = SymbolicValueFactory.Word32(20);
        
        // Act
        var result = SymbolicValueFactory.Add(left, right);
        
        // Assert
        Assert.True(result.IsConcrete);
        Assert.True(result.TryGetConcreteValue(out var value));
        Assert.Equal(new BigInteger(30), value);
    }
    
    [Fact]
    public void Add_SymbolicValues_ReturnsExpression()
    {
        // Arrange
        var left = SymbolicValueFactory.Variable("x", 32);
        var right = SymbolicValueFactory.Word32(20);
        
        // Act
        var result = SymbolicValueFactory.Add(left, right);
        
        // Assert
        Assert.False(result.IsConcrete);
        Assert.IsType<SymbolicExpression>(result);
        var expr = (SymbolicExpression)result;
        Assert.Equal(SymbolicExpression.Operation.Add, expr.Op);
    }
    
    [Fact]
    public void Add_DifferentSizes_ThrowsException()
    {
        // Arrange
        var left = SymbolicValueFactory.Word32(10);
        var right = SymbolicValueFactory.Word64(20);
        
        // Act & Assert
        Assert.Throws<ArgumentException>(() => SymbolicValueFactory.Add(left, right));
    }
    
    [Fact]
    public void BitwiseOperations_ConcreteValues_ComputeCorrectly()
    {
        // Arrange
        var left = SymbolicValueFactory.Word32(0xF0F0F0F0);
        var right = SymbolicValueFactory.Word32(0xFF00FF00);
        
        // Act
        var andResult = SymbolicValueFactory.And(left, right);
        var orResult = SymbolicValueFactory.Or(left, right);
        var xorResult = SymbolicValueFactory.Xor(left, right);
        var notResult = SymbolicValueFactory.Not(left);
        
        // Assert
        Assert.True(andResult.TryGetConcreteValue(out var andVal));
        Assert.Equal(new BigInteger(0xF000F000), andVal);
        
        Assert.True(orResult.TryGetConcreteValue(out var orVal));
        Assert.Equal(new BigInteger(0xFFF0FFF0), orVal);
        
        Assert.True(xorResult.TryGetConcreteValue(out var xorVal));
        Assert.Equal(new BigInteger(0x0FF00FF0), xorVal);
        
        Assert.True(notResult.TryGetConcreteValue(out var notVal));
        Assert.Equal(new BigInteger(0x0F0F0F0F), notVal);
    }
    
    [Fact]
    public void Comparison_ConcreteValues_ComputeCorrectly()
    {
        // Arrange
        var left = SymbolicValueFactory.Word32(10);
        var right = SymbolicValueFactory.Word32(20);
        
        // Act
        var eq = SymbolicValueFactory.Eq(left, left);
        var ne = SymbolicValueFactory.Ne(left, right);
        var ult = SymbolicValueFactory.ULt(left, right);
        var ugt = SymbolicValueFactory.UGt(right, left);
        
        // Assert
        Assert.True(eq.TryGetConcreteValue(out var eqVal));
        Assert.Equal(BigInteger.One, eqVal);
        
        Assert.True(ne.TryGetConcreteValue(out var neVal));
        Assert.Equal(BigInteger.One, neVal);
        
        Assert.True(ult.TryGetConcreteValue(out var ultVal));
        Assert.Equal(BigInteger.One, ultVal);
        
        Assert.True(ugt.TryGetConcreteValue(out var ugtVal));
        Assert.Equal(BigInteger.One, ugtVal);
    }
    
    [Fact]
    public void Extract_ConcreteValue_ComputesCorrectly()
    {
        // Arrange
        var value = SymbolicValueFactory.Word32(0x12345678);
        
        // Act
        var highByte = SymbolicValueFactory.Extract(value, 31, 24);
        var lowByte = SymbolicValueFactory.Extract(value, 7, 0);
        var middleWord = SymbolicValueFactory.Extract(value, 23, 8);
        
        // Assert
        Assert.True(highByte.TryGetConcreteValue(out var highVal));
        Assert.Equal(new BigInteger(0x12), highVal);
        Assert.Equal(8, highByte.SizeBits);
        
        Assert.True(lowByte.TryGetConcreteValue(out var lowVal));
        Assert.Equal(new BigInteger(0x78), lowVal);
        Assert.Equal(8, lowByte.SizeBits);
        
        Assert.True(middleWord.TryGetConcreteValue(out var middleVal));
        Assert.Equal(new BigInteger(0x3456), middleVal);
        Assert.Equal(16, middleWord.SizeBits);
    }
    
    [Fact]
    public void Concat_ConcreteValues_ComputesCorrectly()
    {
        // Arrange
        var high = SymbolicValueFactory.Word16(0x1234);
        var low = SymbolicValueFactory.Word16(0x5678);
        
        // Act
        var result = SymbolicValueFactory.Concat(high, low);
        
        // Assert
        Assert.Equal(32, result.SizeBits);
        Assert.True(result.TryGetConcreteValue(out var val));
        Assert.Equal(new BigInteger(0x12345678), val);
    }
    
    [Fact]
    public void ZeroExtend_ConcreteValue_ComputesCorrectly()
    {
        // Arrange
        var value = SymbolicValueFactory.Byte(0xFF);
        
        // Act
        var extended = SymbolicValueFactory.ZeroExtend(value, 16);
        
        // Assert
        Assert.Equal(16, extended.SizeBits);
        Assert.True(extended.TryGetConcreteValue(out var val));
        Assert.Equal(new BigInteger(0xFF), val);
    }
}

public class ConstraintSolverTests
{
    [Fact]
    public void Z3ConstraintSolver_InitializesCorrectly()
    {
        // Arrange & Act
        using var solver = ConstraintSolverFactory.CreateZ3Solver();
        
        // Assert
        Assert.NotNull(solver);
        Assert.Equal(0, solver.ConstraintCount);
    }
    
    [Fact]
    public void Z3ConstraintSolver_AddConstraint_UpdatesCount()
    {
        // Arrange
        using var solver = ConstraintSolverFactory.CreateZ3Solver();
        var variable = SymbolicValueFactory.Variable("x", 32);
        var value = SymbolicValueFactory.Word32(42);
        var constraint = new Constraint(SymbolicValueFactory.Eq(variable, value));
        
        // Act
        solver.AddConstraint(constraint);
        
        // Assert
        Assert.Equal(1, solver.ConstraintCount);
    }
    
    [Fact]
    public void Z3ConstraintSolver_SatisfiableConstraint_ReturnsSat()
    {
        // Arrange
        using var solver = ConstraintSolverFactory.CreateZ3Solver();
        var variable = SymbolicValueFactory.Variable("x", 32);
        var value = SymbolicValueFactory.Word32(42);
        var constraint = new Constraint(SymbolicValueFactory.Eq(variable, value));
        
        // Act
        solver.AddConstraint(constraint);
        var result = solver.CheckSatisfiability();
        
        // Assert
        Assert.Equal(SolverResult.Satisfiable, result);
    }
    
    [Fact]
    public void Z3ConstraintSolver_UnsatisfiableConstraint_ReturnsUnsat()
    {
        // Arrange
        using var solver = ConstraintSolverFactory.CreateZ3Solver();
        var variable = SymbolicValueFactory.Variable("x", 32);
        var value1 = SymbolicValueFactory.Word32(42);
        var value2 = SymbolicValueFactory.Word32(43);
        
        var constraint1 = new Constraint(SymbolicValueFactory.Eq(variable, value1));
        var constraint2 = new Constraint(SymbolicValueFactory.Eq(variable, value2));
        
        // Act
        solver.AddConstraint(constraint1);
        solver.AddConstraint(constraint2);
        var result = solver.CheckSatisfiability();
        
        // Assert
        Assert.Equal(SolverResult.Unsatisfiable, result);
    }
    
    [Fact]
    public void Z3ConstraintSolver_PushPop_WorksCorrectly()
    {
        // Arrange
        using var solver = ConstraintSolverFactory.CreateZ3Solver();
        var variable = SymbolicValueFactory.Variable("x", 32);
        var value1 = SymbolicValueFactory.Word32(42);
        var value2 = SymbolicValueFactory.Word32(43);
        
        var constraint1 = new Constraint(SymbolicValueFactory.Eq(variable, value1));
        var constraint2 = new Constraint(SymbolicValueFactory.Eq(variable, value2));
        
        // Act
        solver.AddConstraint(constraint1);
        Assert.Equal(SolverResult.Satisfiable, solver.CheckSatisfiability());
        
        solver.Push();
        solver.AddConstraint(constraint2);
        Assert.Equal(SolverResult.Unsatisfiable, solver.CheckSatisfiability());
        
        solver.Pop();
        var finalResult = solver.CheckSatisfiability();
        
        // Assert
        Assert.Equal(SolverResult.Satisfiable, finalResult);
    }
}