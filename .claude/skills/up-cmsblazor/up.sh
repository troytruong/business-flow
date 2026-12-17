#!/usr/bin/env bash
# Driver for the up-cmsblazor skill: rebuilds and (re)starts every service in
# CmsBlazor's Docker Compose dev stack in place, then clears Docker's local
# build-record history. See SKILL.md for what each step does and its gotchas
# (this restarts every running container, including anything you have open in
# a browser tab -- and don't run the E2E test suite right after this, see
# run-cmsblazor's SKILL.md).
#
# Usage:
#   .claude/skills/up-cmsblazor/up.sh
#
# Run from anywhere -- it cds to the repo root itself.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

echo "==> docker compose up -d --build"
docker compose up -d --build

# Housekeeping only -- clears BuildKit's local build-record history (docker buildx
# history ls/rm), not image layer cache, so this has zero effect on the images or
# containers just brought up. Non-fatal: an older Docker/buildx without the
# `history` subcommand, or nothing to clear, must not fail the whole run.
echo "==> docker buildx history rm --all"
docker buildx history rm --all 2>/dev/null || true

echo "==> done"
