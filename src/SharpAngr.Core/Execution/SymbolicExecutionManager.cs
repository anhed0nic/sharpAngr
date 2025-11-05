using SharpAngr.Core.Symbolic;
using System.Collections.Concurrent;
using System.Numerics;
using CSEx.Core;

namespace SharpAngr.Core.Execution;

/// <summary>
/// Interface for path exploration strategies
/// </summary>
public interface IPathExplorer
{
    /// <summary>
    /// Add a new state to explore
    /// </summary>
    /// <param name="state">State to add</param>
    void AddState(ISimState state);
    
    /// <summary>
    /// Get the next state to explore
    /// </summary>
    /// <returns>Next state, or null if no more states</returns>
    ISimState? GetNextState();
    
    /// <summary>
    /// Check if there are more states to explore
    /// </summary>
    bool HasStates { get; }
    
    /// <summary>
    /// Get count of states waiting to be explored
    /// </summary>
    int StateCount { get; }
    
    /// <summary>
    /// Clear all pending states
    /// </summary>
    void Clear();
}

/// <summary>
/// Depth-First Search path exploration
/// </summary>
public class DfsPathExplorer : IPathExplorer
{
    private readonly Stack<ISimState> _states = new();
    
    public bool HasStates => _states.Count > 0;
    public int StateCount => _states.Count;
    
    public void AddState(ISimState state)
    {
        _states.Push(state);
    }
    
    public ISimState? GetNextState()
    {
        return _states.Count > 0 ? _states.Pop() : null;
    }
    
    public void Clear()
    {
        _states.Clear();
    }
}

/// <summary>
/// Breadth-First Search path exploration
/// </summary>
public class BfsPathExplorer : IPathExplorer
{
    private readonly Queue<ISimState> _states = new();
    
    public bool HasStates => _states.Count > 0;
    public int StateCount => _states.Count;
    
    public void AddState(ISimState state)
    {
        _states.Enqueue(state);
    }
    
    public ISimState? GetNextState()
    {
        return _states.Count > 0 ? _states.Dequeue() : null;
    }
    
    public void Clear()
    {
        _states.Clear();
    }
}

/// <summary>
/// Priority-based path exploration
/// </summary>
public class PriorityPathExplorer : IPathExplorer
{
    private readonly PriorityQueue<ISimState, double> _states = new();
    private readonly Func<ISimState, double> _priorityFunction;
    
    public bool HasStates => _states.Count > 0;
    public int StateCount => _states.Count;
    
    public PriorityPathExplorer(Func<ISimState, double> priorityFunction)
    {
        _priorityFunction = priorityFunction;
    }
    
    public void AddState(ISimState state)
    {
        var priority = _priorityFunction(state);
        _states.Enqueue(state, priority);
    }
    
    public ISimState? GetNextState()
    {
        return _states.Count > 0 ? _states.Dequeue() : null;
    }
    
    public void Clear()
    {
        _states.Clear();
    }
}

/// <summary>
/// Symbolic execution manager for coordinating path exploration
/// </summary>
public class SymbolicExecutionManager
{
    private readonly IPathExplorer _pathExplorer;
    private readonly List<ISimState> _deadStates;
    private readonly List<ISimState> _foundStates;
    private List<ISimState>? _activeStates;
    
    public SymbolicExecutionManager(IPathExplorer? pathExplorer = null)
    {
        _pathExplorer = pathExplorer ?? new DfsPathExplorer();
        _deadStates = new List<ISimState>();
        _foundStates = new List<ISimState>();
    }
    
    /// <summary>
    /// Constructor with initial state and service provider (compatibility)
    /// </summary>
    public SymbolicExecutionManager(ISimState initialState, IServiceProvider serviceProvider)
    {
        _pathExplorer = new DfsPathExplorer();
        _deadStates = new List<ISimState>();
        _foundStates = new List<ISimState>();
        
        // Add the initial state to active states
        _activeStates = new List<ISimState> { initialState };
    }
    
    /// <summary>
    /// All states that have terminated or errored
    /// </summary>
    public IReadOnlyList<ISimState> DeadStates => _deadStates.AsReadOnly();
    
    /// <summary>
    /// States that met the find condition
    /// </summary>
    public IReadOnlyList<ISimState> FoundStates => _foundStates.AsReadOnly();
    
    /// <summary>
    /// Currently active states for symbolic execution
    /// </summary>
    public IReadOnlyList<ISimState> Active => _activeStates?.AsReadOnly() ?? new List<ISimState>().AsReadOnly();
    
    /// <summary>
    /// Execute one step of symbolic execution
    /// </summary>
    public void Step()
    {
        if (_activeStates == null || !_activeStates.Any())
            return;
            
        var currentState = _activeStates.First();
        _activeStates.RemoveAt(0);
        
        // Perform one step of execution (placeholder implementation)
        // This would normally involve instruction lifting and symbolic execution
        // For now, just move the state to dead states
        _deadStates.Add(currentState);
    }
    
    /// <summary>
    /// Remove active states that match the given predicate
    /// </summary>
    /// <param name="predicate">Condition for states to remove</param>
    /// <returns>Number of states removed</returns>
    public int RemoveActiveStates(Func<ISimState, bool> predicate)
    {
        if (_activeStates == null)
            return 0;
            
        var toRemove = _activeStates.Where(predicate).ToList();
        foreach (var state in toRemove)
        {
            _activeStates.Remove(state);
        }
        return toRemove.Count;
    }
    
    /// <summary>
    /// Active states still being explored
    /// </summary>
    public int ActiveStateCount => _pathExplorer.StateCount;
    
    /// <summary>
    /// Explore paths until a condition is met or no more paths exist
    /// </summary>
    /// <param name="initialState">Initial execution state</param>
    /// <param name="findCondition">Condition to find (optional)</param>
    /// <param name="avoidCondition">Condition to avoid (optional)</param>
    /// <param name="maxSteps">Maximum steps per path</param>
    /// <param name="maxStates">Maximum total states to explore</param>
    /// <returns>Exploration results</returns>
    public ExplorationResult Explore(ISimState initialState, 
                                   Func<ISimState, bool>? findCondition = null,
                                   Func<ISimState, bool>? avoidCondition = null,
                                   int maxSteps = 1000,
                                   int maxStates = 10000)
    {
        _pathExplorer.Clear();
        _deadStates.Clear();
        _foundStates.Clear();
        
        _pathExplorer.AddState(initialState);
        
        var exploredStates = 0;
        var startTime = DateTime.UtcNow;
        
        while (_pathExplorer.HasStates && exploredStates < maxStates)
        {
            var current = _pathExplorer.GetNextState();
            if (current == null) break;
            
            exploredStates++;
            
            // Check avoid condition
            if (avoidCondition?.Invoke(current) == true)
            {
                current.Status = SimStateStatus.Terminated;
                _deadStates.Add(current);
                continue;
            }
            
            // Check find condition
            if (findCondition?.Invoke(current) == true)
            {
                _foundStates.Add(current);
                continue;
            }
            
            // Check if state is still active
            if (current.Status != SimStateStatus.Active)
            {
                _deadStates.Add(current);
                continue;
            }
            
            // Step the state and add successors
            try
            {
                var successors = current.Step();
                foreach (var successor in successors)
                {
                    if (successor.Status == SimStateStatus.Active)
                    {
                        _pathExplorer.AddState(successor);
                    }
                    else
                    {
                        _deadStates.Add(successor);
                    }
                }
            }
            catch (Exception)
            {
                current.Status = SimStateStatus.Errored;
                _deadStates.Add(current);
            }
        }
        
        var endTime = DateTime.UtcNow;
        
        return new ExplorationResult
        {
            FoundStates = _foundStates.ToList(),
            DeadStates = _deadStates.ToList(),
            ExploredStateCount = exploredStates,
            Duration = endTime - startTime,
            CompletedExploration = !_pathExplorer.HasStates
        };
    }
    
    /// <summary>
    /// Find states that satisfy a condition
    /// </summary>
    /// <param name="initialState">Initial state</param>
    /// <param name="condition">Condition to find</param>
    /// <param name="maxSteps">Maximum steps</param>
    /// <returns>States that satisfy the condition</returns>
    public List<ISimState> Find(ISimState initialState, Func<ISimState, bool> condition, int maxSteps = 1000)
    {
        var result = Explore(initialState, condition, maxSteps: maxSteps);
        return result.FoundStates;
    }
    
    /// <summary>
    /// Explore all paths avoiding certain conditions
    /// </summary>
    /// <param name="initialState">Initial state</param>
    /// <param name="avoidCondition">Condition to avoid</param>
    /// <param name="maxSteps">Maximum steps</param>
    /// <returns>All reachable states</returns>
    public List<ISimState> ExploreAll(ISimState initialState, Func<ISimState, bool>? avoidCondition = null, int maxSteps = 1000)
    {
        var result = Explore(initialState, avoidCondition: avoidCondition, maxSteps: maxSteps);
        var allStates = new List<ISimState>();
        allStates.AddRange(result.FoundStates);
        allStates.AddRange(result.DeadStates);
        return allStates;
    }
}

/// <summary>
/// Results of symbolic execution exploration
/// </summary>
public class ExplorationResult
{
    /// <summary>
    /// States that met the find condition
    /// </summary>
    public List<ISimState> FoundStates { get; set; } = new();
    
    /// <summary>
    /// States that terminated or errored
    /// </summary>
    public List<ISimState> DeadStates { get; set; } = new();
    
    /// <summary>
    /// Total number of states explored
    /// </summary>
    public int ExploredStateCount { get; set; }
    
    /// <summary>
    /// Time taken for exploration
    /// </summary>
    public TimeSpan Duration { get; set; }
    
    /// <summary>
    /// Whether exploration completed (no more states to explore)
    /// </summary>
    public bool CompletedExploration { get; set; }
}

/// <summary>
/// Extension methods for common symbolic execution patterns
/// </summary>
public static class SymbolicExecutionExtensions
{
    /// <summary>
    /// Find states where instruction pointer equals a specific address
    /// </summary>
    public static List<ISimState> FindAddress(this SymbolicExecutionManager manager, 
                                             ISimState initialState, ulong targetAddress)
    {
        return manager.Find(initialState, state =>
            state.InstructionPointer.TryGetConcreteValue(out var ip) && 
            (ulong)ip == targetAddress);
    }
    
    /// <summary>
    /// Find states where a register has a specific value
    /// </summary>
    public static List<ISimState> FindRegisterValue(this SymbolicExecutionManager manager,
                                                   ISimState initialState, Register register, BigInteger value)
    {
        return manager.Find(initialState, state =>
        {
            var regValue = state.ReadRegister(register);
            return regValue.TryGetConcreteValue(out var concrete) && concrete == value;
        });
    }
    
    /// <summary>
    /// Find states where memory at an address contains a specific value
    /// </summary>
    public static List<ISimState> FindMemoryValue(this SymbolicExecutionManager manager,
                                                 ISimState initialState, ulong address, BigInteger value, int sizeBytes = 4)
    {
        return manager.Find(initialState, state =>
        {
            var addr = SymbolicValueFactory.Concrete(address, state.InstructionPointer.SizeBits);
            var memValue = state.ReadMemory(addr, sizeBytes);
            return memValue.TryGetConcreteValue(out var concrete) && concrete == value;
        });
    }
}