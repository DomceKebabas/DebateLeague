#!/usr/bin/env bash
# Dumps one stack's database to /opt/debateleague/backups and prunes old dumps.
#
#   ./backup.sh <staging|production>        # from any directory
#
# Schedule it (see docs/DEPLOYMENT.md), for example daily at 03:30 for production:
#   30 3 * * * /opt/debateleague/production/backup.sh production >> /var/log/debateleague-backup.log 2>&1
#
# The dump is PostgreSQL's custom format (pg_dump -Fc): compressed, and restorable with restore.sh.
# KEEP (default 14) is how many dumps per stack are kept. Copy the backups off the host too: a backup on
# the same disk does not survive losing the VPS.
set -euo pipefail

stack="${1:?usage: backup.sh <staging|production>}"
root="${DEPLOY_ROOT:-/opt/debateleague}"
keep="${KEEP:-14}"
backups="$root/backups"
mkdir -p "$backups"

# Find the container by its compose labels, so this script does not need the compose files or .env.
db="$(docker ps -q --filter "label=com.docker.compose.project=debateleague-$stack" --filter "label=com.docker.compose.service=db")"
[ -n "$db" ] || { echo "the $stack database container is not running" >&2; exit 1; }

file="$backups/$stack-$(date -u +%Y%m%dT%H%M%SZ).dump"
docker exec "$db" pg_dump -U debateleague -d debateleague --format=custom > "$file.partial"
mv "$file.partial" "$file"
echo "backup written: $file ($(du -h "$file" | cut -f1))"

# Prune: keep the newest $keep dumps of this stack.
ls -1t "$backups/$stack"-*.dump 2>/dev/null | tail -n +"$((keep + 1))" | xargs -r rm -v
