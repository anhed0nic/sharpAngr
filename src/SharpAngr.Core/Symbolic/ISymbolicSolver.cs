using Microsoft.Z3;
using System.Numerics;
using Z3Solver = Microsoft.Z3.Solver;

namespace SharpAngr.Core.Symbolic;

/// <summary>
/// Interface for symbolic constraint solvers
/// </summary>
public interface ISymbolicSolver : IDisposable
{
    /// <summary>
    /// Add a constraint to the solver
    /// </summary>
    void AddConstraint(ISymbolicValue constraint);
    
    /// <summary>
    /// Check if the current constraints are satisfiable
    /// </summary>
    bool CheckSat();
    
    /// <summary>
    /// Evaluate a symbolic value to get a concrete value
    /// </summary>
    ulong Eval(ISymbolicValue value);
    
    /// <summary>
    /// Evaluate a symbolic value to get up to 'count' possible concrete values
    /// </summary>
    List<ulong> EvalUpto(ISymbolicValue value, int count);
    
    /// <summary>
    /// Get the minimum possible value for a symbolic value
    /// </summary>
    ulong Min(ISymbolicValue value);
    
    /// <summary>
    /// Get the maximum possible value for a symbolic value
    /// </summary>
    ulong Max(ISymbolicValue value);
    
    /// <summary>
    /// Create a new solver state by pushing the current context
    /// </summary>
    void Push();
    
    /// <summary>
    /// Restore the previous solver state by popping the context
    /// </summary>
    void Pop();
    
    /// <summary>
    /// Reset the solver state
    /// </summary>
    void Reset();
    
    /// <summary>
    /// Get a copy of all current constraints
    /// </summary>
    IReadOnlyList<ISymbolicValue> GetConstraints();
    
    /// <summary>
    /// Get model for a specific symbolic value
    /// </summary>
    /// <param name="value">Symbolic value to get model for</param>
    /// <returns>Model value</returns>
    ISymbolicValue GetModel(ISymbolicValue value);
}

/// <summary>
/// Z3-based symbolic constraint solver implementation
/// </summary>
public class Z3SymbolicSolver : ISymbolicSolver
{
    private readonly Context _context;
    private readonly Z3Solver _solver;
    private readonly List<ISymbolicValue> _constraints;

    public Z3SymbolicSolver()
    {
        _context = new Context();
        _solver = _context.MkSolver();
        _constraints = new List<ISymbolicValue>();
    }

    public void AddConstraint(ISymbolicValue constraint)
    {
        if (constraint == null)
            throw new ArgumentNullException(nameof(constraint));
            
        _constraints.Add(constraint);
        var z3Expr = constraint.GetZ3Expression(_context);
        
        if (z3Expr is BoolExpr boolExpr)
        {
            _solver.Add(boolExpr);
        }
        else
        {
            throw new ArgumentException("Constraint must be a boolean expression", nameof(constraint));
        }
    }

    public bool CheckSat()
    {
        var result = _solver.Check();
        return result == Status.SATISFIABLE;
    }

    public ulong Eval(ISymbolicValue value)
    {
        if (value == null)
            throw new ArgumentNullException(nameof(value));

        // If it's concrete, return the concrete value
        if (value.IsConcrete && value.TryGetConcreteValue(out var concreteValue))
        {
            return (ulong)concreteValue;
        }

        // Check if satisfiable first
        if (!CheckSat())
        {
            throw new InvalidOperationException("No satisfying assignment found");
        }

        var model = _solver.Model;
        var z3Expr = value.GetZ3Expression(_context);
        var result = model.Eval(z3Expr, true);

        if (result is BitVecNum bvNum)
        {
            return bvNum.UInt64;
        }
        else if (result is IntNum intNum)
        {
            return (ulong)intNum.Int64;
        }
        else
        {
            throw new InvalidOperationException($"Cannot evaluate expression to concrete value: {result}");
        }
    }

    public List<ulong> EvalUpto(ISymbolicValue value, int count)
    {
        if (value == null)
            throw new ArgumentNullException(nameof(value));
        if (count <= 0)
            throw new ArgumentException("Count must be positive", nameof(count));

        var results = new List<ulong>();
        var z3Expr = value.GetZ3Expression(_context);

        // If it's concrete, just return that value
        if (value.IsConcrete && value.TryGetConcreteValue(out var concreteValue))
        {
            results.Add((ulong)concreteValue);
            return results;
        }

        // Find multiple solutions by adding exclusion constraints
        for (int i = 0; i < count; i++)
        {
            if (!CheckSat())
                break;

            var model = _solver.Model;
            var result = model.Eval(z3Expr, true);
            
            if (result is BitVecNum bvNum)
            {
                var value_ulong = bvNum.UInt64;
                results.Add(value_ulong);
                
                // Add constraint to exclude this value in next iteration
                var excludeConstraint = _context.MkNot(_context.MkEq(z3Expr, result));
                _solver.Add(excludeConstraint);
            }
            else if (result is IntNum intNum)
            {
                var value_ulong = (ulong)intNum.Int64;
                results.Add(value_ulong);
                
                // Add constraint to exclude this value in next iteration
                var excludeConstraint = _context.MkNot(_context.MkEq(z3Expr, result));
                _solver.Add(excludeConstraint);
            }
            else
            {
                break; // Cannot handle this type
            }
        }

        return results;
    }

    public ulong Min(ISymbolicValue value)
    {
        if (value == null)
            throw new ArgumentNullException(nameof(value));

        if (value.IsConcrete && value.TryGetConcreteValue(out var concreteValue))
        {
            return (ulong)concreteValue;
        }

        // This is a simplified implementation
        // A more sophisticated version would use optimization features
        return Eval(value);
    }

    public ulong Max(ISymbolicValue value)
    {
        if (value == null)
            throw new ArgumentNullException(nameof(value));

        if (value.IsConcrete && value.TryGetConcreteValue(out var concreteValue))
        {
            return (ulong)concreteValue;
        }

        // This is a simplified implementation
        // A more sophisticated version would use optimization features
        return Eval(value);
    }

    public void Push()
    {
        _solver.Push();
    }

    public void Pop()
    {
        _solver.Pop();
    }

    public void Reset()
    {
        _solver.Reset();
        _constraints.Clear();
    }

    public IReadOnlyList<ISymbolicValue> GetConstraints()
    {
        return _constraints.AsReadOnly();
    }

    public ISymbolicValue GetModel(ISymbolicValue value)
    {
        if (_solver.Check() == Status.SATISFIABLE)
        {
            var model = _solver.Model;
            // For now, return the original value - this would need proper Z3 model evaluation
            return value;
        }
        throw new InvalidOperationException("Cannot get model for unsatisfiable constraints");
    }

    public void Dispose()
    {
        _solver?.Dispose();
        _context?.Dispose();
        GC.SuppressFinalize(this);
    }
}