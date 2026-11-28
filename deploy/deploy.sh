#!/usr/bin/env bash
# Deploys one release to one stack on the VPS. The release workflow copies this script, docker-compose.prod.yml
# and docker-compose.vps.yml into /opt/debateleague/<stack>/ and runs:
#
#   ./deploy.sh <staging|production> <tag> [image-prefix]
#
# It pulls the images for <tag>, runs the migration job and starts the API and web containers (the
# compose file orders them), then waits for the web container to report healthy. The previous tag is kept
# in .previous-tag so a rollback is "./deploy.sh <stack> $(cat .previous-tag) <prefix>".
# Rolling back does NOT undo database migrations: see docs/DEPLOYMENT.md.
set -euo pipefail

stack="${1:?usage: deploy.sh <staging|production> <tag> [image-prefix]}"
tag="${2:?usage: deploy.sh <staging|production> <tag> [image-prefix]}"
prefix="${3:-}"
case "$stack" in staging | production) ;; *) echo "stack must be staging or production" >&2; exit 2 ;; esac

root="${DEPLOY_ROOT:-/opt/debateleague}"
cd "$root/$stack"
[ -f .env ] || { echo "missing $root/$stack/.env (copy .env.example and fill it in)" >&2; exit 1; }

export TAG="$tag" IMAGE_PREFIX="$prefix" EDGE_ALIAS="$stack-web"
project="debateleague-$stack"
compose=(docker compose -p "$project" -f docker-compose.prod.yml -f docker-compose.vps.yml --env-file .env)

previous="$(cat .deployed-tag 2>/dev/null || true)"

# Back up first when a database is already running, so a bad migration can be undone from a dump.
if [ -n "$("${compose[@]}" ps -q db 2>/dev/null || true)" ]; then
  echo "== backing up $stack before the deploy"
  DEPLOY_ROOT="$root" ./backup.sh "$stack"
fi

if [ "${SKIP_PULL:-0}" = "1" ]; then
  echo "== SKIP_PULL=1: using images already on this host (local rehearsal only)"
else
  echo "== pulling $tag"
  "${compose[@]}" pull
fi

echo "== starting $stack ($tag)"
"${compose[@]}" up -d --no-build --remove-orphans

echo "== waiting for the web container to become healthy"
web="$("${compose[@]}" ps -q web)"
for _ in $(seq 1 60); do
  status="$(docker inspect -f '{{.State.Health.Status}}' "$web" 2>/dev/null || echo starting)"
  if [ "$status" = "healthy" ]; then
    [ -n "$previous" ] && [ "$previous" != "$tag" ] && echo "$previous" > .previous-tag
    echo "$tag" > .deployed-tag
    echo "== $stack is running $tag"
    exit 0
  fi
  sleep 2
done

echo "== $stack did not become healthy; recent logs:" >&2
"${compose[@]}" logs --tail 60 api web migrate >&2 || true
exit 1
