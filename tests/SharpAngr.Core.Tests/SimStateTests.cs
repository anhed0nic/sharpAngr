using SharpAngr.Core.Execution;
using SharpAngr.Core.Symbolic;
using SharpAngr.Core.Lifting;
using CSEx.Core;
using System.Numerics;
using Xunit;

namespace SharpAngr.Core.Tests;

public class SymbolicRegisterStateTests
{
    [Fact]
    public void SymbolicRegisterState_InitializeDefaultRegisters_CreatesStackPointer()
    {
        // Arrange
        var registers = new SymbolicRegisterState(ArchId.X86_64);
        
        // Act
        registers.Initialize();
        var spRegister = new Register(152, 8); // RSP on x64
        var stackPointer = registers.Read(spRegister);
        
        // Assert
        Assert.True(stackPointer.IsConcrete);
        Assert.True(stackPointer.TryGetConcreteValue(out var spValue));
        Assert.True(spValue > 0); // Should be a valid stack address
    }
    
    [Fact]
    public void SymbolicRegisterState_ReadUninitialized_ReturnsSymbolicVariable()
    {
        // Arrange
        var registers = new SymbolicRegisterState(ArchId.X86_64);
        var testRegister = new Register(100, 8); // Some register
        
        // Act
        var value = registers.Read(testRegister);
        
        // Assert
        Assert.False(value.IsConcrete);
        Assert.IsType<SymbolicVariable>(value);
        Assert.Equal(64, value.SizeBits);
    }
    
    [Fact]
    public void SymbolicRegisterState_WriteRead_StoresValue()
    {
        // Arrange
        var registers = new SymbolicRegisterState(ArchId.X86_32);
        var testRegister = new Register(50, 4);
        var testValue = SymbolicValueFactory.Word32(0x12345678);
        
        // Act
        registers.Write(testRegister, testValue);
        var readValue = registers.Read(testRegister);
        
        // Assert
        Assert.True(readValue.IsConcrete);
        Assert.True(readValue.TryGetConcreteValue(out var concrete));
        Assert.Equal(new BigInteger(0x12345678), concrete);
    }
    
    [Fact]
    public void SymbolicRegisterState_WriteWrongSize_ThrowsException()
    {
        // Arrange
        var registers = new SymbolicRegisterState(ArchId.X86_64);
        var testRegister = new Register(100, 8); // 64-bit register
        var wrongSizeValue = SymbolicValueFactory.Word32(0x1234); // 32-bit value
        
        // Act & Assert
        Assert.Throws<ArgumentException>(() => registers.Write(testRegister, wrongSizeValue));
    }
    
    [Fact]
    public void SymbolicRegisterState_Copy_CreatesIndependentCopy()
    {
        // Arrange
        var original = new SymbolicRegisterState(ArchId.X86_64);
        var register1 = new Register(100, 8);
        var register2 = new Register(108, 8);
        original.Write(register1, SymbolicValueFactory.Word64(0xDEADBEEF));
        
        // Act
        var copy = original.Copy();
        copy.Write(register2, SymbolicValueFactory.Word64(0xCAFEBABE));
        
        // Assert
        var originalReg1 = original.Read(register1);
        var copyReg1 = copy.Read(register1);
        Assert.True(originalReg1.TryGetConcreteValue(out var origVal));
        Assert.True(copyReg1.TryGetConcreteValue(out var copyVal));
        Assert.Equal(origVal, copyVal);
        
        var originalReg2 = original.Read(register2);
        var copyReg2 = copy.Read(register2);
        Assert.False(originalReg2.IsConcrete); // Should be symbolic (uninitialized)
        Assert.True(copyReg2.IsConcrete); // Should have the written value
    }
    
    [Fact]
    public void RegisterStateExtensions_ReadWriteConcrete_WorksCorrectly()
    {
        // Arrange
        var registers = new SymbolicRegisterState(ArchId.X86_64);
        var testRegister = new Register(200, 8);
        
        // Act
        registers.WriteConcrete(testRegister, new BigInteger(0x1122334455667788));
        var value = registers.ReadConcrete(testRegister);
        
        // Assert
        Assert.NotNull(value);
        Assert.Equal(new BigInteger(0x1122334455667788), value.Value);
        Assert.True(registers.IsRegisterConcrete(testRegister));
    }
}

public class SimStateTests
{
    private class MockLifter : ILifter
    {
        public LiftResult? LiftInstruction(ulong address)
        {
            // Mock a simple NOP instruction
            return new LiftResult
            {
                InstructionLength = 1,
                VexStatements = new List<string>() // Empty for now
            };
        }
    }
    
    [Fact]
    public void SimState_Initialize_SetupCorrectly()
    {
        // Arrange & Act
        var lifter = new MockLifter();
        var state = new SimState(ArchId.X86_64, lifter);
        
        // Assert
        Assert.Equal(ArchId.X86_64, state.Architecture);
        Assert.Equal(SimStateStatus.Active, state.Status);
        Assert.Equal(0, state.StepCount);
        Assert.True(state.InstructionPointer.IsConcrete);
        Assert.True(state.StackPointer.IsConcrete);
        Assert.NotNull(state.Memory);
        Assert.NotNull(state.Registers);
        Assert.NotNull(state.Solver);
        Assert.Empty(state.PathConstraints);
    }
    
    [Fact]
    public void SimState_AddConstraint_UpdatesSolver()
    {
        // Arrange
        var lifter = new MockLifter();
        var state = new SimState(ArchId.X86_64, lifter);
        var constraint = SymbolicValueFactory.Eq(
            SymbolicValueFactory.Word32(5),
            SymbolicValueFactory.Word32(5)
        );
        
        // Act
        var result = state.AddConstraint(constraint);
        
        // Assert
        Assert.True(result);
        Assert.Single(state.PathConstraints);
        Assert.True(state.IsSatisfiable());
    }
    
    [Fact]
    public void SimState_AddUnsatisfiableConstraint_UpdatesStatus()
    {
        // Arrange
        var lifter = new MockLifter();
        var state = new SimState(ArchId.X86_64, lifter);
        var unsatConstraint = SymbolicValueFactory.Eq(
            SymbolicValueFactory.Word32(5),
            SymbolicValueFactory.Word32(10)
        );
        
        // Act
        var result = state.AddConstraint(unsatConstraint);
        
        // Assert
        Assert.False(result);
        Assert.Equal(SimStateStatus.Unsatisfiable, state.Status);
        Assert.False(state.IsSatisfiable());
    }
    
    [Fact]
    public void SimState_ReadWriteRegister_WorksCorrectly()
    {
        // Arrange
        var lifter = new MockLifter();
        var state = new SimState(ArchId.X86_64, lifter);
        var testRegister = new Register(300, 8);
        var testValue = SymbolicValueFactory.Word64(0xFEEDFACECAFEBABE);
        
        // Act
        state.WriteRegister(testRegister, testValue);
        var readValue = state.ReadRegister(testRegister);
        
        // Assert
        Assert.True(readValue.IsConcrete);
        Assert.True(readValue.TryGetConcreteValue(out var concrete));
        Assert.Equal(new BigInteger(0xFEEDFACECAFEBABE), concrete);
    }
    
    [Fact]
    public void SimState_ReadWriteMemory_WorksCorrectly()
    {
        // Arrange
        var lifter = new MockLifter();
        var state = new SimState(ArchId.X86_64, lifter);
        var address = SymbolicValueFactory.Word64(0x401000);
        var value = SymbolicValueFactory.Word32(0x41424344);
        
        // Act
        state.WriteMemory(address, value);
        var readValue = state.ReadMemory(address, 4);
        
        // Assert
        Assert.True(readValue.IsConcrete);
        Assert.True(readValue.TryGetConcreteValue(out var concrete));
        Assert.Equal(new BigInteger(0x41424344), concrete);
    }
    
    [Fact]
    public void SimState_Copy_CreatesIndependentState()
    {
        // Arrange
        var lifter = new MockLifter();
        var original = new SimState(ArchId.X86_64, lifter);
        var register = new Register(400, 8);
        original.WriteRegister(register, SymbolicValueFactory.Word64(0x1111));
        
        // Act
        var copy = original.Copy();
        copy.WriteRegister(register, SymbolicValueFactory.Word64(0x2222));
        
        // Assert
        var originalValue = original.ReadRegister(register);
        var copyValue = copy.ReadRegister(register);
        
        Assert.True(originalValue.TryGetConcreteValue(out var origVal));
        Assert.True(copyValue.TryGetConcreteValue(out var copyVal));
        Assert.Equal(new BigInteger(0x1111), origVal);
        Assert.Equal(new BigInteger(0x2222), copyVal);
    }
    
    [Fact]
    public void SimState_Step_AdvancesInstructionPointer()
    {
        // Arrange
        var lifter = new MockLifter();
        var state = new SimState(ArchId.X86_64, lifter);
        var initialIp = state.InstructionPointer;
        
        // Act
        var successors = state.Step().ToList();
        
        // Assert
        Assert.Single(successors);
        var successor = successors[0];
        Assert.True(successor.InstructionPointer.TryGetConcreteValue(out var newIp));
        Assert.True(initialIp.TryGetConcreteValue(out var oldIp));
        Assert.Equal(oldIp + 1, newIp); // Advanced by instruction length (1 byte for mock)
        Assert.Equal(1, successor.StepCount);
    }
}

public class SymbolicExecutionManagerTests
{
    private class MockLifter : ILifter
    {
        private readonly Dictionary<ulong, int> _instructionLengths;
        
        public MockLifter(Dictionary<ulong, int>? instructionLengths = null)
        {
            _instructionLengths = instructionLengths ?? new Dictionary<ulong, int>();
        }
        
        public LiftResult? LiftInstruction(ulong address)
        {
            var length = _instructionLengths.GetValueOrDefault(address, 1);
            return new LiftResult
            {
                InstructionLength = length,
                VexStatements = new List<string>()
            };
        }
    }
    
    [Fact]
    public void DfsPathExplorer_AddGetStates_WorksCorrectly()
    {
        // Arrange
        var explorer = new DfsPathExplorer();
        var lifter = new MockLifter();
        var state1 = new SimState(ArchId.X86_64, lifter);
        var state2 = new SimState(ArchId.X86_64, lifter);
        
        // Act
        explorer.AddState(state1);
        explorer.AddState(state2);
        
        // Assert
        Assert.True(explorer.HasStates);
        Assert.Equal(2, explorer.StateCount);
        
        var next1 = explorer.GetNextState();
        var next2 = explorer.GetNextState();
        var next3 = explorer.GetNextState();
        
        Assert.Equal(state2, next1); // LIFO order
        Assert.Equal(state1, next2);
        Assert.Null(next3);
        Assert.False(explorer.HasStates);
    }
    
    [Fact]
    public void BfsPathExplorer_AddGetStates_WorksCorrectly()
    {
        // Arrange
        var explorer = new BfsPathExplorer();
        var lifter = new MockLifter();
        var state1 = new SimState(ArchId.X86_64, lifter);
        var state2 = new SimState(ArchId.X86_64, lifter);
        
        // Act
        explorer.AddState(state1);
        explorer.AddState(state2);
        
        // Assert
        Assert.True(explorer.HasStates);
        Assert.Equal(2, explorer.StateCount);
        
        var next1 = explorer.GetNextState();
        var next2 = explorer.GetNextState();
        var next3 = explorer.GetNextState();
        
        Assert.Equal(state1, next1); // FIFO order
        Assert.Equal(state2, next2);
        Assert.Null(next3);
        Assert.False(explorer.HasStates);
    }
    
    [Fact]
    public void SymbolicExecutionManager_ExploreSimpleProgram_FindsStates()
    {
        // Arrange
        var lifter = new MockLifter(new Dictionary<ulong, int>
        {
            { 0x1000, 1 },
            { 0x1001, 1 },
            { 0x1002, 1 }
        });
        
        var manager = new SymbolicExecutionManager(new DfsPathExplorer());
        var initialState = new SimState(ArchId.X86_64, lifter);
        initialState.InstructionPointer = SymbolicValueFactory.Word64(0x1000);
        
        // Act
        var result = manager.Explore(initialState, 
                                   findCondition: state => 
                                   {
                                       state.InstructionPointer.TryGetConcreteValue(out var ip);
                                       return (ulong)ip == 0x1002;
                                   },
                                   maxSteps: 10);
        
        // Assert
        Assert.NotEmpty(result.FoundStates);
        Assert.True(result.ExploredStateCount > 0);
    }
    
    [Fact]
    public void SymbolicExecutionExtensions_FindAddress_LocatesTarget()
    {
        // Arrange
        var lifter = new MockLifter();
        var manager = new SymbolicExecutionManager();
        var initialState = new SimState(ArchId.X86_64, lifter);
        initialState.InstructionPointer = SymbolicValueFactory.Word64(0x2000);
        
        // Act
        var foundStates = manager.FindAddress(initialState, 0x2001);
        
        // Assert
        Assert.NotEmpty(foundStates);
        foreach (var state in foundStates)
        {
            Assert.True(state.InstructionPointer.TryGetConcreteValue(out var ip));
            Assert.Equal(0x2001UL, (ulong)ip);
        }
    }
}