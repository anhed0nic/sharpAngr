using Microsoft.Extensions.Logging;
using Microsoft.Z3;
using SharpAngr.Core.Symbolic;
using System.Numerics;

namespace SharpAngr.Core.Solver;

/// <summary>
/// Represents a constraint in the symbolic execution
/// </summary>
public class Constraint
{
    public ISymbolicValue Expression { get; }
    public string? Description { get; }

    public Constraint(ISymbolicValue expression, string? description = null)
    {
        Expression = expression ?? throw new ArgumentNullException(nameof(expression));
        Description = description;
    }

    public override string ToString() => Description ?? Expression.PrettyPrint();
}

/// <summary>
/// Result of a constraint solver query
/// </summary>
public enum SolverResult
{
    Satisfiable,
    Unsatisfiable,
    Unknown,
    Timeout
}

/// <summary>
/// Model assignment for symbolic variables
/// </summary>
public class SolverModel
{
    private readonly Dictionary<Guid, BigInteger> _assignments = new();

    public void AddAssignment(Guid variableId, BigInteger value)
    {
        _assignments[variableId] = value;
    }

    public bool TryGetValue(SymbolicVariable variable, out BigInteger value)
    {
        return _assignments.TryGetValue(variable.Id, out value);
    }

    public IReadOnlyDictionary<Guid, BigInteger> Assignments => _assignments;
}

/// <summary>
/// Interface for constraint solvers
/// </summary>
public interface IConstraintSolver : IDisposable
{
    /// <summary>
    /// Add a constraint to the solver
    /// </summary>
    void AddConstraint(Constraint constraint);
    
    /// <summary>
    /// Add multiple constraints to the solver
    /// </summary>
    void AddConstraints(IEnumerable<Constraint> constraints);
    
    /// <summary>
    /// Check if the current constraints are satisfiable
    /// </summary>
    SolverResult CheckSatisfiability(TimeSpan? timeout = null);
    
    /// <summary>
    /// Get a model if the constraints are satisfiable
    /// </summary>
    SolverModel? GetModel();
    
    /// <summary>
    /// Push a new constraint context (for backtracking)
    /// </summary>
    void Push();
    
    /// <summary>
    /// Pop the most recent constraint context
    /// </summary>
    void Pop();
    
    /// <summary>
    /// Get the number of constraints
    /// </summary>
    int ConstraintCount { get; }
    
    /// <summary>
    /// Clear all constraints
    /// </summary>
    void Clear();
    
    /// <summary>
    /// Create a bit vector with concrete value (compatibility method)
    /// </summary>
    ISymbolicValue CreateBitVector(ulong value, int sizeBits);
    
    /// <summary>
    /// Create a bit vector with concrete value (32-bit convenience)
    /// </summary>
    ISymbolicValue CreateBitVector(uint value, int sizeBits);
    
    /// <summary>
    /// Create a copy of this solver for state forking
    /// </summary>
    IConstraintSolver Copy();
}

/// <summary>
/// Z3-based constraint solver implementation
/// </summary>
public class Z3ConstraintSolver : IConstraintSolver
{
    private readonly Context _context;
    private readonly Microsoft.Z3.Solver _solver;
    private readonly ILogger<Z3ConstraintSolver> _logger;
    private readonly Dictionary<Guid, BitVecExpr> _variableCache = new();
    private bool _disposed = false;

    public Z3ConstraintSolver(ILogger<Z3ConstraintSolver>? logger = null)
    {
        _logger = logger ?? LoggerFactory.Create(builder => builder.AddConsole()).CreateLogger<Z3ConstraintSolver>();
        
        // Create Z3 context with optimized settings
        var config = new Dictionary<string, string>
        {
            ["model"] = "true",
            ["proof"] = "false",
            ["timeout"] = "10000"  // 10 second default timeout
        };
        
        _context = new Context(config);
        _solver = _context.MkSolver();
        
        Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(_logger, "Initialized Z3 constraint solver");
    }

    public int ConstraintCount => (int)_solver.NumAssertions;

    public void AddConstraint(Constraint constraint)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(Z3ConstraintSolver));
        
        try
        {
            var z3Expr = constraint.Expression.GetZ3Expression(_context);
            
            // Ensure we have a boolean expression for assertion
            BoolExpr boolExpr;
            if (z3Expr is BoolExpr be)
            {
                boolExpr = be;
            }
            else if (z3Expr is BitVecExpr bve)
            {
                // Convert bit vector to boolean (non-zero)
                boolExpr = _context.MkNot(_context.MkEq(bve, _context.MkBV(0, bve.SortSize)));
            }
            else
            {
                throw new InvalidOperationException($"Cannot convert {z3Expr.GetType()} to boolean constraint");
            }
            
            _solver.Assert(boolExpr);
            
            _logger.LogTrace("Added constraint: {Constraint}", constraint);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to add constraint: {Constraint}", constraint);
            throw;
        }
    }

    public void AddConstraints(IEnumerable<Constraint> constraints)
    {
        foreach (var constraint in constraints)
        {
            AddConstraint(constraint);
        }
    }

    public SolverResult CheckSatisfiability(TimeSpan? timeout = null)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(Z3ConstraintSolver));
        
        try
        {
            if (timeout.HasValue)
            {
                _solver.Set("timeout", (uint)timeout.Value.TotalMilliseconds);
            }
            
            var result = _solver.Check();
            var solverResult = result switch
            {
                Status.SATISFIABLE => SolverResult.Satisfiable,
                Status.UNSATISFIABLE => SolverResult.Unsatisfiable,
                Status.UNKNOWN => SolverResult.Unknown,
                _ => SolverResult.Unknown
            };
            
            _logger.LogTrace("Solver check result: {Result} ({ConstraintCount} constraints)", 
                solverResult, ConstraintCount);
                
            return solverResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking satisfiability");
            return SolverResult.Unknown;
        }
    }

    public SolverModel? GetModel()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(Z3ConstraintSolver));
        
        try
        {
            var z3Model = _solver.Model;
            if (z3Model == null)
            {
                return null;
            }

            var model = new SolverModel();
            
            // Extract variable assignments from Z3 model
            foreach (var decl in z3Model.Decls)
            {
                var constDecl = _context.MkConst(decl);
                var interp = z3Model.Eval(constDecl, true);
                if (interp is BitVecNum bvNum)
                {
                    // Parse variable ID from name (format: name_id)
                    var declName = decl.Name.ToString();
                    var lastUnderscore = declName.LastIndexOf('_');
                    if (lastUnderscore >= 0 && lastUnderscore < declName.Length - 1)
                    {
                        var idStr = declName.Substring(lastUnderscore + 1);
                        if (Guid.TryParse(idStr.PadRight(32, '0'), out var variableId))
                        {
                            var value = BigInteger.Parse(bvNum.BigInteger.ToString());
                            model.AddAssignment(variableId, value);
                        }
                    }
                }
            }
            
            _logger.LogTrace("Generated model with {AssignmentCount} assignments", model.Assignments.Count);
            return model;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting model");
            return null;
        }
    }

    public void Push()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(Z3ConstraintSolver));
        _solver.Push();
        _logger.LogTrace("Pushed solver context");
    }

    public void Pop()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(Z3ConstraintSolver));
        _solver.Pop();
        _logger.LogTrace("Popped solver context");
    }

    public void Clear()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(Z3ConstraintSolver));
        _solver.Reset();
        _variableCache.Clear();
        Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(_logger, "Cleared all constraints");
    }

    public ISymbolicValue CreateBitVector(ulong value, int sizeBits)
    {
        return SymbolicValueFactory.Concrete(value, sizeBits);
    }

    public ISymbolicValue CreateBitVector(uint value, int sizeBits)
    {
        return SymbolicValueFactory.Concrete(value, sizeBits);
    }

    public IConstraintSolver Copy()
    {
        var copy = new Z3ConstraintSolver(_logger);
        
        // Copy all constraints
        foreach (var assertion in _solver.Assertions)
        {
            // This is a simplified copy - in practice we'd need to properly translate constraints
            // For now, just create a new solver (constraints would be re-added by the state copy)
        }
        
        return copy;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _solver?.Dispose();
            _context?.Dispose();
            _disposed = true;
            Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(_logger, "Disposed Z3 constraint solver");
        }
    }
}

/// <summary>
/// Default constraint solver implementation (alias for Z3ConstraintSolver)
/// </summary>
public class ConstraintSolver : Z3ConstraintSolver
{
    public ConstraintSolver(ILogger? logger = null) : base(logger as ILogger<Z3ConstraintSolver>)
    {
    }
}

/// <summary>
/// Factory for creating constraint solvers
/// </summary>
public static class ConstraintSolverFactory
{
    public static IConstraintSolver CreateZ3Solver(ILogger? logger = null)
    {
        return new Z3ConstraintSolver(logger as ILogger<Z3ConstraintSolver>);
    }
}