using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SharpAngr.Core.Loading;
using SharpAngr.Core.Exceptions;

namespace SharpAngr.Core.Loading;

/// <summary>
/// General binary loader that can handle multiple binary formats
/// </summary>
public class BinaryLoader
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<BinaryLoader>? _logger;
    private readonly Dictionary<string, IBinaryLoader> _loaders;

    public BinaryLoader(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        _logger = serviceProvider.GetService<ILogger<BinaryLoader>>();
        _loaders = new Dictionary<string, IBinaryLoader>
        {
            ["PE"] = new PeLoader(),
            // Add more loaders as needed
        };
    }

    /// <summary>
    /// Load a binary file
    /// </summary>
    public async Task<LoadedBinary> LoadBinary(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToUpperInvariant();
        
        // Try to find appropriate loader
        IBinaryLoader? loader = null;
        
        // Simple heuristic for file type detection
        if (extension == ".EXE" || extension == ".DLL")
        {
            _loaders.TryGetValue("PE", out loader);
        }
        
        if (loader == null)
        {
            // Default to PE loader for now
            _loaders.TryGetValue("PE", out loader);
        }
        
        if (loader == null)
        {
            throw new UnsupportedFileFormatException($"No loader available for file: {filePath}");
        }
        
        return await loader.LoadAsync(filePath);
    }
}