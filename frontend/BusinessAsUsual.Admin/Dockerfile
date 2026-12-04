# ============================
# BUILD STAGE
# ============================
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy csproj files
COPY frontend/BusinessAsUsual.Admin/BusinessAsUsual.Admin.csproj frontend/BusinessAsUsual.Admin/
COPY backend/BusinessAsUsual.Domain/BusinessAsUsual.Domain.csproj backend/BusinessAsUsual.Domain/
COPY backend/BusinessAsUsual.Application/BusinessAsUsual.Application.csproj backend/BusinessAsUsual.Application/
COPY backend/BusinessAsUsual.Infrastructure/BusinessAsUsual.Infrastructure.csproj backend/BusinessAsUsual.Infrastructure/
COPY BusinessAsUsual.Core/BusinessAsUsual.Core.csproj BusinessAsUsual.Core/
COPY shared/BusinessAsUsual.Shared.UI/BusinessAsUsual.Shared.UI.csproj shared/BusinessAsUsual.Shared.UI/

# Restore
RUN dotnet restore frontend/BusinessAsUsual.Admin/BusinessAsUsual.Admin.csproj

# Copy everything
COPY frontend/BusinessAsUsual.Admin frontend/BusinessAsUsual.Admin
COPY backend/BusinessAsUsual.Domain backend/BusinessAsUsual.Domain
COPY backend/BusinessAsUsual.Application backend/BusinessAsUsual.Application
COPY backend/BusinessAsUsual.Infrastructure backend/BusinessAsUsual.Infrastructure
COPY BusinessAsUsual.Core BusinessAsUsual.Core
COPY shared/BusinessAsUsual.Shared.UI shared/BusinessAsUsual.Shared.UI

# Publish
RUN dotnet publish frontend/BusinessAsUsual.Admin/BusinessAsUsual.Admin.csproj -c Release -o /app/publish

# ============================
# RUNTIME STAGE
# ============================
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:80

COPY --from=build /app/publish .
# .env.ci supplies secrets (e.g. GITHUB_DEPENDENCY_SCAN_TOKEN, JWT_SIGNING_KEY fallback) that
# ConfigLoader.LoadEnvironmentVariables() reads at startup when ASPNETCORE_ENVIRONMENT=CI.
# Copied explicitly since COPY --from=build only brings over the publish output, not repo root files.
COPY .env.ci /app/.env.ci

# ResxLocalizationService.RepositoryRoot resolves to Path.Combine(ContentRootPath, "..", "..")
# which, with ContentRootPath=/app (this WORKDIR), evaluates to "/" inside the container. The
# Localization Editor's KnownCatalogs are read directly off disk at startup (not embedded
# resources), so the source .resx trees it expects to find under /frontend, /services, and
# /shared must be copied to match that resolved root, or every catalog silently shows as
# "not found" (see ResxLocalizationService.GetCatalogs()'s skip-with-warning behavior).
COPY frontend/BusinessAsUsual.Web/Resources /frontend/BusinessAsUsual.Web/Resources
COPY services/CRM/CRM.Web/Resources /services/CRM/CRM.Web/Resources
COPY services/Finance/Finance.Web/Resources /services/Finance/Finance.Web/Resources
COPY services/HR/HR.Web/Resources /services/HR/HR.Web/Resources
COPY shared/BusinessAsUsual.Shared.UI/Resources /shared/BusinessAsUsual.Shared.UI/Resources
COPY shared/BusinessAsUsual.Shared.UI/Localization /shared/BusinessAsUsual.Shared.UI/Localization
ENTRYPOINT ["dotnet", "BusinessAsUsual.Admin.dll"]