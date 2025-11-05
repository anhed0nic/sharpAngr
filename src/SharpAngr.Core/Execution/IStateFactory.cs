using Microsoft.Extensions.Logging;
using SharpAngr.Core.Memory;
using SharpAngr.Core.Solver;
using SharpAngr.Core.Architecture;

namespace SharpAngr.Core.Execution;

/// <summary>
/// Interface for creating symbolic execution states
/// </summary>
public interface IStateFactory
{
    /// <summary>
    /// Create a new symbolic execution state
    /// </summary>
    SimState CreateState(ulong address, IArchitecture architecture);
    
    /// <summary>
    /// Create a state from an existing state (copy)
    /// </summary>
    SimState CreateState(SimState parentState);
    
    /// <summary>
    /// Create a blank state with default values
    /// </summary>
    SimState CreateBlankState(IArchitecture architecture);
}

/// <summary>
/// Default state factory implementation
/// </summary>
public class StateFactory : IStateFactory
{
    private readonly ILogger<StateFactory>? _logger;

    public StateFactory(ILogger<StateFactory>? logger = null)
    {
        _logger = logger;
    }

    public SimState CreateState(ulong address, IArchitecture architecture)
    {
        _logger?.LogDebug(new EventId(6), "Creating state at address 0x{Address:X} for {Architecture}", address, architecture.Name);
        
        var solver = new ConstraintSolver(_logger);
        // Pass null for wrong logger types - constructors support null
        var memory = new SymbolicMemory(solver, null);
        var registers = new RegisterState(architecture.ToArchId(), solver, _logger);
        
        var state = new SimState(address, registers, memory, solver, null);
        
        return state;
    }

    public SimState CreateState(SimState parentState)
    {
        if (parentState == null)
            throw new ArgumentNullException(nameof(parentState));

        _logger?.LogDebug(new EventId(7), "Creating state from parent state at 0x{Address:X}", parentState.Address);
        
        // Create a copy of the parent state
        var newState = parentState.Copy();
        return (SimState)newState;
    }

    public SimState CreateBlankState(IArchitecture architecture)
    {
        _logger?.LogDebug(new EventId(8), "Creating blank state for {Architecture}", architecture.Name);
        
        // Create a state with no specific address (0x0)
        return CreateState(0, architecture);
    }
}