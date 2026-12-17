# syntax=docker/dockerfile:1
# Build context must be the repository root (needed for project references across src/*).

FROM mcr.microsoft.com/dotnet/sdk:10.0.103 AS build
WORKDIR /src

# Disable MSBuild node reuse -- a RUN step's container is torn down the moment it exits, so a
# worker node can never actually be reused here; left enabled it's just a background process
# that can stall a dotnet invocation under the CPU/memory contention of docker-compose building
# every service concurrently (see CmsBlazor.BackOffice.WebApi/Dockerfile for the full story).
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
COPY src/CmsBlazor.PublicSite.WebApi/CmsBlazor.PublicSite.WebApi.csproj src/CmsBlazor.PublicSite.WebApi/

RUN dotnet restore src/CmsBlazor.PublicSite.WebApi/CmsBlazor.PublicSite.WebApi.csproj

COPY src/ src/

RUN dotnet publish src/CmsBlazor.PublicSite.WebApi/CmsBlazor.PublicSite.WebApi.csproj \
    -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Shared libraries the PuppeteerSharp-downloaded Chromium binary dynamically links against --
# NOT the browser itself (Ubuntu 24.04 only ships chromium as a snap-only stub package, so
# PuppeteerSharp's own BrowserFetcher downloads a real standalone Chromium build on first use
# instead; that binary still needs these system libs present to actually launch).
RUN apt-get update -qq && apt-get install -y -qq --no-install-recommends \
    ca-certificates fonts-liberation libasound2t64 libatk-bridge2.0-0 libatk1.0-0 \
    libc6 libcairo2 libcups2 libdbus-1-3 libexpat1 libfontconfig1 libgbm1 \
    libglib2.0-0t64 libgtk-3-0t64 libnspr4 libnss3 libpango-1.0-0 libpangocairo-1.0-0 \
    libstdc++6 libx11-6 libx11-xcb1 libxcb1 libxcomposite1 libxcursor1 libxdamage1 \
    libxext6 libxfixes3 libxi6 libxrandr2 libxrender1 libxss1 libxtst6 wget xdg-utils \
    && rm -rf /var/lib/apt/lists/*

# Development's FileStorage:StorageProvider is FileSystem (no real Azure creds needed for local
# dev), writing to the relative RootPath "CmsBlazorStorage" resolved against this WORKDIR. COPY
# below runs as root regardless of USER, so pre-create/chown before dropping to the non-root user
# below, or LocalFileSystemStorageService's Directory.CreateDirectory throws UnauthorizedAccessException.
RUN mkdir -p /app/CmsBlazorStorage && chown $APP_UID:$APP_UID /app/CmsBlazorStorage

USER $APP_UID

# Defaults this image to Production (appsettings.json only) when run standalone with no explicit
# override -- e.g. pushed to a registry and deployed outside this repo's docker-compose.yml.
# docker-compose.yml overrides this to Development for local dev, which layers
# appsettings.Development.json's overrides (FileSystem storage, mailpit SMTP, etc.) on top.
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CmsBlazor.PublicSite.WebApi.dll"]
