# Combined Job Tracker API - Single container for all backend services
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and project files for caching
COPY JobTrackerApp.sln .
COPY SharedKernel/SharedKernel.csproj SharedKernel/
COPY UserService/UserService.csproj UserService/
COPY JobApplicationService/JobApplicationService.csproj JobApplicationService/
COPY JobDiscoveryService/JobDiscoveryService.csproj JobDiscoveryService/
COPY ApiGateway/ApiGateway.csproj ApiGateway/
COPY JobTrackerApi/JobTrackerApi.csproj JobTrackerApi/

# Restore dependencies
RUN dotnet restore JobTrackerApi/JobTrackerApi.csproj

# Copy all source
COPY . .

# Build and publish
WORKDIR /src/JobTrackerApi
RUN dotnet publish JobTrackerApi.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Install curl for health checks
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl ca-certificates \
    && update-ca-certificates \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

EXPOSE 8080

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=30s --retries=3 \
    CMD curl -f http://localhost:8080/health/ready || exit 1

ENTRYPOINT ["dotnet", "JobTrackerApi.dll"]