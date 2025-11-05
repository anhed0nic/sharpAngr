using SharpAngr.Core.Analysis.ControlFlow;
using SharpAngr.Core.Common;

namespace SharpAngr.Core.Analysis.Framework;

/// <summary>
/// Base class for forward analysis passes that traverse the CFG in topological order
/// and compute information flowing forward through the program.
/// </summary>
public abstract class ForwardAnalysis<TState>
    where TState : class, new()
{
    protected readonly CFGFast Cfg;
    private readonly Dictionary<BasicBlock, TState> _blockStates;
    private readonly Dictionary<BasicBlock, TState> _blockEntryStates;
    private readonly Dictionary<BasicBlock, TState> _blockExitStates;
    
    protected ForwardAnalysis(CFGFast cfg)
    {
        Cfg = cfg;
        _blockStates = new Dictionary<BasicBlock, TState>();
        _blockEntryStates = new Dictionary<BasicBlock, TState>();
        _blockExitStates = new Dictionary<BasicBlock, TState>();
    }
    
    /// <summary>
    /// Get the analysis state at the entry of a basic block
    /// </summary>
    public TState GetEntryState(BasicBlock block)
    {
        return _blockEntryStates.GetValueOrDefault(block, CreateInitialState());
    }
    
    /// <summary>
    /// Get the analysis state at the exit of a basic block
    /// </summary>
    public TState GetExitState(BasicBlock block)
    {
        return _blockExitStates.GetValueOrDefault(block, CreateInitialState());
    }
    
    /// <summary>
    /// Get the current working state for a basic block
    /// </summary>
    public TState GetState(BasicBlock block)
    {
        return _blockStates.GetValueOrDefault(block, CreateInitialState());
    }
    
    /// <summary>
    /// Run the forward analysis
    /// </summary>
    public virtual void Analyze()
    {
        InitializeAnalysis();
        
        var worklist = new Queue<BasicBlock>();
        var inWorklist = new HashSet<BasicBlock>();
        
        // Add all blocks to initial worklist
        foreach (var block in Cfg.BasicBlocks.Values)
        {
            worklist.Enqueue(block);
            inWorklist.Add(block);
        }
        
        while (worklist.Count > 0)
        {
            var block = worklist.Dequeue();
            inWorklist.Remove(block);
            
            // Compute entry state by merging predecessor exit states
            var entryState = ComputeEntryState(block);
            var previousEntryState = _blockEntryStates.GetValueOrDefault(block);
            
            // Check if entry state changed
            if (previousEntryState == null || !StatesEqual(entryState, previousEntryState))
            {
                _blockEntryStates[block] = entryState;
                
                // Process the block
                var exitState = ProcessBlock(block, entryState);
                var previousExitState = _blockExitStates.GetValueOrDefault(block);
                
                // Check if exit state changed
                if (previousExitState == null || !StatesEqual(exitState, previousExitState))
                {
                    _blockExitStates[block] = exitState;
                    
                    // Add successors to worklist
                    foreach (var successor in block.Successors)
                    {
                        if (!inWorklist.Contains(successor))
                        {
                            worklist.Enqueue(successor);
                            inWorklist.Add(successor);
                        }
                    }
                }
            }
        }
        
        FinalizeAnalysis();
    }
    
    /// <summary>
    /// Initialize analysis state before starting
    /// </summary>
    protected virtual void InitializeAnalysis()
    {
        // Default implementation does nothing
    }
    
    /// <summary>
    /// Finalize analysis after completion
    /// </summary>
    protected virtual void FinalizeAnalysis()
    {
        // Default implementation does nothing
    }
    
    /// <summary>
    /// Create the initial state for the analysis
    /// </summary>
    protected abstract TState CreateInitialState();
    
    /// <summary>
    /// Compute the entry state for a block by merging predecessor states
    /// </summary>
    protected virtual TState ComputeEntryState(BasicBlock block)
    {
        if (block.Predecessors.Count == 0)
        {
            return CreateInitialState();
        }
        
        TState? mergedState = null;
        
        foreach (var predecessor in block.Predecessors)
        {
            var predExitState = _blockExitStates.GetValueOrDefault(predecessor);
            if (predExitState != null)
            {
                if (mergedState == null)
                {
                    mergedState = CloneState(predExitState);
                }
                else
                {
                    mergedState = MergeStates(mergedState, predExitState);
                }
            }
        }
        
        return mergedState ?? CreateInitialState();
    }
    
    /// <summary>
    /// Process a basic block and return the exit state
    /// </summary>
    protected virtual TState ProcessBlock(BasicBlock block, TState entryState)
    {
        var currentState = CloneState(entryState);
        _blockStates[block] = currentState;
        
        foreach (var instruction in block.Instructions)
        {
            currentState = ProcessInstruction(instruction, currentState);
        }
        
        return currentState;
    }
    
    /// <summary>
    /// Process a single instruction and update the state
    /// </summary>
    protected abstract TState ProcessInstruction(Instruction instruction, TState state);
    
    /// <summary>
    /// Merge two analysis states
    /// </summary>
    protected abstract TState MergeStates(TState state1, TState state2);
    
    /// <summary>
    /// Clone an analysis state
    /// </summary>
    protected abstract TState CloneState(TState state);
    
    /// <summary>
    /// Check if two states are equal
    /// </summary>
    protected abstract bool StatesEqual(TState state1, TState state2);
    
    /// <summary>
    /// Get all blocks in topological order for processing
    /// </summary>
    protected virtual IEnumerable<BasicBlock> GetBlocksInOrder()
    {
        return TopologicalSort();
    }
    
    private IEnumerable<BasicBlock> TopologicalSort()
    {
        var visited = new HashSet<BasicBlock>();
        var result = new List<BasicBlock>();
        
        // Start from function entry points
        foreach (var function in Cfg.Functions.Values)
        {
            if (function.EntryBlock != null && !visited.Contains(function.EntryBlock))
            {
                TopologicalSortHelper(function.EntryBlock, visited, result);
            }
        }
        
        // Handle any remaining unvisited blocks
        foreach (var block in Cfg.BasicBlocks.Values)
        {
            if (!visited.Contains(block))
            {
                TopologicalSortHelper(block, visited, result);
            }
        }
        
        return result;
    }
    
    private void TopologicalSortHelper(BasicBlock block, HashSet<BasicBlock> visited, List<BasicBlock> result)
    {
        if (visited.Contains(block))
            return;
            
        visited.Add(block);
        
        foreach (var successor in block.Successors)
        {
            TopologicalSortHelper(successor, visited, result);
        }
        
        result.Insert(0, block); // Insert at beginning for reverse postorder
    }
}

/// <summary>
/// Analysis visitor pattern for processing instructions during analysis
/// </summary>
public abstract class AnalysisVisitor<TState>
    where TState : class
{
    /// <summary>
    /// Visit an instruction and update the analysis state
    /// </summary>
    public abstract TState Visit(Instruction instruction, TState state);
    
    /// <summary>
    /// Visit a specific instruction type
    /// </summary>
    protected virtual TState VisitInstruction(Instruction instruction, TState state)
    {
        var mnemonic = instruction.Mnemonic.ToLowerInvariant();
        
        return mnemonic switch
        {
            "mov" => VisitMov(instruction, state),
            "add" => VisitAdd(instruction, state),
            "sub" => VisitSub(instruction, state),
            "mul" => VisitMul(instruction, state),
            "div" => VisitDiv(instruction, state),
            "push" => VisitPush(instruction, state),
            "pop" => VisitPop(instruction, state),
            "call" => VisitCall(instruction, state),
            "ret" => VisitRet(instruction, state),
            "jmp" => VisitJmp(instruction, state),
            "je" or "jne" or "jl" or "jle" or "jg" or "jge" => VisitConditionalJump(instruction, state),
            "cmp" => VisitCmp(instruction, state),
            "test" => VisitTest(instruction, state),
            _ => VisitGeneric(instruction, state)
        };
    }
    
    protected virtual TState VisitMov(Instruction instruction, TState state) => state;
    protected virtual TState VisitAdd(Instruction instruction, TState state) => state;
    protected virtual TState VisitSub(Instruction instruction, TState state) => state;
    protected virtual TState VisitMul(Instruction instruction, TState state) => state;
    protected virtual TState VisitDiv(Instruction instruction, TState state) => state;
    protected virtual TState VisitPush(Instruction instruction, TState state) => state;
    protected virtual TState VisitPop(Instruction instruction, TState state) => state;
    protected virtual TState VisitCall(Instruction instruction, TState state) => state;
    protected virtual TState VisitRet(Instruction instruction, TState state) => state;
    protected virtual TState VisitJmp(Instruction instruction, TState state) => state;
    protected virtual TState VisitConditionalJump(Instruction instruction, TState state) => state;
    protected virtual TState VisitCmp(Instruction instruction, TState state) => state;
    protected virtual TState VisitTest(Instruction instruction, TState state) => state;
    protected virtual TState VisitGeneric(Instruction instruction, TState state) => state;
}

/// <summary>
/// Analysis scheduling and dependency management
/// </summary>
public class AnalysisScheduler
{
    private readonly List<IAnalysisPass> _passes;
    private readonly Dictionary<Type, HashSet<Type>> _dependencies;
    
    public AnalysisScheduler()
    {
        _passes = new List<IAnalysisPass>();
        _dependencies = new Dictionary<Type, HashSet<Type>>();
    }
    
    /// <summary>
    /// Add an analysis pass to the scheduler
    /// </summary>
    public void AddPass<T>(T pass) where T : IAnalysisPass
    {
        _passes.Add(pass);
    }
    
    /// <summary>
    /// Add a dependency between analysis passes
    /// </summary>
    public void AddDependency<TDependent, TDependency>()
        where TDependent : IAnalysisPass
        where TDependency : IAnalysisPass
    {
        var dependentType = typeof(TDependent);
        var dependencyType = typeof(TDependency);
        
        if (!_dependencies.ContainsKey(dependentType))
        {
            _dependencies[dependentType] = new HashSet<Type>();
        }
        
        _dependencies[dependentType].Add(dependencyType);
    }
    
    /// <summary>
    /// Run all passes in dependency order
    /// </summary>
    public void RunAnalyses(CFGFast cfg)
    {
        var orderedPasses = TopologicalSort();
        
        foreach (var pass in orderedPasses)
        {
            pass.Run(cfg);
        }
    }
    
    private List<IAnalysisPass> TopologicalSort()
    {
        var visited = new HashSet<Type>();
        var result = new List<IAnalysisPass>();
        var passMap = _passes.ToDictionary(p => p.GetType(), p => p);
        
        foreach (var pass in _passes)
        {
            if (!visited.Contains(pass.GetType()))
            {
                TopologicalSortHelper(pass.GetType(), visited, result, passMap);
            }
        }
        
        return result;
    }
    
    private void TopologicalSortHelper(Type passType, HashSet<Type> visited, 
        List<IAnalysisPass> result, Dictionary<Type, IAnalysisPass> passMap)
    {
        if (visited.Contains(passType))
            return;
            
        visited.Add(passType);
        
        if (_dependencies.TryGetValue(passType, out var deps))
        {
            foreach (var dep in deps)
            {
                TopologicalSortHelper(dep, visited, result, passMap);
            }
        }
        
        if (passMap.TryGetValue(passType, out var pass))
        {
            result.Add(pass);
        }
    }
}

/// <summary>
/// Interface for analysis passes
/// </summary>
public interface IAnalysisPass
{
    string Name { get; }
    void Run(CFGFast cfg);
}

/// <summary>
/// Base class for analysis passes
/// </summary>
public abstract class AnalysisPass : IAnalysisPass
{
    public abstract string Name { get; }
    public abstract void Run(CFGFast cfg);
}

/// <summary>
/// Analysis results container
/// </summary>
public class AnalysisResults
{
    private readonly Dictionary<Type, object> _results;
    
    public AnalysisResults()
    {
        _results = new Dictionary<Type, object>();
    }
    
    /// <summary>
    /// Store analysis result
    /// </summary>
    public void SetResult<T>(T result) where T : class
    {
        _results[typeof(T)] = result;
    }
    
    /// <summary>
    /// Get analysis result
    /// </summary>
    public T? GetResult<T>() where T : class
    {
        return _results.GetValueOrDefault(typeof(T)) as T;
    }
    
    /// <summary>
    /// Check if result exists
    /// </summary>
    public bool HasResult<T>() where T : class
    {
        return _results.ContainsKey(typeof(T));
    }
}