# ----------------------
# 1. Build stage
# ----------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy build props and the solution first so the restore layer is cached
COPY global.json Directory.Build.props Directory.Packages.props *.sln ./
COPY src/ ./src/

# Restore dependencies
RUN dotnet restore linkup-api.sln

# Build and publish
RUN dotnet publish ./src/Web/Web.csproj -c Release --no-restore -o /app/publish

# ----------------------
# 2. Runtime stage
# ----------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# Run as the non-root "app" user shipped with the base image
USER app

ENTRYPOINT ["dotnet", "Web.dll"]
