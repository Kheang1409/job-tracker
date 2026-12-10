# Job Tracker Sync Worker - Background job synchronization
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY JobTrackerApp.sln .
COPY SharedKernel/SharedKernel.csproj SharedKernel/
COPY JobDiscoveryService/JobDiscoveryService.csproj JobDiscoveryService/
COPY JobTrackerSync/JobTrackerSync.csproj JobTrackerSync/

RUN dotnet restore JobTrackerSync/JobTrackerSync.csproj

COPY . .
WORKDIR /src/JobTrackerSync
RUN dotnet publish JobTrackerSync.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl ca-certificates \
    && update-ca-certificates \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

# No port exposure needed for background worker
ENTRYPOINT ["dotnet", "JobTrackerSync.dll"]