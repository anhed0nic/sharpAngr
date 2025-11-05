using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using SharpAngr.Core.Architecture;
using SharpAngr.Core.Loading;
using SharpAngr.Core.Engines;
using SharpAngr.Core.Knowledge;
using SharpAngr.Core.Analysis;
using SharpAngr.Core.Execution;

namespace SharpAngr.Core;

/// <summary>
/// Main entry point for SharpAngr - represents a binary analysis project
/// </summary>
public class Project : IDisposable
{
    private readonly ILogger<Project> _logger;
    private readonly Dictionary<string, IBinaryLoader> _loaders;
    private readonly ServiceProvider _serviceProvider;
    private readonly KnowledgeBase _knowledgeBase;
    
    public LoadedBinary MainBinary { get; private set; } = null!;
    public IArchitecture Architecture { get; private set; } = null!;
    public IVexEngine VexEngine { get; private set; } = null!;
    public string ProjectName { get; private set; } = string.Empty;
    
    /// <summary>
    /// The main binary being analyzed (compatibility property)
    /// </summary>
    public LoadedBinary Binary => MainBinary;
    
    /// <summary>
    /// Service provider for dependency injection
    /// </summary>
    public IServiceProvider ServiceProvider => _serviceProvider;
    
    /// <summary>
    /// Knowledge base containing analysis results and facts
    /// </summary>
    public KnowledgeBase KnowledgeBase => _knowledgeBase;
    
    public Project(ILogger<Project>? logger = null)
    {
        _logger = logger ?? LoggerFactory.Create(builder => builder.AddConsole()).CreateLogger<Project>();
        _loaders = new Dictionary<string, IBinaryLoader>();
        
        // Initialize knowledge base - pass null since wrong logger type
        _knowledgeBase = new KnowledgeBase(null);
        
        // Set up service provider
        var services = new ServiceCollection();
        services.AddSingleton(_logger);
        services.AddSingleton<KnowledgeBase>(_knowledgeBase);
        services.AddTransient<IAnalysisManager, AnalysisManager>();
        services.AddTransient<IStateFactory, StateFactory>();
        _serviceProvider = services.BuildServiceProvider();
        
        // Register default loaders
        _loaders["PE"] = new PeLoader();
        // _loaders["ELF"] = new ElfLoader(); // Will implement later
    }
    
    /// <summary>
    /// Create a new project by loading a binary from file
    /// </summary>
    public static async Task<Project> CreateAsync(string filePath, ILogger<Project>? logger = null)
    {
        var project = new Project(logger);
        await project.LoadMainBinaryAsync(filePath);
        return project;
    }
    
    /// <summary>
    /// Load the main binary for analysis
    /// </summary>
    public async Task LoadMainBinaryAsync(string filePath)
    {
        _logger.LogInformation("Loading binary: {FilePath}", filePath);
        
        // Find appropriate loader
        var loader = FindLoader(filePath);
        if (loader == null)
        {
            throw new NotSupportedException($"No loader found for file: {filePath}");
        }
        
        // Load the binary
        MainBinary = await loader.LoadAsync(filePath, _logger);
        Architecture = MainBinary.Architecture;
        ProjectName = Path.GetFileNameWithoutExtension(filePath);
        
        // Initialize VEX engine for this architecture
        VexEngine = VexEngineFactory.CreateEngine(Architecture, _logger);
        
        _logger.LogInformation("Loaded {Architecture} binary: {Name} (Entry: 0x{EntryPoint:X})", 
            Architecture.Name, MainBinary.Name, MainBinary.EntryPoint);
    }
    
    /// <summary>
    /// Register a binary loader
    /// </summary>
    public void RegisterLoader(string name, IBinaryLoader loader)
    {
        _loaders[name] = loader;
    }
    
    private IBinaryLoader? FindLoader(string filePath)
    {
        // For now, try each loader until one accepts the file
        foreach (var loader in _loaders.Values)
        {
            if (loader.CanLoad(filePath))
            {
                return loader;
            }
        }
        
        // If no registered loader works, try to detect by file extension
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        return extension switch
        {
            ".exe" or ".dll" => CreatePeLoader(),
            ".so" or ".elf" => CreateElfLoader(),
            _ => null
        };
    }
    
    private IBinaryLoader? CreatePeLoader()
    {
        return new PeLoader();
    }
    
    private IBinaryLoader? CreateElfLoader()
    {
        // Will implement ELF loader next
        _logger.LogWarning("ELF loader not yet implemented");
        return null;
    }
    
    /// <summary>
    /// Read memory from the main binary
    /// </summary>
    public byte[]? ReadMemory(ulong address, int size)
    {
        return MainBinary?.ReadMemory(address, size);
    }
    
    /// <summary>
    /// Check if an address is valid in the main binary
    /// </summary>
    public bool IsValidAddress(ulong address)
    {
        return MainBinary?.IsAddressMapped(address) ?? false;
    }
    
    /// <summary>
    /// Lift a basic block starting at the given address to VEX IR
    /// </summary>
    public LiftResult LiftBasicBlock(ulong address, int maxInstructions = 20)
    {
        if (MainBinary == null)
        {
            throw new InvalidOperationException("No binary loaded");
        }
        
        if (!IsValidAddress(address))
        {
            throw new ArgumentException($"Address 0x{address:X} is not mapped in the binary");
        }
        
        // Read up to 15 bytes (max x86-64 instruction length) * maxInstructions
        var maxBytes = 15 * maxInstructions;
        var code = ReadMemory(address, maxBytes);
        
        if (code == null)
        {
            throw new InvalidOperationException($"Failed to read memory at 0x{address:X}");
        }
        
        return VexEngine.LiftBasicBlock(code, address, maxInstructions);
    }
    
    /// <summary>
    /// Lift a single instruction at the given address to VEX IR
    /// </summary>
    public LiftResult LiftInstruction(ulong address)
    {
        return LiftBasicBlock(address, maxInstructions: 1);
    }
    
    /// <summary>
    /// Entry point of the binary
    /// </summary>
    public ulong EntryPoint => MainBinary?.EntryPoint ?? 0;
    
    /// <summary>
    /// Dispose resources
    /// </summary>
    public void Dispose()
    {
        _knowledgeBase?.Dispose();
        _serviceProvider?.Dispose();
        GC.SuppressFinalize(this);
    }
}