# SharpAngr Deployment Guide 📦

Complete guide for deploying SharpAngr in production environments with packaging, distribution, and configuration management.

## Table of Contents

1. [Deployment Overview](#deployment-overview)
2. [NuGet Package Publishing](#nuget-package-publishing)
3. [Application Deployment](#application-deployment)
4. [Configuration Management](#configuration-management)
5. [Docker Deployment](#docker-deployment)
6. [CI/CD Integration](#cicd-integration)
7. [Monitoring and Logging](#monitoring-and-logging)
8. [Security Considerations](#security-considerations)

## Deployment Overview

SharpAngr supports multiple deployment scenarios:

- **NuGet Package** - For library integration
- **Standalone Application** - For desktop analysis tools
- **Web API Service** - For server-side analysis
- **Docker Container** - For containerized deployments
- **Cloud Services** - For scalable analysis workloads

### Deployment Architecture

```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   Client App    │    │   Web Service   │    │  Docker Image   │
│                 │    │                 │    │                 │
│  SharpAngr      │    │  SharpAngr      │    │  SharpAngr      │
│  NuGet Package  │    │  Web API        │    │  Container      │
└─────────────────┘    └─────────────────┘    └─────────────────┘
         │                       │                       │
         └───────────────────────┼───────────────────────┘
                                 │
         ┌─────────────────────────────────────────────┐
         │          Production Environment              │
         │  • Logging & Monitoring                     │
         │  • Configuration Management                 │
         │  • Security & Access Control               │
         │  • Performance Optimization                │
         └─────────────────────────────────────────────┘
```

## NuGet Package Publishing

### Package Structure

```
SharpAngr/
├── SharpAngr.nuspec                 # Package metadata
├── lib/
│   ├── net6.0/
│   │   ├── SharpAngr.dll
│   │   ├── SharpAngr.xml           # XML documentation
│   │   └── SharpAngr.deps.json
│   ├── net7.0/
│   │   └── [same files]
│   └── net8.0/
│       └── [same files]
├── tools/
│   └── install.ps1                 # Installation script
├── content/
│   └── Config/
│       └── SharpAngr.config.json   # Default configuration
├── build/
│   └── SharpAngr.targets           # MSBuild targets
└── README.md                       # Package documentation
```

### NuGet Specification

Create `SharpAngr.nuspec`:

```xml
<?xml version="1.0" encoding="utf-8"?>
<package xmlns="http://schemas.microsoft.com/packaging/2012/06/nuspec.xsd">
  <metadata>
    <id>SharpAngr</id>
    <version>1.0.0</version>
    <title>SharpAngr - High-Performance Binary Analysis Framework</title>
    <authors>SharpAngr Team</authors>
    <owners>SharpAngr Team</owners>
    <license type="expression">MIT</license>
    <projectUrl>https://github.com/your-org/sharpAngr</projectUrl>
    <repository type="git" url="https://github.com/your-org/sharpAngr.git" />
    <icon>icon.png</icon>
    <readme>README.md</readme>
    <description>
      SharpAngr is a high-performance binary analysis framework for .NET, providing 
      3-5x faster analysis than Python angr with comprehensive reverse engineering capabilities.
    </description>
    <summary>
      High-performance binary analysis framework with CFG generation, variable recovery, 
      decompilation, and symbolic execution capabilities.
    </summary>
    <releaseNotes>
      - Initial release with core analysis capabilities
      - Support for PE, ELF, and Mach-O binaries
      - Multi-architecture support (x86, x64, ARM, ARM64)
      - Python angr compatibility layer
      - Comprehensive API documentation
    </releaseNotes>
    <tags>binary-analysis reverse-engineering security malware-analysis decompilation cfg symbolic-execution</tags>
    <dependencies>
      <group targetFramework="net6.0">
        <dependency id="Microsoft.Extensions.Logging" version="6.0.0" />
        <dependency id="Microsoft.Extensions.DependencyInjection" version="6.0.0" />
        <dependency id="Newtonsoft.Json" version="13.0.3" />
        <dependency id="System.Memory" version="4.5.4" />
      </group>
      <group targetFramework="net7.0">
        <dependency id="Microsoft.Extensions.Logging" version="7.0.0" />
        <dependency id="Microsoft.Extensions.DependencyInjection" version="7.0.0" />
        <dependency id="Newtonsoft.Json" version="13.0.3" />
      </group>
      <group targetFramework="net8.0">
        <dependency id="Microsoft.Extensions.Logging" version="8.0.0" />
        <dependency id="Microsoft.Extensions.DependencyInjection" version="8.0.0" />
        <dependency id="Newtonsoft.Json" version="13.0.3" />
      </group>
    </dependencies>
  </metadata>
  <files>
    <!-- Libraries -->
    <file src="bin\Release\net6.0\SharpAngr.dll" target="lib\net6.0\SharpAngr.dll" />
    <file src="bin\Release\net6.0\SharpAngr.xml" target="lib\net6.0\SharpAngr.xml" />
    <file src="bin\Release\net6.0\SharpAngr.deps.json" target="lib\net6.0\SharpAngr.deps.json" />
    
    <file src="bin\Release\net7.0\SharpAngr.dll" target="lib\net7.0\SharpAngr.dll" />
    <file src="bin\Release\net7.0\SharpAngr.xml" target="lib\net7.0\SharpAngr.xml" />
    <file src="bin\Release\net7.0\SharpAngr.deps.json" target="lib\net7.0\SharpAngr.deps.json" />
    
    <file src="bin\Release\net8.0\SharpAngr.dll" target="lib\net8.0\SharpAngr.dll" />
    <file src="bin\Release\net8.0\SharpAngr.xml" target="lib\net8.0\SharpAngr.xml" />
    <file src="bin\Release\net8.0\SharpAngr.deps.json" target="lib\net8.0\SharpAngr.deps.json" />
    
    <!-- Tools -->
    <file src="tools\install.ps1" target="tools\install.ps1" />
    
    <!-- Content -->
    <file src="Config\SharpAngr.config.json" target="content\Config\SharpAngr.config.json" />
    
    <!-- Build -->
    <file src="build\SharpAngr.targets" target="build\SharpAngr.targets" />
    
    <!-- Documentation -->
    <file src="README.md" target="README.md" />
    <file src="icon.png" target="icon.png" />
  </files>
</package>
```

### MSBuild Targets

Create `build/SharpAngr.targets`:

```xml
<Project>
  <PropertyGroup>
    <SharpAngrConfigPath Condition="'$(SharpAngrConfigPath)' == ''">$(MSBuildProjectDirectory)\Config\SharpAngr.config.json</SharpAngrConfigPath>
  </PropertyGroup>
  
  <ItemGroup>
    <Content Include="$(SharpAngrConfigPath)" Condition="Exists('$(SharpAngrConfigPath)')">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </Content>
  </ItemGroup>
  
  <Target Name="SharpAngrPostBuild" AfterTargets="Build">
    <Message Text="SharpAngr: Binary analysis framework loaded successfully" Importance="high" />
    <Message Text="SharpAngr: Configuration file: $(SharpAngrConfigPath)" Importance="normal" />
  </Target>
</Project>
```

### Installation Script

Create `tools/install.ps1`:

```powershell
param($installPath, $toolsPath, $package, $project)

Write-Host "Installing SharpAngr v$($package.Version)"

# Create Config directory if it doesn't exist
$configDir = Join-Path $project.ProjectDirectories "Config"
if (!(Test-Path $configDir)) {
    New-Item -ItemType Directory -Path $configDir -Force
}

# Copy configuration file
$sourceConfig = Join-Path $toolsPath "..\content\Config\SharpAngr.config.json"
$targetConfig = Join-Path $configDir "SharpAngr.config.json"

if (Test-Path $sourceConfig) {
    if (!(Test-Path $targetConfig)) {
        Copy-Item $sourceConfig $targetConfig
        Write-Host "Created SharpAngr configuration file at $targetConfig"
    } else {
        Write-Host "SharpAngr configuration file already exists at $targetConfig"
    }
}

Write-Host "SharpAngr installation completed successfully!"
Write-Host "Documentation: https://github.com/your-org/sharpAngr/docs"
Write-Host "Examples: https://github.com/your-org/sharpAngr/examples"
```

### Build and Publish Commands

```powershell
# Build for multiple frameworks
dotnet build -c Release -f net6.0
dotnet build -c Release -f net7.0
dotnet build -c Release -f net8.0

# Create NuGet package
nuget pack SharpAngr.nuspec -BasePath . -OutputDirectory packages

# Publish to NuGet (requires API key)
nuget push packages\SharpAngr.1.0.0.nupkg -Source https://api.nuget.org/v3/index.json -ApiKey YOUR_API_KEY

# Or publish using dotnet CLI
dotnet nuget push packages\SharpAngr.1.0.0.nupkg --source https://api.nuget.org/v3/index.json --api-key YOUR_API_KEY
```

## Application Deployment

### Self-Contained Deployment

For standalone applications that include the .NET runtime:

```xml
<!-- In your application's .csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <PublishSingleFile>true</PublishSingleFile>
    <SelfContained>true</SelfContained>
    <RuntimeIdentifier>win-x64</RuntimeIdentifier>
    <IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>
  </PropertyGroup>
  
  <ItemGroup>
    <PackageReference Include="SharpAngr" Version="1.0.0" />
  </ItemGroup>
</Project>
```

Publish commands:
```powershell
# Windows x64
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true

# Linux x64
dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true

# macOS x64
dotnet publish -c Release -r osx-x64 --self-contained true -p:PublishSingleFile=true

# macOS ARM64
dotnet publish -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=true
```

### Framework-Dependent Deployment

For smaller deployments where .NET runtime is already installed:

```powershell
# Framework-dependent deployment
dotnet publish -c Release --no-self-contained
```

### Web API Deployment

For ASP.NET Core web services:

```csharp
// Program.cs
using SharpAngr;
using SharpAngr.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Add SharpAngr services
builder.Services.AddSharpAngr(options =>
{
    options.EnableParallelProcessing = true;
    options.MaxMemoryUsageMB = 4096;
});

// Configure logging
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Information);

// Add API documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSharpAngr(); // Custom middleware for SharpAngr

// API endpoints
app.MapPost("/analyze", async (IFormFile file, ISharpAngrService angrService) =>
{
    using var stream = file.OpenReadStream();
    var analysis = await angrService.AnalyzeBinaryAsync(stream);
    return Results.Ok(analysis);
});

app.Run();
```

## Configuration Management

### Configuration Structure

Create `Config/SharpAngr.config.json`:

```json
{
  "SharpAngr": {
    "General": {
      "EnableParallelProcessing": true,
      "MaxMemoryUsageMB": 4096,
      "DefaultTimeout": "00:05:00",
      "LogLevel": "Information"
    },
    "Analysis": {
      "CFG": {
        "DefaultMode": "Fast",
        "EnableCaching": true,
        "MaxFunctions": 10000
      },
      "VariableRecovery": {
        "EnableTypeInference": true,
        "AggressiveTypeInference": false,
        "MaxAnalysisTime": "00:02:00",
        "EnableIncrementalAnalysis": true
      },
      "Decompilation": {
        "MaxDecompilationTime": "00:01:00",
        "MaxComplexity": 500,
        "SimplifyControlFlow": true,
        "EnableTypeInference": true
      }
    },
    "Performance": {
      "EnableProfiling": false,
      "ProfilingDetailLevel": "Normal",
      "EnableMemoryTracking": false,
      "EnableGCTracking": false,
      "OptimalThreadCount": 0
    },
    "Security": {
      "EnableSandbox": true,
      "MaxFileSize": 104857600,
      "AllowedFileTypes": ["exe", "dll", "elf", "so", "dylib"],
      "ScanTimeout": "00:10:00"
    },
    "Compatibility": {
      "EnablePythonAngrMode": false,
      "UseSnakeCaseNaming": false,
      "EmulateAngrExceptions": false
    }
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "SharpAngr": "Information",
      "Microsoft": "Warning",
      "System": "Warning"
    }
  }
}
```

### Environment-Specific Configurations

#### Development Configuration
`Config/appsettings.Development.json`:
```json
{
  "SharpAngr": {
    "General": {
      "LogLevel": "Debug"
    },
    "Performance": {
      "EnableProfiling": true,
      "ProfilingDetailLevel": "Detailed",
      "EnableMemoryTracking": true
    }
  },
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "SharpAngr": "Debug"
    }
  }
}
```

#### Production Configuration
`Config/appsettings.Production.json`:
```json
{
  "SharpAngr": {
    "General": {
      "LogLevel": "Warning",
      "MaxMemoryUsageMB": 8192
    },
    "Performance": {
      "EnableProfiling": false,
      "OptimalThreadCount": 16
    },
    "Security": {
      "EnableSandbox": true,
      "MaxFileSize": 52428800,
      "ScanTimeout": "00:05:00"
    }
  },
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "SharpAngr": "Information"
    }
  }
}
```

### Configuration Loading

```csharp
public class SharpAngrConfiguration
{
    public static SharpAngrOptions LoadConfiguration(IConfiguration configuration)
    {
        var options = new SharpAngrOptions();
        configuration.GetSection("SharpAngr").Bind(options);
        
        // Override with environment variables
        OverrideFromEnvironment(options);
        
        // Validate configuration
        ValidateConfiguration(options);
        
        return options;
    }
    
    private static void OverrideFromEnvironment(SharpAngrOptions options)
    {
        // Support environment variable overrides
        if (int.TryParse(Environment.GetEnvironmentVariable("SHARPANGR_MAX_MEMORY_MB"), out var maxMemory))
        {
            options.General.MaxMemoryUsageMB = maxMemory;
        }
        
        if (bool.TryParse(Environment.GetEnvironmentVariable("SHARPANGR_ENABLE_PROFILING"), out var enableProfiling))
        {
            options.Performance.EnableProfiling = enableProfiling;
        }
        
        if (Enum.TryParse<LogLevel>(Environment.GetEnvironmentVariable("SHARPANGR_LOG_LEVEL"), out var logLevel))
        {
            options.General.LogLevel = logLevel.ToString();
        }
    }
    
    private static void ValidateConfiguration(SharpAngrOptions options)
    {
        if (options.General.MaxMemoryUsageMB <= 0)
            throw new InvalidOperationException("MaxMemoryUsageMB must be positive");
        
        if (options.General.MaxMemoryUsageMB > 32768)
            throw new InvalidOperationException("MaxMemoryUsageMB cannot exceed 32GB");
        
        if (options.Security.MaxFileSize <= 0)
            throw new InvalidOperationException("MaxFileSize must be positive");
    }
}
```

## Docker Deployment

### Dockerfile

```dockerfile
# Use official .NET runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

# Use SDK image for building
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files
COPY ["SharpAngr.WebApi/SharpAngr.WebApi.csproj", "SharpAngr.WebApi/"]
COPY ["SharpAngr/SharpAngr.csproj", "SharpAngr/"]

# Restore dependencies
RUN dotnet restore "SharpAngr.WebApi/SharpAngr.WebApi.csproj"

# Copy source code
COPY . .

# Build application
WORKDIR "/src/SharpAngr.WebApi"
RUN dotnet build "SharpAngr.WebApi.csproj" -c Release -o /app/build

# Publish application
FROM build AS publish
RUN dotnet publish "SharpAngr.WebApi.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final runtime image
FROM base AS final
WORKDIR /app

# Install additional tools if needed
RUN apt-get update && apt-get install -y \
    file \
    binutils \
    && rm -rf /var/lib/apt/lists/*

# Copy application
COPY --from=publish /app/publish .

# Create non-root user for security
RUN adduser --disabled-password --gecos '' appuser && chown -R appuser /app
USER appuser

# Configure health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=30s --retries=3 \
    CMD curl -f http://localhost:80/health || exit 1

ENTRYPOINT ["dotnet", "SharpAngr.WebApi.dll"]
```

### Docker Compose

`docker-compose.yml`:
```yaml
version: '3.8'

services:
  sharpangr-api:
    build:
      context: .
      dockerfile: Dockerfile
    ports:
      - "8080:80"
      - "8443:443"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - SHARPANGR_MAX_MEMORY_MB=4096
      - SHARPANGR_ENABLE_PROFILING=false
      - ASPNETCORE_URLS=http://+:80
    volumes:
      - ./Config:/app/Config:ro
      - ./Logs:/app/Logs
    restart: unless-stopped
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:80/health"]
      interval: 30s
      timeout: 10s
      retries: 3
      start_period: 30s
    mem_limit: 6g
    memswap_limit: 6g
    
  nginx:
    image: nginx:alpine
    ports:
      - "80:80"
      - "443:443"
    volumes:
      - ./nginx.conf:/etc/nginx/nginx.conf:ro
      - ./ssl:/etc/nginx/ssl:ro
    depends_on:
      - sharpangr-api
    restart: unless-stopped

volumes:
  logs:
```

### Build and Deploy Commands

```bash
# Build Docker image
docker build -t sharpangr:latest .

# Run container
docker run -d \
  --name sharpangr \
  -p 8080:80 \
  -e SHARPANGR_MAX_MEMORY_MB=4096 \
  -v $(pwd)/Config:/app/Config:ro \
  -v $(pwd)/Logs:/app/Logs \
  sharpangr:latest

# Deploy with docker-compose
docker-compose up -d

# Scale service
docker-compose up -d --scale sharpangr-api=3

# View logs
docker-compose logs -f sharpangr-api

# Update deployment
docker-compose pull && docker-compose up -d
```

## CI/CD Integration

### GitHub Actions

`.github/workflows/deploy.yml`:
```yaml
name: Build and Deploy SharpAngr

on:
  push:
    branches: [ main, develop ]
    tags: [ 'v*' ]
  pull_request:
    branches: [ main ]

env:
  REGISTRY: ghcr.io
  IMAGE_NAME: ${{ github.repository }}

jobs:
  test:
    runs-on: ubuntu-latest
    
    steps:
    - uses: actions/checkout@v3
    
    - name: Setup .NET
      uses: actions/setup-dotnet@v3
      with:
        dotnet-version: 8.0.x
        
    - name: Restore dependencies
      run: dotnet restore
      
    - name: Build
      run: dotnet build --no-restore -c Release
      
    - name: Test
      run: dotnet test --no-build --verbosity normal -c Release
      
    - name: Upload test results
      uses: actions/upload-artifact@v3
      if: always()
      with:
        name: test-results
        path: TestResults/

  build-and-push:
    needs: test
    runs-on: ubuntu-latest
    permissions:
      contents: read
      packages: write
      
    steps:
    - name: Checkout repository
      uses: actions/checkout@v3
      
    - name: Log in to Container Registry
      uses: docker/login-action@v2
      with:
        registry: ${{ env.REGISTRY }}
        username: ${{ github.actor }}
        password: ${{ secrets.GITHUB_TOKEN }}
        
    - name: Extract metadata
      id: meta
      uses: docker/metadata-action@v4
      with:
        images: ${{ env.REGISTRY }}/${{ env.IMAGE_NAME }}
        tags: |
          type=ref,event=branch
          type=ref,event=pr
          type=semver,pattern={{version}}
          type=semver,pattern={{major}}.{{minor}}
          
    - name: Build and push Docker image
      uses: docker/build-push-action@v4
      with:
        context: .
        push: true
        tags: ${{ steps.meta.outputs.tags }}
        labels: ${{ steps.meta.outputs.labels }}

  deploy-staging:
    needs: build-and-push
    runs-on: ubuntu-latest
    if: github.ref == 'refs/heads/develop'
    environment: staging
    
    steps:
    - name: Deploy to staging
      run: |
        echo "Deploying to staging environment"
        # Add your deployment script here
        
  deploy-production:
    needs: build-and-push
    runs-on: ubuntu-latest
    if: startsWith(github.ref, 'refs/tags/v')
    environment: production
    
    steps:
    - name: Deploy to production
      run: |
        echo "Deploying to production environment"
        # Add your deployment script here

  publish-nuget:
    needs: test
    runs-on: ubuntu-latest
    if: startsWith(github.ref, 'refs/tags/v')
    
    steps:
    - uses: actions/checkout@v3
    
    - name: Setup .NET
      uses: actions/setup-dotnet@v3
      with:
        dotnet-version: 8.0.x
        
    - name: Create NuGet package
      run: |
        dotnet pack -c Release -o packages/
        
    - name: Publish to NuGet
      run: |
        dotnet nuget push packages/*.nupkg \
          --source https://api.nuget.org/v3/index.json \
          --api-key ${{ secrets.NUGET_API_KEY }}
```

### Azure DevOps Pipeline

`azure-pipelines.yml`:
```yaml
trigger:
  branches:
    include:
    - main
    - develop
  tags:
    include:
    - v*

pool:
  vmImage: 'ubuntu-latest'

variables:
  buildConfiguration: 'Release'
  dotnetVersion: '8.0.x'

stages:
- stage: Build
  displayName: 'Build and Test'
  jobs:
  - job: Build
    displayName: 'Build Job'
    
    steps:
    - task: UseDotNet@2
      displayName: 'Use .NET $(dotnetVersion)'
      inputs:
        version: $(dotnetVersion)
        
    - task: DotNetCoreCLI@2
      displayName: 'Restore packages'
      inputs:
        command: 'restore'
        projects: '**/*.csproj'
        
    - task: DotNetCoreCLI@2
      displayName: 'Build solution'
      inputs:
        command: 'build'
        projects: '**/*.csproj'
        arguments: '--configuration $(buildConfiguration) --no-restore'
        
    - task: DotNetCoreCLI@2
      displayName: 'Run tests'
      inputs:
        command: 'test'
        projects: '**/*Tests.csproj'
        arguments: '--configuration $(buildConfiguration) --no-build --logger trx --collect "Code coverage"'
        
    - task: PublishTestResults@2
      displayName: 'Publish test results'
      inputs:
        testResultsFormat: 'VSTest'
        testResultsFiles: '**/*.trx'

- stage: Package
  displayName: 'Package Application'
  dependsOn: Build
  condition: succeeded()
  
  jobs:
  - job: Package
    displayName: 'Create Packages'
    
    steps:
    - task: DotNetCoreCLI@2
      displayName: 'Create NuGet package'
      inputs:
        command: 'pack'
        packagesToPack: '**/SharpAngr.csproj'
        configuration: $(buildConfiguration)
        outputDir: '$(Build.ArtifactStagingDirectory)/packages'
        
    - task: PublishBuildArtifacts@1
      displayName: 'Publish NuGet artifacts'
      inputs:
        pathToPublish: '$(Build.ArtifactStagingDirectory)/packages'
        artifactName: 'nuget-packages'

- stage: Deploy
  displayName: 'Deploy to Environments'
  dependsOn: Package
  condition: and(succeeded(), or(eq(variables['Build.SourceBranch'], 'refs/heads/main'), startsWith(variables['Build.SourceBranch'], 'refs/tags/v')))
  
  jobs:
  - deployment: DeployProduction
    displayName: 'Deploy to Production'
    environment: 'Production'
    strategy:
      runOnce:
        deploy:
          steps:
          - download: current
            artifact: nuget-packages
            
          - task: NuGetCommand@2
            displayName: 'Push to NuGet'
            inputs:
              command: 'push'
              packagesToPush: '$(Pipeline.Workspace)/nuget-packages/*.nupkg'
              nuGetFeedType: 'external'
              publishFeedCredentials: 'NuGet-SharpAngr'
```

## Monitoring and Logging

### Structured Logging

```csharp
public class SharpAngrService
{
    private readonly ILogger<SharpAngrService> _logger;
    
    public async Task<AnalysisResult> AnalyzeBinaryAsync(Stream binaryStream)
    {
        using var activity = Activity.StartActivity("BinaryAnalysis");
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            _logger.LogInformation("Starting binary analysis. Size: {FileSize} bytes", 
                binaryStream.Length);
            
            using var project = SharpAngr.Project.Load(binaryStream);
            
            _logger.LogInformation("Binary loaded successfully. Format: {BinaryFormat}, Architecture: {Architecture}", 
                project.BinaryFormat, project.Architecture);
            
            var cfg = project.Analyses.CFGFast();
            
            _logger.LogInformation("CFG analysis completed. Functions: {FunctionCount}, Basic blocks: {BasicBlockCount}", 
                cfg.Functions.Count, cfg.TotalBasicBlocks);
            
            var result = new AnalysisResult
            {
                FunctionCount = cfg.Functions.Count,
                BasicBlockCount = cfg.TotalBasicBlocks,
                BinaryFormat = project.BinaryFormat.ToString(),
                Architecture = project.Architecture.ToString(),
                AnalysisTimeMs = stopwatch.ElapsedMilliseconds
            };
            
            _logger.LogInformation("Binary analysis completed successfully in {ElapsedMs}ms", 
                stopwatch.ElapsedMilliseconds);
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Binary analysis failed after {ElapsedMs}ms", 
                stopwatch.ElapsedMilliseconds);
            throw;
        }
    }
}
```

### Application Insights Integration

```csharp
// Program.cs
builder.Services.AddApplicationInsightsTelemetry();

// Custom telemetry
public class SharpAngrTelemetry
{
    private readonly TelemetryClient _telemetryClient;
    
    public void TrackAnalysisMetrics(AnalysisResult result)
    {
        _telemetryClient.TrackMetric("AnalysisTime", result.AnalysisTimeMs);
        _telemetryClient.TrackMetric("FunctionCount", result.FunctionCount);
        _telemetryClient.TrackMetric("BasicBlockCount", result.BasicBlockCount);
        
        _telemetryClient.TrackEvent("BinaryAnalysisCompleted", new Dictionary<string, string>
        {
            ["BinaryFormat"] = result.BinaryFormat,
            ["Architecture"] = result.Architecture,
            ["Success"] = "true"
        });
    }
}
```

### Health Checks

```csharp
// Add health checks
builder.Services.AddHealthChecks()
    .AddCheck<SharpAngrHealthCheck>("sharpangr")
    .AddMemoryHealthCheck("memory", 1024 * 1024 * 1024) // 1GB limit
    .AddDiskStorageHealthCheck(opts => opts.AddDrive("C:\\", 1024)); // 1GB free space

public class SharpAngrHealthCheck : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Test basic SharpAngr functionality
            var testBinary = CreateTestBinary();
            using var project = SharpAngr.Project.Load(testBinary);
            var cfg = project.Analyses.CFGFast();
            
            return HealthCheckResult.Healthy("SharpAngr is functioning correctly");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("SharpAngr health check failed", ex);
        }
    }
    
    private byte[] CreateTestBinary()
    {
        // Return minimal valid PE/ELF binary for testing
        return new byte[] { /* minimal binary */ };
    }
}
```

## Security Considerations

### Secure Configuration

```csharp
public class SecurityConfiguration
{
    public static void ConfigureSecureDefaults(SharpAngrOptions options)
    {
        // Enable sandbox mode
        options.Security.EnableSandbox = true;
        
        // Limit file sizes
        options.Security.MaxFileSize = 100 * 1024 * 1024; // 100MB
        
        // Set analysis timeouts
        options.Analysis.VariableRecovery.MaxAnalysisTime = TimeSpan.FromMinutes(5);
        options.Analysis.Decompilation.MaxDecompilationTime = TimeSpan.FromMinutes(2);
        
        // Restrict file types
        options.Security.AllowedFileTypes = new[] { "exe", "dll", "elf", "so" };
        
        // Enable memory limits
        options.General.MaxMemoryUsageMB = 4096;
    }
}
```

### Input Validation

```csharp
public class BinaryValidator
{
    private readonly ILogger<BinaryValidator> _logger;
    
    public async Task<ValidationResult> ValidateBinaryAsync(Stream binaryStream)
    {
        var result = new ValidationResult();
        
        // Check file size
        if (binaryStream.Length > 100 * 1024 * 1024)
        {
            result.Errors.Add("File size exceeds maximum allowed (100MB)");
            return result;
        }
        
        // Check file signature
        var header = new byte[4];
        await binaryStream.ReadAsync(header, 0, 4);
        binaryStream.Position = 0;
        
        if (!IsValidBinaryHeader(header))
        {
            result.Errors.Add("Invalid binary format");
            return result;
        }
        
        // Scan for malicious patterns
        if (await ContainsSuspiciousPatternsAsync(binaryStream))
        {
            result.Warnings.Add("Binary contains suspicious patterns");
        }
        
        result.IsValid = result.Errors.Count == 0;
        return result;
    }
    
    private static bool IsValidBinaryHeader(byte[] header)
    {
        // PE header
        if (header[0] == 0x4D && header[1] == 0x5A) return true;
        
        // ELF header
        if (header[0] == 0x7F && header[1] == 0x45 && 
            header[2] == 0x4C && header[3] == 0x46) return true;
        
        // Mach-O headers
        if ((header[0] == 0xFE && header[1] == 0xED && header[2] == 0xFA && header[3] == 0xCE) ||
            (header[0] == 0xFE && header[1] == 0xED && header[2] == 0xFA && header[3] == 0xCF) ||
            (header[0] == 0xCE && header[1] == 0xFA && header[2] == 0xED && header[3] == 0xFE) ||
            (header[0] == 0xCF && header[1] == 0xFA && header[2] == 0xED && header[3] == 0xFE))
            return true;
        
        return false;
    }
    
    private async Task<bool> ContainsSuspiciousPatternsAsync(Stream stream)
    {
        // Implement malware signature detection
        // This is a simplified example
        var buffer = new byte[1024];
        while (await stream.ReadAsync(buffer, 0, buffer.Length) > 0)
        {
            // Check for suspicious byte patterns
            if (ContainsSuspiciousBytes(buffer))
                return true;
        }
        
        stream.Position = 0;
        return false;
    }
    
    private static bool ContainsSuspiciousBytes(byte[] buffer)
    {
        // Simplified suspicious pattern detection
        var suspiciousPatterns = new byte[][]
        {
            new byte[] { 0xFC, 0x48, 0x83, 0xE4, 0xF0 }, // Common shellcode pattern
            // Add more patterns as needed
        };
        
        foreach (var pattern in suspiciousPatterns)
        {
            if (ContainsPattern(buffer, pattern))
                return true;
        }
        
        return false;
    }
    
    private static bool ContainsPattern(byte[] haystack, byte[] needle)
    {
        for (int i = 0; i <= haystack.Length - needle.Length; i++)
        {
            bool found = true;
            for (int j = 0; j < needle.Length; j++)
            {
                if (haystack[i + j] != needle[j])
                {
                    found = false;
                    break;
                }
            }
            if (found) return true;
        }
        return false;
    }
}
```

---

## Deployment Checklist

### Pre-Deployment

- [ ] **Security Review**
  - [ ] Input validation implemented
  - [ ] Sandbox mode configured
  - [ ] File size limits set
  - [ ] Timeout limits configured

- [ ] **Performance Testing**
  - [ ] Load testing completed
  - [ ] Memory usage validated
  - [ ] Benchmark tests passed

- [ ] **Configuration**
  - [ ] Production configuration reviewed
  - [ ] Environment variables documented
  - [ ] Secrets management configured

### Post-Deployment

- [ ] **Monitoring**
  - [ ] Health checks responding
  - [ ] Metrics collection active
  - [ ] Alerting configured

- [ ] **Documentation**
  - [ ] Deployment guide updated
  - [ ] API documentation published
  - [ ] Release notes created

- [ ] **Validation**
  - [ ] Integration tests passed
  - [ ] Performance benchmarks met
  - [ ] Security scans completed

---

*For deployment support, see our [GitHub Issues](https://github.com/your-org/sharpAngr/issues) or [Deployment Documentation](https://github.com/your-org/sharpAngr/docs/deployment).*