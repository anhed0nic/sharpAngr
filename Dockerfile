# SharpAngr Production Dockerfile
FROM mcr.microsoft.com/dotnet/runtime:8.0 AS base
WORKDIR /app

# Install native dependencies for binary analysis
RUN apt-get update && apt-get install -y \
    libc6-dev \
    libunwind8 \
    libssl3 \
    libicu70 \
    && rm -rf /var/lib/apt/lists/*

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files
COPY ["src/SharpAngr.Core/SharpAngr.Core.csproj", "src/SharpAngr.Core/"]
COPY ["CSEx/src/CSEx.Core/CSEx.Core.csproj", "CSEx/src/CSEx.Core/"]
COPY ["CSEx/src/CSEx.IR/CSEx.IR.csproj", "CSEx/src/CSEx.IR/"]
COPY ["CSEx/src/CSEx.API/CSEx.API.csproj", "CSEx/src/CSEx.API/"]

# Restore dependencies
RUN dotnet restore "src/SharpAngr.Core/SharpAngr.Core.csproj"

# Copy source code
COPY . .

# Build application
WORKDIR "/src/src/SharpAngr.Core"
RUN dotnet build "SharpAngr.Core.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SharpAngr.Core.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app

# Create non-root user for security
RUN groupadd -r sharpangr && useradd -r -g sharpangr sharpangr

# Copy published application
COPY --from=publish /app/publish .

# Create directories for logs and data
RUN mkdir -p /app/logs /app/data /app/config && \
    chown -R sharpangr:sharpangr /app

# Switch to non-root user
USER sharpangr

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=30s --retries=3 \
  CMD dotnet SharpAngr.Core.dll --health-check || exit 1

# Environment variables for production
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DOTNET_gcServer=1
ENV DOTNET_gcConcurrent=1
ENV SHARPANGR_LOG_LEVEL=Information
ENV SHARPANGR_TELEMETRY_ENABLED=true

# Expose ports
EXPOSE 8080
EXPOSE 8081

ENTRYPOINT ["dotnet", "SharpAngr.Core.dll"]