# Multi-stage build for the API. Build context is the repository root (see docker-compose.yml)
# so the Api project's reference to Core can be restored and published.

# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj files first and restore — this layer is cached unless a csproj changes.
COPY src/ProbabilityCalculator.Core/ProbabilityCalculator.Core.csproj src/ProbabilityCalculator.Core/
COPY src/ProbabilityCalculator.Api/ProbabilityCalculator.Api.csproj src/ProbabilityCalculator.Api/
RUN dotnet restore src/ProbabilityCalculator.Api/ProbabilityCalculator.Api.csproj

# Copy the rest of the source and publish a release build.
COPY src/ src/
RUN dotnet publish src/ProbabilityCalculator.Api/ProbabilityCalculator.Api.csproj \
    -c Release -o /app/publish --no-restore

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Kestrel listens on 8080 in-container (the default for the .NET images).
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

# Directory for the Serilog rolling file + the calculation audit log (mount a volume here).
RUN mkdir -p /app/logs

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ProbabilityCalculator.Api.dll"]
