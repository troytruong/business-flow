# syntax=docker/dockerfile:1
# Build context must be the repository root. Unlike the three WebApi Dockerfiles, this project
# has no ProjectReferences (it talks to PublicSite.WebApi/Identity.WebApi purely over HTTP).
#
# Deliberately NOT using the classic "copy csproj, restore, copy full source, publish
# --no-restore" layer-caching split here: for a Blazor Web App project, `dotnet restore` computes
# the static web assets manifest from whatever's on disk at restore time, and caches it. Restoring
# with only the .csproj present (no wwwroot yet) bakes a manifest that's missing the framework-
# provided _framework/blazor.web.js entry; publish --no-restore then trusts that stale cached
# manifest instead of regenerating it, so the file silently never makes it into the image even
# though the full source is copied in before publish runs -- no interactive event (click, input,
# etc.) can ever reach the server without it, with no server-side error to point at the cause.
# Copying full source before a single `dotnet publish` (implicit restore) avoids this.

FROM mcr.microsoft.com/dotnet/sdk:10.0.103 AS build
WORKDIR /src

# Disable MSBuild node reuse -- a RUN step's container is torn down the moment it exits, so a
# worker node can never actually be reused here; left enabled it's just a background process
# that can stall a dotnet invocation under the CPU/memory contention of docker-compose building
# every service concurrently (see CmsBlazor.BackOffice.WebApi/Dockerfile for the full story).
ENV MSBUILDDISABLENODEREUSE=1

COPY CmsBlazor.slnx Directory.Build.props ./
COPY src/CmsBlazor.PublicSite.WebUI/ src/CmsBlazor.PublicSite.WebUI/

RUN dotnet publish src/CmsBlazor.PublicSite.WebUI/CmsBlazor.PublicSite.WebUI.csproj \
    -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
USER $APP_UID

# Defaults this image to Production (appsettings.json only) when run standalone with no explicit
# override -- e.g. pushed to a registry and deployed outside this repo's docker-compose.yml.
# docker-compose.yml overrides this to Development for local dev.
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CmsBlazor.PublicSite.WebUI.dll"]
