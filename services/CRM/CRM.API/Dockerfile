# ============================
# BUILD STAGE
# ============================
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy csproj files (respecting the CRM dependency graph) for a cached restore
COPY services/CRM/CRM.API/CRM.API.csproj services/CRM/CRM.API/
COPY services/CRM/CRM.Application/CRM.Application.csproj services/CRM/CRM.Application/
COPY services/CRM/CRM.Contracts/CRM.Contracts.csproj services/CRM/CRM.Contracts/
COPY services/CRM/CRM.Domain/CRM.Domain.csproj services/CRM/CRM.Domain/
COPY services/CRM/CRM.Infrastructure/CRM.Infrastructure.csproj services/CRM/CRM.Infrastructure/
COPY BusinessAsUsual.Core/BusinessAsUsual.Core.csproj BusinessAsUsual.Core/
COPY backend/BusinessAsUsual.Domain/BusinessAsUsual.Domain.csproj backend/BusinessAsUsual.Domain/
COPY backend/BusinessAsUsual.Application/BusinessAsUsual.Application.csproj backend/BusinessAsUsual.Application/
COPY backend/BusinessAsUsual.Infrastructure/BusinessAsUsual.Infrastructure.csproj backend/BusinessAsUsual.Infrastructure/

# Restore
# Retry the isolated restore to survive transient NuGet connectivity on small
# EC2 instances (a flaky network otherwise fails restore with exit code 82).
RUN for i in 1 2 3; do \
      dotnet restore services/CRM/CRM.API/CRM.API.csproj && break; \
      if [ "$i" = "3" ]; then echo "restore failed after 3 attempts"; exit 1; fi; \
      echo "restore attempt $i failed; retrying in 10s..."; sleep 10; \
    done

# Copy source
COPY services/CRM/CRM.API services/CRM/CRM.API
COPY services/CRM/CRM.Application services/CRM/CRM.Application
COPY services/CRM/CRM.Contracts services/CRM/CRM.Contracts
COPY services/CRM/CRM.Domain services/CRM/CRM.Domain
COPY services/CRM/CRM.Infrastructure services/CRM/CRM.Infrastructure
COPY BusinessAsUsual.Core BusinessAsUsual.Core
COPY backend/BusinessAsUsual.Domain backend/BusinessAsUsual.Domain
COPY backend/BusinessAsUsual.Application backend/BusinessAsUsual.Application
COPY backend/BusinessAsUsual.Infrastructure backend/BusinessAsUsual.Infrastructure

# Publish
RUN dotnet publish services/CRM/CRM.API/CRM.API.csproj -c Release -o /app/publish

# ============================
# RUNTIME STAGE
# ============================
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# curl is used by the container HEALTHCHECK below
RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_URLS=http://+:80
EXPOSE 80

HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
    CMD curl -fsS http://localhost:80/health || exit 1

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CRM.API.dll"]
