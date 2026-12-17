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
COPY src/CmsBlazor.Database.BackOfficeIdentity/CmsBlazor.Database.BackOfficeIdentity.csproj src/CmsBlazor.Database.BackOfficeIdentity/
COPY src/CmsBlazor.Database.ConsumerIdentity/CmsBlazor.Database.ConsumerIdentity.csproj src/CmsBlazor.Database.ConsumerIdentity/
COPY src/CmsBlazor.Security/CmsBlazor.Security.csproj src/CmsBlazor.Security/
COPY src/CmsBlazor.BackOffice.Security/CmsBlazor.BackOffice.Security.csproj src/CmsBlazor.BackOffice.Security/
COPY src/CmsBlazor.Integration.Smtp/CmsBlazor.Integration.Smtp.csproj src/CmsBlazor.Integration.Smtp/
COPY src/CmsBlazor.PublicSite.Security/CmsBlazor.PublicSite.Security.csproj src/CmsBlazor.PublicSite.Security/
COPY src/CmsBlazor.Identity.WebApi/CmsBlazor.Identity.WebApi.csproj src/CmsBlazor.Identity.WebApi/

RUN dotnet restore src/CmsBlazor.Identity.WebApi/CmsBlazor.Identity.WebApi.csproj

COPY src/ src/

RUN dotnet publish src/CmsBlazor.Identity.WebApi/CmsBlazor.Identity.WebApi.csproj \
    -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
USER $APP_UID

# Defaults this image to Production (appsettings.json only) when run standalone with no explicit
# override -- e.g. pushed to a registry and deployed outside this repo's docker-compose.yml.
# docker-compose.yml overrides this to Development for local dev, which layers
# appsettings.Development.json's overrides (mailpit SMTP, looser rate limiting, etc.) on top.
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CmsBlazor.Identity.WebApi.dll"]
