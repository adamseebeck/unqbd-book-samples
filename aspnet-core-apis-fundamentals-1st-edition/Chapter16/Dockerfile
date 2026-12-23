# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj and restore dependencies first (layer caching)
COPY ["WarehouseApi/WarehouseApi.csproj", "WarehouseApi/"]
RUN dotnet restore "WarehouseApi/WarehouseApi.csproj"

# Copy source and build
COPY . .
WORKDIR "/src/WarehouseApi"
RUN dotnet build "WarehouseApi.csproj" -c Release -o /app/build

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "WarehouseApi.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080

COPY --from=publish /app/publish .

# Run as the non-root user that the .NET images include
USER $APP_UID
ENTRYPOINT ["dotnet", "WarehouseApi.dll"]
