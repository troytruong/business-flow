# syntax=docker/dockerfile:1
# Build context must be the repository root (needed for project references across src/*).

FROM mcr.microsoft.com/dotnet/sdk:10.0.103 AS build
WORKDIR /src

# MSBuild's node-reuse feature keeps worker processes alive to serve a *later* build -- there
# never is one here, since BuildKit tears down each RUN step's container the moment it exits.
# Left enabled, those orphaned nodes just compete for CPU/memory with nothing to reuse them,
# and under the load of docker-compose building every service in this repo concurrently that
# contention can stall a `dotnet restore`/`publish`/`ef` invocation indefinitely waiting on a
# starved node's handshake -- observed as a single service's publish step hanging 20+ minutes
# while every other service finished in seconds.
ENV MSBUILDDISABLENODEREUSE=1

COPY CmsBlazor.slnx Directory.Build.props ./
COPY src/CmsBlazor.Core/CmsBlazor.Core.csproj src/CmsBlazor.Core/
COPY src/CmsBlazor.Database.Cms/CmsBlazor.Database.Cms.csproj src/CmsBlazor.Database.Cms/
COPY src/CmsBlazor.Database.BackOfficeIdentity/CmsBlazor.Database.BackOfficeIdentity.csproj src/CmsBlazor.Database.BackOfficeIdentity/
COPY src/CmsBlazor.Database.ConsumerIdentity/CmsBlazor.Database.ConsumerIdentity.csproj src/CmsBlazor.Database.ConsumerIdentity/
COPY src/CmsBlazor.Security/CmsBlazor.Security.csproj src/CmsBlazor.Security/
COPY src/CmsBlazor.BackOffice.Security/CmsBlazor.BackOffice.Security.csproj src/CmsBlazor.BackOffice.Security/
COPY src/CmsBlazor.PublicSite.Security/CmsBlazor.PublicSite.Security.csproj src/CmsBlazor.PublicSite.Security/
COPY src/CmsBlazor.DataExecutionQueries/CmsBlazor.DataExecutionQueries.csproj src/CmsBlazor.DataExecutionQueries/
COPY src/CmsBlazor.Storage/CmsBlazor.Storage.csproj src/CmsBlazor.Storage/
COPY src/CmsBlazor.Integration.HangFireProvider/CmsBlazor.Integration.HangFireProvider.csproj src/CmsBlazor.Integration.HangFireProvider/
COPY src/CmsBlazor.Integration.PuppeteerPdf/CmsBlazor.Integration.PuppeteerPdf.csproj src/CmsBlazor.Integration.PuppeteerPdf/
COPY src/CmsBlazor.Integration.SignalR/CmsBlazor.Integration.SignalR.csproj src/CmsBlazor.Integration.SignalR/
COPY src/CmsBlazor.Integration.Smtp/CmsBlazor.Integration.Smtp.csproj src/CmsBlazor.Integration.Smtp/
COPY src/CmsBlazor.BusinessCommands/CmsBlazor.BusinessCommands.csproj src/CmsBlazor.BusinessCommands/
COPY src/CmsBlazor.BackOffice.WebApi/CmsBlazor.BackOffice.WebApi.csproj src/CmsBlazor.BackOffice.WebApi/

RUN dotnet restore src/CmsBlazor.BackOffice.WebApi/CmsBlazor.BackOffice.WebApi.csproj

COPY src/ src/

RUN dotnet publish src/CmsBlazor.BackOffice.WebApi/CmsBlazor.BackOffice.WebApi.csproj \
    -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Defaults this image to Production (appsettings.json only) when run standalone with no explicit
# override -- e.g. pushed to a registry and deployed outside this repo's docker-compose.yml.
# docker-compose.yml overrides this to Development for local dev, which layers
# appsettings.Development.json's overrides (FileSystem storage, mailpit SMTP, etc.) on top.
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .
# Development's FileStorage:StorageProvider is FileSystem (no real Azure creds needed for local
# dev), writing to the relative RootPath "CmsBlazorStorage" resolved against this WORKDIR. COPY
# above runs as root regardless of USER, so pre-create/chown before dropping to the non-root user
# below, or LocalFileSystemStorageService's Directory.CreateDirectory throws UnauthorizedAccessException.
RUN mkdir -p /app/CmsBlazorStorage && chown $APP_UID:$APP_UID /app/CmsBlazorStorage

USER $APP_UID

ENTRYPOINT ["dotnet", "CmsBlazor.BackOffice.WebApi.dll"]
