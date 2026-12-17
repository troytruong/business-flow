#!/usr/bin/env bash
# Deploys this build's images to CmsBlazor's EXISTING Azure Container Apps -- one per project -- and
# its existing migration Container Apps Job. azure-pipelines.yml runs one phase per step, in order:
#
#   check    every app and the job exist and can pull from the registry, before anything changes
#   migrate  the job onto this build's migrate image, started once, waited on until it succeeds
#   apps     each app onto its own image -- APIs first, then the WebUIs -- waiting for each new
#            revision to run before the next app moves
#
# Only images change. Each app's settings, secrets, ingress, scale and registry login stay exactly
# as they're configured on the app in Azure. Values come from the environment, mapped in by
# pipelines/deploy-container-apps.yml.
set -euo pipefail

phase="${1:?usage: deploy-container-apps.sh check|migrate|apps}"

error() { echo "##vso[task.logissue type=error]$*"; }

# An Azure DevOps variable that isn't set reaches a step as the literal text "$(Name)".
require() {
  local name value
  for name in "$@"; do
    value="${!name:-}"
    if [[ -z "$value" || "$value" == '$('* ]]; then
      error "$name is empty -- set it in azure-pipelines.yml's variables."
      exit 1
    fi
  done
}

require RESOURCE_GROUP CONTAINER_REGISTRY IMAGE_REPOSITORY IMAGE_TAG \
  IDENTITY_API_APP BACKOFFICE_API_APP PUBLICSITE_API_APP BACKOFFICE_WEBUI_APP PUBLICSITE_WEBUI_APP \
  MIGRATION_JOB

az config set extension.use_dynamic_install=yes_without_prompt --only-show-errors >/dev/null
az extension add --name containerapp --upgrade --only-show-errors

image() { echo "${CONTAINER_REGISTRY}/${IMAGE_REPOSITORY}/$1:${IMAGE_TAG}"; }

# <image service>:<container app>, in rollout order -- the APIs before the WebUIs that call them.
APPS=(
  "identity-api:${IDENTITY_API_APP}"
  "backoffice-api:${BACKOFFICE_API_APP}"
  "publicsite-api:${PUBLICSITE_API_APP}"
  "backoffice-webui:${BACKOFFICE_WEBUI_APP}"
  "publicsite-webui:${PUBLICSITE_WEBUI_APP}"
)

# The name of the one container to put the new image in -- an app or job with sidecars would need
# telling which, so that is refused rather than guessed.
container_of() {
  local kind="$1" name="$2" names
  names="$(az containerapp ${kind} show --name "$name" --resource-group "$RESOURCE_GROUP" \
    --query "properties.template.containers[].name" --output tsv)"
  if [[ "$(grep -c . <<<"$names")" != 1 ]]; then
    error "'$name' has $(grep -c . <<<"$names") containers -- this deploy updates single-container apps only."
    exit 1
  fi
  echo "$names"
}

check() {
  local failed=0 entry service app registries
  for entry in "${APPS[@]}" "migrate:${MIGRATION_JOB}"; do
    service="${entry%%:*}"
    app="${entry#*:}"
    local kind=''
    [[ "$service" == migrate ]] && kind=job
    if ! registries="$(az containerapp ${kind} show --name "$app" --resource-group "$RESOURCE_GROUP" \
        --query "properties.configuration.registries[].server" --output tsv 2>/dev/null)"; then
      error "Container app${kind:+ job} '$app' (for $service) was not found in resource group $RESOURCE_GROUP."
      failed=1
      continue
    fi
    if ! grep -qix "$CONTAINER_REGISTRY" <<<"$registries"; then
      error "'$app' has no registry login for $CONTAINER_REGISTRY, so it can't pull $(image "$service") -- add one (az containerapp${kind:+ $kind} registry set)."
      failed=1
      continue
    fi
    container_of "$kind" "$app" >/dev/null
    echo "ok  $app  <- $(image "$service")"
  done
  [[ "$failed" == 0 ]] || exit 1
}

migrate() {
  local container execution status=''
  container="$(container_of job "$MIGRATION_JOB")"
  az containerapp job update --name "$MIGRATION_JOB" --resource-group "$RESOURCE_GROUP" \
    --container-name "$container" --image "$(image migrate)" --only-show-errors --output none
  execution="$(az containerapp job start --name "$MIGRATION_JOB" --resource-group "$RESOURCE_GROUP" \
    --query name --output tsv)"
  echo "Started $MIGRATION_JOB execution $execution on $(image migrate)"
  # Up to 30 minutes.
  for _ in $(seq 1 90); do
    status="$(az containerapp job execution show --name "$MIGRATION_JOB" --resource-group "$RESOURCE_GROUP" \
      --job-execution-name "$execution" --query properties.status --output tsv)"
    case "$status" in
      Succeeded)
        echo "Migrations applied."
        return 0
        ;;
      Failed|Stopped|Degraded)
        error "Migration job execution $execution ended $status -- no app was updated."
        az containerapp job logs show --name "$MIGRATION_JOB" --resource-group "$RESOURCE_GROUP" \
          --execution "$execution" --container "$container" --only-show-errors 2>/dev/null || true
        exit 1
        ;;
    esac
    sleep 20
  done
  error "Migration job execution $execution was still '$status' after 30 minutes -- no app was updated."
  exit 1
}

# Waits for the app's newest revision to run. Single revision mode keeps the previous revision
# serving until then, so a revision that never starts fails the deploy without taking the app down.
wait_for_revision() {
  local app="$1" revision state='' health=''
  revision="$(az containerapp show --name "$app" --resource-group "$RESOURCE_GROUP" \
    --query properties.latestRevisionName --output tsv)"
  # Up to 10 minutes.
  for _ in $(seq 1 60); do
    read -r state health < <(az containerapp revision show --name "$app" --resource-group "$RESOURCE_GROUP" \
      --revision "$revision" --query "[properties.runningState, properties.healthState]" --output tsv)
    case "$state" in
      Running|RunningAtMaxScale)
        if [[ "$health" != Unhealthy ]]; then
          echo "$app: revision $revision $state ($health)"
          return 0
        fi
        ;;
      Failed|ActivationFailed|Degraded|Stopped)
        error "$app: revision $revision is $state -- the previous revision keeps serving."
        exit 1
        ;;
    esac
    sleep 10
  done
  error "$app: revision $revision still '$state'/'$health' after 10 minutes."
  exit 1
}

apps() {
  local entry service app container
  for entry in "${APPS[@]}"; do
    service="${entry%%:*}"
    app="${entry#*:}"
    container="$(container_of '' "$app")"
    echo "Updating $app ($container) to $(image "$service")"
    az containerapp update --name "$app" --resource-group "$RESOURCE_GROUP" \
      --container-name "$container" --image "$(image "$service")" --only-show-errors --output none
    wait_for_revision "$app"
  done
}

case "$phase" in
  check) check ;;
  migrate) migrate ;;
  apps) apps ;;
  *)
    echo "Unknown phase '$phase' -- check, migrate or apps." >&2
    exit 2
    ;;
esac
