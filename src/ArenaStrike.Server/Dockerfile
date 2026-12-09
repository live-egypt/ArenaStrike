# ArenaStrike Server - production image.
# Multi-stage, chiseled runtime, non-root, no shell, no package manager.
# Pin digests in the release pipeline (docker buildx --push records them);
# tags are used here so Dependabot can propose base-image updates.
# No HEALTHCHECK inside the image: chiseled has no shell/curl.
# Orchestrators probe GET /health from OUTSIDE the container.

# ---- restore (cached until .csproj files change) ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS restore
WORKDIR /src
COPY ["src/ArenaStrike.Core/ArenaStrike.Core.csproj", "src/ArenaStrike.Core/"]
COPY ["src/ArenaStrike.Server/ArenaStrike.Server.csproj", "src/ArenaStrike.Server/"]
COPY ["Directory.Build.props", "."]
COPY ["Directory.Packages.props", "."]
COPY ["NuGet.config", "."]
RUN dotnet restore "src/ArenaStrike.Server/ArenaStrike.Server.csproj"

# ---- build + publish ----
FROM restore AS build
WORKDIR /src
COPY . .
RUN dotnet publish "src/ArenaStrike.Server/ArenaStrike.Server.csproj" \
    -c Release \
    --no-restore \
    -o /app/publish \
    /p:UseAppHost=false

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
# 'app' (UID 1654) ships in every .NET 8+ image. Never run as root.
USER app
ENTRYPOINT ["dotnet", "ArenaStrike.Server.dll"]
