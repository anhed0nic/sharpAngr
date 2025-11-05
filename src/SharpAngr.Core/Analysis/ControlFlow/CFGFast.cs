using System.Numerics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SharpAngr.Core.Analysis;
using SharpAngr.Core.Common;
using SharpAngr.Core.Loading;
using SharpAngr.Core.Lifting;

namespace SharpAngr.Core.Analysis.ControlFlow;

/// <summary>
/// Fast Control Flow Graph construction algorithm
/// This implements a linear sweep disassembly approach similar to angr's CFGFast
/// </summary>
public class CFGFast : IAnalysis
{
    private readonly Project _project;
    private readonly Dictionary<BigInteger, BasicBlock> _blocks;
    private readonly Dictionary<BigInteger, Function> _functions;
    private readonly HashSet<BigInteger> _analyzed_addresses;
    private readonly Queue<BigInteger> _pending_addresses;
    private readonly IInstructionLifter _lifter;
    
    /// <summary>
    /// All discovered basic blocks
    /// </summary>
    public IReadOnlyDictionary<BigInteger, BasicBlock> BasicBlocks => _blocks;
    
    /// <summary>
    /// All discovered functions
    /// </summary>
    public IReadOnlyDictionary<BigInteger, Function> Functions => _functions;

    // IAnalysis implementation
    public string Name => "CFGFast";
    public bool IsCompleted { get; private set; }
    public Exception? Error { get; private set; }

    public void Initialize(IServiceProvider serviceProvider)
    {
        // CFGFast initialization is handled in constructor
    }

    public void RunAnalysis()
    {
        try
        {
            Analyze();
            IsCompleted = true;
        }
        catch (Exception ex)
        {
            Error = ex;
            IsCompleted = false;
        }
    }

    public void Reset()
    {
        IsCompleted = false;
        Error = null;
        _blocks.Clear();
        _functions.Clear();
        _analyzed_addresses.Clear();
        _pending_addresses.Clear();
    }

    public CFGFast(Project project)
    {
        _project = project ?? throw new ArgumentNullException(nameof(project));
        _blocks = new Dictionary<BigInteger, BasicBlock>();
        _functions = new Dictionary<BigInteger, Function>();
        _analyzed_addresses = new HashSet<BigInteger>();
        _pending_addresses = new Queue<BigInteger>();
        
        // Get the appropriate lifter for the architecture
        _lifter = CreateLifterForArchitecture(project.Architecture);
    }
    
    /// <summary>
    /// Constructor for CFGFast with binary and service provider (compatibility)
    /// </summary>
    public CFGFast(LoadedBinary binary, IServiceProvider serviceProvider)
    {
        // Create a minimal project context for this binary
        var logger = serviceProvider.GetService<ILogger<Project>>();
        var tempProject = new Project(logger);
        
        _project = tempProject;
        _blocks = new Dictionary<BigInteger, BasicBlock>();
        _functions = new Dictionary<BigInteger, Function>();
        _analyzed_addresses = new HashSet<BigInteger>();
        _pending_addresses = new Queue<BigInteger>();
        
        // Get the appropriate lifter for the architecture
        _lifter = CreateLifterForArchitecture(tempProject.Architecture);
    }
    
    /// <summary>
    /// Constructor for CFGFast with binary and options
    /// </summary>
    public CFGFast(LoadedBinary binary, CFGOptions options)
    {
        // Create a minimal project context for this binary
        var tempProject = new Project();
        
        _project = tempProject;
        _blocks = new Dictionary<BigInteger, BasicBlock>();
        _functions = new Dictionary<BigInteger, Function>();
        _analyzed_addresses = new HashSet<BigInteger>();
        _pending_addresses = new Queue<BigInteger>();
        
        // Get the appropriate lifter for the architecture
        _lifter = CreateLifterForArchitecture(tempProject.Architecture);
    }
    
    /// <summary>
    /// Analyze the binary and construct the control flow graph
    /// </summary>
    /// <param name="entryPoints">Optional list of entry points to start analysis from</param>
    /// <param name="normalize">Whether to normalize the CFG after construction</param>
    public void Analyze(IEnumerable<BigInteger>? entryPoints = null, bool normalize = true)
    {
        // Start with provided entry points or discover them from the binary
        var initialEntryPoints = entryPoints?.ToList() ?? DiscoverInitialEntryPoints();
        
        foreach (var entryPoint in initialEntryPoints)
        {
            _pending_addresses.Enqueue(entryPoint);
            
            // Create function for known entry points
            if (!_functions.ContainsKey(entryPoint))
            {
                var function = new Function(entryPoint, GetFunctionName(entryPoint));
                _functions[entryPoint] = function;
            }
        }
        
        // Process all pending addresses
        while (_pending_addresses.Count > 0)
        {
            var address = _pending_addresses.Dequeue();
            
            if (_analyzed_addresses.Contains(address))
                continue;
                
            AnalyzeFromAddress(address);
        }
        
        // Post-processing
        if (normalize)
        {
            NormalizeCFG();
        }
        
        LinkBasicBlocks();
        AssignBlocksToFunctions();
    }
    
    /// <summary>
    /// Analyze a specific function starting from the given address
    /// </summary>
    /// <param name="functionAddress">Address of the function to analyze</param>
    /// <returns>The analyzed function, or null if analysis failed</returns>
    public Function? AnalyzeFunction(BigInteger functionAddress)
    {
        // Create function if it doesn't exist
        if (!_functions.ContainsKey(functionAddress))
        {
            var function = new Function(functionAddress, GetFunctionName(functionAddress));
            _functions[functionAddress] = function;
        }
        
        // Add to pending addresses for analysis
        if (!_analyzed_addresses.Contains(functionAddress))
        {
            _pending_addresses.Enqueue(functionAddress);
            
            // Process just this function's basic blocks
            while (_pending_addresses.Count > 0)
            {
                var address = _pending_addresses.Dequeue();
                if (_analyzed_addresses.Contains(address))
                    continue;
                    
                AnalyzeFromAddress(address);
                
                // Stop when we've finished this function's immediate blocks
                // (more sophisticated boundary detection could be added)
                if (_analyzed_addresses.Contains(functionAddress))
                    break;
            }
        }
        
        return _functions.GetValueOrDefault(functionAddress);
    }
    
    /// <summary>
    /// Analyze instructions starting from a specific address
    /// </summary>
    private void AnalyzeFromAddress(BigInteger startAddress)
    {
        var currentAddress = startAddress;
        BasicBlock? currentBlock = null;
        
        while (true)
        {
            // Check if we've already analyzed this address
            if (_analyzed_addresses.Contains(currentAddress))
            {
                // Link to existing block if we have a current block
                if (currentBlock != null && _blocks.TryGetValue(currentAddress, out var existingBlock))
                {
                    currentBlock.AddSuccessor(existingBlock);
                }
                break;
            }
            
            // Check if this address starts a new basic block
            if (_blocks.ContainsKey(currentAddress))
            {
                // We hit an existing block, link and stop
                if (currentBlock != null)
                {
                    currentBlock.AddSuccessor(_blocks[currentAddress]);
                }
                break;
            }
            
            // Create new block if needed
            if (currentBlock == null)
            {
                currentBlock = new BasicBlock(currentAddress);
                _blocks[currentAddress] = currentBlock;
            }
            
            // Try to lift instruction at current address
            var instruction = LiftInstruction(currentAddress);
            if (instruction == null)
            {
                // Failed to lift instruction, stop analysis
                break;
            }
            
            // Add instruction to current block
            currentBlock.AddInstruction(instruction);
            _analyzed_addresses.Add(currentAddress);
            
            // Analyze instruction for control flow
            var (shouldContinue, newTargets) = AnalyzeInstructionControlFlow(instruction, currentBlock);
            
            // Add new targets to pending list
            foreach (var target in newTargets)
            {
                if (!_analyzed_addresses.Contains(target))
                {
                    _pending_addresses.Enqueue(target);
                }
            }
            
            // Check if we should continue in current block
            if (!shouldContinue)
            {
                // End of basic block
                currentBlock = null;
                break;
            }
            
            // Move to next instruction
            currentAddress = instruction.NextAddress;
            
            // Check if next address starts a new block (due to being a target)
            if (_blocks.ContainsKey(currentAddress))
            {
                // Link to existing block and start new analysis
                currentBlock.AddSuccessor(_blocks[currentAddress]);
                currentBlock = null;
                break;
            }
        }
    }
    
    /// <summary>
    /// Analyze an instruction for control flow implications
    /// </summary>
    private (bool shouldContinue, List<BigInteger> newTargets) AnalyzeInstructionControlFlow(
        Instruction instruction, BasicBlock currentBlock)
    {
        var newTargets = new List<BigInteger>();
        var shouldContinue = true;
        
        if (instruction.IsCall)
        {
            currentBlock.EndsWithCall = true;
            
            // Add call target if known
            if (instruction.BranchTarget.HasValue)
            {
                currentBlock.DirectJumpTarget = instruction.BranchTarget.Value;
                newTargets.Add(instruction.BranchTarget.Value);
                
                // Create function for call target if not exists
                if (!_functions.ContainsKey(instruction.BranchTarget.Value))
                {
                    var targetFunction = new Function(instruction.BranchTarget.Value, 
                        GetFunctionName(instruction.BranchTarget.Value));
                    _functions[instruction.BranchTarget.Value] = targetFunction;
                }
            }
            
            // Calls typically continue to next instruction
            if (instruction.CanFallThrough)
            {
                currentBlock.FallThroughTarget = instruction.NextAddress;
                newTargets.Add(instruction.NextAddress);
            }
        }
        else if (instruction.IsReturn)
        {
            currentBlock.EndsWithReturn = true;
            shouldContinue = false; // End of basic block
        }
        else if (instruction.IsUnconditionalBranch)
        {
            currentBlock.EndsWithUnconditionalJump = true;
            
            if (instruction.BranchTarget.HasValue)
            {
                currentBlock.DirectJumpTarget = instruction.BranchTarget.Value;
                newTargets.Add(instruction.BranchTarget.Value);
            }
            
            shouldContinue = false; // End of basic block
        }
        else if (instruction.IsConditionalBranch)
        {
            currentBlock.EndsWithConditionalJump = true;
            
            // Add branch target
            if (instruction.BranchTarget.HasValue)
            {
                currentBlock.ConditionalJumpTarget = instruction.BranchTarget.Value;
                newTargets.Add(instruction.BranchTarget.Value);
            }
            
            // Add fall-through target
            currentBlock.FallThroughTarget = instruction.NextAddress;
            newTargets.Add(instruction.NextAddress);
            
            shouldContinue = false; // End of basic block
        }
        
        return (shouldContinue, newTargets);
    }
    
    /// <summary>
    /// Lift instruction at the given address
    /// </summary>
    private Instruction? LiftInstruction(BigInteger address)
    {
        try
        {
            // Read instruction bytes from memory
            var bytes = _project.ReadMemory((ulong)address, 16); // Read up to 16 bytes for instruction
            if (bytes == null || bytes.Length == 0)
                return null;
            
            // Use the lifter to decode the instruction
            var liftResult = _lifter.LiftInstruction((ulong)address, bytes);
            if (liftResult == null)
                return null;
            
            // Extract instruction information
            var mnemonic = liftResult.Mnemonic ?? "unknown";
            var operands = liftResult.Operands?.ToArray();
            var size = liftResult.Size;
            var instructionBytes = bytes.Take(size).ToArray();
            
            // Classify instruction
            var (isBranch, isCall, isReturn, isConditional, modifiesStackPointer) = 
                InstructionClassifier.ClassifyInstruction(mnemonic);
            
            // Extract branch target if available
            BigInteger? branchTarget = null;
            if (isBranch && liftResult.BranchTarget.HasValue)
            {
                branchTarget = new BigInteger(liftResult.BranchTarget.Value);
            }
            
            return new Instruction(
                address,
                size,
                instructionBytes,
                mnemonic,
                operands,
                liftResult.DisassemblyString,
                isBranch,
                isCall,
                isReturn,
                isConditional,
                branchTarget,
                modifiesStackPointer);
        }
        catch (Exception)
        {
            // Failed to lift instruction
            return null;
        }
    }
    
    /// <summary>
    /// Discover initial entry points from the binary
    /// </summary>
    private List<BigInteger> DiscoverInitialEntryPoints()
    {
        var entryPoints = new List<BigInteger>();
        
        // Add main entry point
        if (_project.MainBinary?.EntryPoint != null)
        {
            entryPoints.Add(new BigInteger(_project.MainBinary.EntryPoint));
        }
        
        // Add exported functions
        if (_project.MainBinary?.Exports != null)
        {
            foreach (var export in _project.MainBinary.Exports)
            {
                entryPoints.Add(new BigInteger(export.Value));
            }
        }
        
        // Add imported functions (for PLT/IAT stubs)
        if (_project.MainBinary?.Imports != null)
        {
            foreach (var import in _project.MainBinary.Imports)
            {
                entryPoints.Add(new BigInteger(import.Value));
            }
        }
        
        return entryPoints;
    }
    
    /// <summary>
    /// Get function name for an address
    /// </summary>
    private string? GetFunctionName(BigInteger address)
    {
        var addr = (ulong)address;
        
        // Check exports
        if (_project.MainBinary?.Exports != null)
        {
            foreach (var export in _project.MainBinary.Exports)
            {
                if (export.Value == addr)
                    return export.Key;
            }
        }
        
        // Check imports
        if (_project.MainBinary?.Imports != null)
        {
            foreach (var import in _project.MainBinary.Imports)
            {
                if (import.Value == addr)
                    return import.Key;
            }
        }
        
        return null;
    }
    
    /// <summary>
    /// Link basic blocks based on their control flow
    /// </summary>
    private void LinkBasicBlocks()
    {
        foreach (var block in _blocks.Values)
        {
            // Link direct jump targets
            if (block.DirectJumpTarget.HasValue && _blocks.TryGetValue(block.DirectJumpTarget.Value, out var directTarget))
            {
                block.AddSuccessor(directTarget);
            }
            
            // Link conditional jump targets
            if (block.ConditionalJumpTarget.HasValue && _blocks.TryGetValue(block.ConditionalJumpTarget.Value, out var conditionalTarget))
            {
                block.AddSuccessor(conditionalTarget);
            }
            
            // Link fall-through targets
            if (block.FallThroughTarget.HasValue && _blocks.TryGetValue(block.FallThroughTarget.Value, out var fallThroughTarget))
            {
                block.AddSuccessor(fallThroughTarget);
            }
        }
    }
    
    /// <summary>
    /// Assign basic blocks to their containing functions
    /// </summary>
    private void AssignBlocksToFunctions()
    {
        // Simple assignment: blocks belong to the nearest preceding function
        var sortedFunctions = _functions.Values.OrderBy(f => f.Address).ToList();
        
        foreach (var block in _blocks.Values.OrderBy(b => b.Address))
        {
            // Find the function this block belongs to
            var containingFunction = sortedFunctions
                .Where(f => f.Address <= block.Address)
                .LastOrDefault();
            
            if (containingFunction != null)
            {
                containingFunction.AddBasicBlock(block);
            }
        }
    }
    
    /// <summary>
    /// Normalize the CFG by splitting blocks and fixing inconsistencies
    /// </summary>
    private void NormalizeCFG()
    {
        // This would implement CFG normalization logic
        // For now, we'll keep it simple
    }
    
    /// <summary>
    /// Create the appropriate lifter for the given architecture
    /// </summary>
    private IInstructionLifter CreateLifterForArchitecture(IArchitecture architecture)
    {
        // For now, return a simple lifter implementation
        // In a full implementation, this would create architecture-specific lifters
        return new SimpleInstructionLifter();
    }
}

/// <summary>
/// Simple instruction lifter implementation
/// This is a placeholder that would be replaced with real CSEx integration
/// </summary>
public class SimpleInstructionLifter : IInstructionLifter
{
    public InstructionLiftResult? LiftInstruction(ulong address, byte[] bytes)
    {
        // This is a simplified implementation
        // In reality, this would use CSEx to lift instructions
        
        if (bytes.Length == 0)
            return null;
        
        // Simple x86/x64 instruction recognition for basic cases
        var mnemonic = "unknown";
        var size = 1;
        BigInteger? branchTarget = null;
        string[] operands = Array.Empty<string>();
        
        // Very basic instruction recognition (this would be much more sophisticated)
        switch (bytes[0])
        {
            case 0xC3: // ret
                mnemonic = "ret";
                size = 1;
                break;
            case 0xE8: // call rel32
                mnemonic = "call";
                size = 5;
                if (bytes.Length >= 5)
                {
                    var offset = BitConverter.ToInt32(bytes, 1);
                    branchTarget = (BigInteger)(address + 5ul + (ulong)(long)offset);
                    operands = new[] { $"0x{branchTarget:X}" };
                }
                break;
            case 0xE9: // jmp rel32
                mnemonic = "jmp";
                size = 5;
                if (bytes.Length >= 5)
                {
                    var offset = BitConverter.ToInt32(bytes, 1);
                    branchTarget = (BigInteger)(address + 5ul + (ulong)(long)offset);
                    operands = new[] { $"0x{branchTarget:X}" };
                }
                break;
            default:
                // Default to single byte for unknown instructions
                mnemonic = $"db 0x{bytes[0]:X2}";
                size = 1;
                break;
        }
        
        var disassembly = operands.Length > 0 ? 
            $"{mnemonic} {string.Join(", ", operands)}" : 
            mnemonic;
        
        return new InstructionLiftResult
        {
            Address = address,
            Size = size,
            Mnemonic = mnemonic,
            Operands = operands,
            DisassemblyString = disassembly,
            BranchTarget = branchTarget.HasValue ? (ulong?)branchTarget : null
        };
    }
}