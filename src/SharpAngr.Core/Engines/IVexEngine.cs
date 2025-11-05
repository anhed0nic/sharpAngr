using Microsoft.Extensions.Logging;
using CSEx.IR;
using CSEx.Lifters.AMD64;
using CSEx.Guests.AMD64;
using SharpAngr.Core.Architecture;

namespace SharpAngr.Core.Engines;

/// <summary>
/// Result of lifting a basic block to VEX IR
/// </summary>
public record LiftResult(
    IRSB IR,
    int BytesLifted,
    ulong NextAddress);

/// <summary>
/// VEX IR engine interface for lifting machine code to VEX IR
/// </summary>
public interface IVexEngine
{
    /// <summary>
    /// Lift a basic block starting at the given address
    /// </summary>
    LiftResult LiftBasicBlock(byte[] code, ulong address, int maxInstructions = 20);
    
    /// <summary>
    /// Lift a single instruction at the given address
    /// </summary>
    LiftResult LiftInstruction(byte[] code, ulong address);
    
    /// <summary>
    /// Get the guest state for this engine
    /// </summary>
    object GetGuestState();
}

/// <summary>
/// AMD64 VEX IR engine using CSEx
/// </summary>
public class Amd64VexEngine : IVexEngine
{
    private readonly ILogger<Amd64VexEngine> _logger;
    private readonly AMD64GuestState _guestState;
    private readonly AMD64BasicBlockLifter _lifter;

    public Amd64VexEngine(ILogger<Amd64VexEngine>? logger = null)
    {
        _logger = logger ?? LoggerFactory.Create(builder => builder.AddConsole()).CreateLogger<Amd64VexEngine>();
        _guestState = new AMD64GuestState();
        _lifter = new AMD64BasicBlockLifter(_guestState);
        
        Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(_logger, "Initialized AMD64 VEX engine with CSEx lifter");
    }

    public LiftResult LiftBasicBlock(byte[] code, ulong address, int maxInstructions = 20)
    {
        Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(_logger, "Lifting basic block at 0x{Address:X} (max {MaxInstructions} instructions)", 
            address, maxInstructions);

        try
        {
            var (irsb, bytesLifted) = _lifter.LiftBasicBlock(code, address, maxInstructions);
            
            if (irsb == null)
            {
                _logger.LogWarning("Failed to lift basic block at 0x{Address:X}", address);
                throw new InvalidOperationException($"Failed to lift basic block at 0x{address:X}");
            }

            var nextAddress = address + (ulong)bytesLifted;
            
            Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(_logger, "Successfully lifted {BytesLifted} bytes, {StatementCount} statements", 
                bytesLifted, irsb.Statements.Count);
                
            return new LiftResult(irsb, bytesLifted, nextAddress);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error lifting basic block at 0x{Address:X}", address);
            throw;
        }
    }

    public LiftResult LiftInstruction(byte[] code, ulong address)
    {
        return LiftBasicBlock(code, address, maxInstructions: 1);
    }

    public object GetGuestState()
    {
        return _guestState;
    }
}

/// <summary>
/// Factory for creating VEX engines based on architecture
/// </summary>
public static class VexEngineFactory
{
    public static IVexEngine CreateEngine(IArchitecture architecture, ILogger? logger = null)
    {
        return architecture.Name switch
        {
            "AMD64" => new Amd64VexEngine(logger as ILogger<Amd64VexEngine>),
            _ => throw new NotSupportedException($"VEX engine not available for architecture: {architecture.Name}")
        };
    }
}