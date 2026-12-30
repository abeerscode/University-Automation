#!/bin/bash
# Saves the local main database to one file, to take it to another computer.
# Usage: bash tools/backup-database.sh [file]     (default: ~/Desktop/UniversityAutomationDb.bak)
set -euo pipefail
export MSYS_NO_PATHCONV=1 # Git Bash on Windows
FILE="${1:-$HOME/Desktop/UniversityAutomationDb.bak}"
INSIDE=/var/opt/mssql/data/uas_transfer.bak

docker exec uas-sqlserver bash -c '/opt/mssql-tools18/bin/sqlcmd -b -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -Q "BACKUP DATABASE UniversityAutomationDb TO DISK='"'$INSIDE'"' WITH INIT, COPY_ONLY, COMPRESSION, CHECKSUM; RESTORE VERIFYONLY FROM DISK='"'$INSIDE'"' WITH CHECKSUM"'
docker exec uas-sqlserver cat "$INSIDE" > "$FILE"
docker exec uas-sqlserver rm -f "$INSIDE"
ls -lh "$FILE"
