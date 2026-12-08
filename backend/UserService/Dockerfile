FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj files and restore dependencies
COPY UserService/UserService.csproj ./UserService/
COPY SharedKernel/SharedKernel.csproj ./SharedKernel/

RUN dotnet restore ./UserService/UserService.csproj

# Copy full source and build
COPY . .
RUN dotnet publish ./UserService/UserService.csproj -c Release -o /app/publish --no-restore

# Runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends ca-certificates curl \
    && update-ca-certificates \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .

EXPOSE 8080
ENTRYPOINT ["dotnet", "UserService.dll"]
