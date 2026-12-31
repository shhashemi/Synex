# Build context must be the repo root (see deploy/docker-compose.yml), because
# Synex.Server references Synex.Core and Synex.Shared outside this folder.
# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/Synex.Core/Synex.Core.csproj src/Synex.Core/
COPY src/Synex.Shared/Synex.Shared.csproj src/Synex.Shared/
COPY src/Synex.Server/Synex.Server.csproj src/Synex.Server/
RUN dotnet restore src/Synex.Server/Synex.Server.csproj

COPY src/Synex.Core/ src/Synex.Core/
COPY src/Synex.Shared/ src/Synex.Shared/
COPY src/Synex.Server/ src/Synex.Server/
RUN dotnet publish src/Synex.Server/Synex.Server.csproj \
        -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Runs as a non-root user; data/definitions and data/updates are bind-mounted
# (see docker-compose.yml) and must be readable/writable by this UID on the host.
RUN groupadd --gid 10001 synex && useradd --uid 10001 --gid synex --no-create-home synex

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true \
    DOTNET_EnableDiagnostics=0
EXPOSE 8080

COPY --from=build /app/publish .
RUN mkdir -p /app/definitions /app/updates && chown -R synex:synex /app

USER synex
ENTRYPOINT ["dotnet", "Synex.Server.dll"]
