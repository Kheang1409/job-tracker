FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["JobDiscoveryService/JobDiscoveryService.csproj", "JobDiscoveryService/"]
COPY ["SharedKernel/SharedKernel.csproj", "SharedKernel/"]
RUN dotnet restore "JobDiscoveryService/JobDiscoveryService.csproj"
COPY . .
WORKDIR "/src/JobDiscoveryService"
RUN dotnet build "JobDiscoveryService.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "JobDiscoveryService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "JobDiscoveryService.dll"]