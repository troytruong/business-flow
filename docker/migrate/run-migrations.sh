#!/bin/sh
# One-shot job: applies pending EF Core migrations for all 3 databases exactly once, then exits.
# This is the ONLY place migrations run -- the 3 API containers (BackOffice/PublicSite/Identity)
# no longer migrate themselves, and docker-compose.yml gates their startup on this service exiting
# 0 (depends_on: migrate: condition: service_completed_successfully). Since there is exactly one
# writer, there is no concurrent-migration race to retry against: any failure here is real and
# should fail loudly, stopping the API services from ever starting rather than being masked by a
# retry loop.
set -e

/app/migrate/migrate-cms --connection "$ConnectionStrings__PostgresConnection"
/app/migrate/migrate-backoffice --connection "$ConnectionStrings__BackOfficeIdentityConnection"
/app/migrate/migrate-consumer --connection "$ConnectionStrings__ConsumerIdentityConnection"
