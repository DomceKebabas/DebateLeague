#!/usr/bin/env bash
# Restores a dump made by backup.sh. By default it only REHEARSES: it restores into a scratch database,
# prints row counts to prove the dump is usable and drops the scratch database. The live database is
# untouched.
#
#   ./restore.sh <staging|production> <dump-file>             # rehearsal (safe, do this regularly)
#   ./restore.sh <staging|production> <dump-file> --live      # replace the live database
#
# --live stops the API, drops and recreates the database from the dump, then starts the API again. Take a
# fresh backup first if the current data matters at all.
set -euo pipefail

stack="${1:?usage: restore.sh <staging|production> <dump-file> [--live]}"
dump="${2:?usage: restore.sh <staging|production> <dump-file> [--live]}"
mode="${3:-rehearse}"
[ -f "$dump" ] || { echo "no such file: $dump" >&2; exit 1; }

# Containers are found by their compose labels, so this script does not need the compose files or .env.
find_container() {
  docker ps -q --filter "label=com.docker.compose.project=debateleague-$stack" --filter "label=com.docker.compose.service=$1"
}
db="$(find_container db)"
[ -n "$db" ] || { echo "the $stack database container is not running" >&2; exit 1; }
psql_admin() { docker exec -i "$db" psql -U debateleague -d postgres -v ON_ERROR_STOP=1 "$@"; }

if [ "$mode" = "--live" ]; then
  api="$(find_container api)"
  [ -n "$api" ] || { echo "the $stack API container is not running" >&2; exit 1; }
  echo "== stopping the API"
  docker stop "$api" >/dev/null
  psql_admin -c "DROP DATABASE IF EXISTS debateleague WITH (FORCE)" -c "CREATE DATABASE debateleague OWNER debateleague"
  docker exec -i "$db" pg_restore -U debateleague -d debateleague --no-owner < "$dump"
  echo "== starting the API"
  docker start "$api" >/dev/null
  echo "== restored $dump into the live $stack database"
  exit 0
fi

scratch="restore_test_$$"
trap 'psql_admin -c "DROP DATABASE IF EXISTS $scratch WITH (FORCE)" >/dev/null' EXIT
psql_admin -c "CREATE DATABASE $scratch OWNER debateleague" >/dev/null
docker exec -i "$db" pg_restore -U debateleague -d "$scratch" --no-owner < "$dump"
echo "== restored into scratch database $scratch; row counts:"
docker exec -i "$db" psql -U debateleague -d "$scratch" -At -c \
  "select 'Users', count(*) from \"Users\" union all select 'Groups', count(*) from \"Groups\" union all select 'DebateRounds', count(*) from \"DebateRounds\" union all select 'Arguments', count(*) from \"Arguments\" union all select 'AIResults', count(*) from \"AIResults\"" \
  | sed 's/|/: /'
echo "== rehearsal ok (scratch database dropped)"
