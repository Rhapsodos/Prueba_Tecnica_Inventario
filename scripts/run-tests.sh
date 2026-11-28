#!/usr/bin/env bash
# Runs every database/tests/*.sql against the running compose stack (docker compose up).
# Uses sqlcmd inside the db container; reads MSSQL_SA_PASSWORD from .env.
set -euo pipefail
export MSYS_NO_PATHCONV=1  # Git Bash on Windows: keep container paths as-is

cd "$(dirname "$0")/.."
if [[ -f .env ]]; then
  set -a; source .env; set +a
fi
: "${MSSQL_SA_PASSWORD:?Set MSSQL_SA_PASSWORD in .env}"

failed=0
for file in database/tests/*.sql; do
  [[ -e "$file" ]] || continue
  name="$(basename "$file")"
  if docker compose exec -T db /opt/mssql-tools18/bin/sqlcmd \
      -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -I -i "/database/tests/$name" >/dev/null; then
    echo "PASS $name"
  else
    echo "FAIL $name"
    failed=1
  fi
done
exit "$failed"
