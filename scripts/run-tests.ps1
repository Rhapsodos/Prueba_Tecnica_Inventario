# Runs every database/tests/*.sql against the running compose stack (docker compose up).
# Uses sqlcmd inside the db container; reads MSSQL_SA_PASSWORD from .env.
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')

if (Test-Path .env) {
    foreach ($line in Get-Content .env) {
        if ($line -match '^\s*([A-Za-z_][A-Za-z0-9_]*)\s*=\s*(.*)$') {
            [Environment]::SetEnvironmentVariable($Matches[1], $Matches[2])
        }
    }
}
if (-not $env:MSSQL_SA_PASSWORD) { throw 'Set MSSQL_SA_PASSWORD in .env' }

$failed = $false
foreach ($file in Get-ChildItem database/tests -Filter *.sql | Sort-Object Name) {
    docker compose exec -T db /opt/mssql-tools18/bin/sqlcmd `
        -S localhost -U sa -P $env:MSSQL_SA_PASSWORD -C -b -I -i "/database/tests/$($file.Name)" | Out-Null
    if ($LASTEXITCODE -eq 0) { Write-Host "PASS $($file.Name)" }
    else { Write-Host "FAIL $($file.Name)"; $failed = $true }
}
if ($failed) { exit 1 }
