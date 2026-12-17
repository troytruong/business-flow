# syntax=docker/dockerfile:1
# Build context must be the repository root (needed for project references across src/*).
#
# One-shot migration job: builds a self-contained "dotnet ef migrations bundle" executable for
# each of the 3 databases and runs them all exactly once, then exits. This is the ONLY place
# migrations run -- BackOffice/PublicSite/Identity's own Dockerfiles do NOT run migrations
# themselves; docker-compose.yml gates their startup on this service completing successfully
# first (depends_on: migrate: condition: service_completed_successfully), so there is never more
# than one process migrating a given database at a time.
#
# Each migrate-* bundle embeds its own migrations + the EF Core SQL provider but still needs the
# .NET runtime already present in the final image below (it does) -- the final image never needs
# the SDK or the dotnet-ef tool itself.

FROM mcr.microsoft.com/dotnet/sdk:10.0.103 AS build
ARG TARGETARCH
WORKDIR /src

# Disable MSBuild node reuse -- a RUN step's container is torn down the moment it exits, so a
# worker node can never actually be reused here; left enabled it's just a background process
# that can stall a dotnet invocation (restore, or the build `dotnet ef migrations bundle` does
# internally) under the CPU/memory contention of docker-compose building every service
# concurrently (see CmsBlazor.BackOffice.WebApi/Dockerfile for the full story).
ENV MSBUILDDISABLENODEREUSE=1

COPY CmsBlazor.slnx Directory.Build.props ./
COPY src/CmsBlazor.Core/CmsBlazor.Core.csproj src/CmsBlazor.Core/
COPY src/CmsBlazor.Database.Cms/CmsBlazor.Database.Cms.csproj src/CmsBlazor.Database.Cms/
COPY src/CmsBlazor.Database.BackOfficeIdentity/CmsBlazor.Database.BackOfficeIdentity.csproj src/CmsBlazor.Database.BackOfficeIdentity/
COPY src/CmsBlazor.Database.ConsumerIdentity/CmsBlazor.Database.ConsumerIdentity.csproj src/CmsBlazor.Database.ConsumerIdentity/

RUN dotnet restore src/CmsBlazor.Database.Cms/CmsBlazor.Database.Cms.csproj && \
    dotnet restore src/CmsBlazor.Database.BackOfficeIdentity/CmsBlazor.Database.BackOfficeIdentity.csproj && \
    dotnet restore src/CmsBlazor.Database.ConsumerIdentity/CmsBlazor.Database.ConsumerIdentity.csproj

COPY src/ src/

RUN dotnet tool install --global dotnet-ef
ENV PATH="$PATH:/root/.dotnet/tools"

RUN RID=$(case "$TARGETARCH" in \
      amd64) echo linux-x64 ;; \
      arm64) echo linux-arm64 ;; \
      *) echo "Unsupported TARGETARCH: $TARGETARCH" >&2; exit 1 ;; \
    esac) && \
    mkdir -p /app/migrate && \
    dotnet ef migrations bundle --project src/CmsBlazor.Database.Cms --configuration Release -r "$RID" -o /app/migrate/migrate-cms --force && \
    dotnet ef migrations bundle --project src/CmsBlazor.Database.BackOfficeIdentity --configuration Release -r "$RID" -o /app/migrate/migrate-backoffice --force && \
    dotnet ef migrations bundle --project src/CmsBlazor.Database.ConsumerIdentity --configuration Release -r "$RID" -o /app/migrate/migrate-consumer --force

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Npgsql probes for libgssapi_krb5 to support GSSAPI/Kerberos auth; this base image doesn't ship
# it, so every connection attempt logs a "Cannot load library"/"cannot open shared object file"
# message to stderr. Harmless (password auth doesn't need it -- see docker-compose.yml's
# connection strings), but noisy enough in a migration job's output to look like a real failure,
# so install it rather than just tolerate the noise.
RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/migrate/ /app/migrate/
COPY docker/migrate/run-migrations.sh .
RUN chmod +x /app/run-migrations.sh /app/migrate/migrate-cms /app/migrate/migrate-backoffice /app/migrate/migrate-consumer

USER $APP_UID

ENTRYPOINT ["/app/run-migrations.sh"]
