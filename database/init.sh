#!/usr/bin/env bash
# Runs by the compose `init` service once `db` is healthy: every database/scripts/*.sql in name
# order, with sqlcmd. Scripts are idempotent, so running it again is safe. Stops at the first error.
set -euo pipefail

SQLCMD=/opt/mssql-tools18/bin/sqlcmd
: "${MSSQL_SA_PASSWORD:?MSSQL_SA_PASSWORD is not set}"
: "${APP_DB_PASSWORD:?APP_DB_PASSWORD is not set}"

export LC_ALL=C  # glob sorted by byte order, same as the C# runner (ordinal)
shopt -s nullglob

for f in /database/scripts/*.sql; do
  "$SQLCMD" -S db -U sa -P "$MSSQL_SA_PASSWORD" -C -b -I -i "$f" -v APP_DB_PASSWORD="$APP_DB_PASSWORD"
  echo "OK $(basename "$f")"
done

echo "InventarioDB lista."
