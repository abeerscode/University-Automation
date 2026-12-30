#!/bin/bash
# Puts a file of tools/backup-database.sh into the local SQL Server. It REPLACES the main database of this computer.
# Usage: bash tools/restore-database.sh <file>     (stop the site before)
set -euo pipefail
export MSYS_NO_PATHCONV=1 # Git Bash on Windows
FILE="${1:?Give the backup file, for example: bash tools/restore-database.sh ~/Desktop/UniversityAutomationDb.bak}"
INSIDE=/var/opt/mssql/data/uas_transfer.bak
[ -s "$FILE" ] || { echo "The file $FILE is missing or empty."; exit 1; }

read -r -p "This replaces UniversityAutomationDb on this computer. Type yes to go on: " answer
[ "$answer" = "yes" ] || { echo "Nothing was changed."; exit 1; }
docker exec -i -u 0 uas-sqlserver bash -c "cat > $INSIDE && chmod 644 $INSIDE" < "$FILE"
docker exec uas-sqlserver bash -c '/opt/mssql-tools18/bin/sqlcmd -b -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -Q "IF DB_ID('"'UniversityAutomationDb'"') IS NOT NULL ALTER DATABASE UniversityAutomationDb SET SINGLE_USER WITH ROLLBACK IMMEDIATE; RESTORE DATABASE UniversityAutomationDb FROM DISK='"'$INSIDE'"' WITH REPLACE, CHECKSUM; ALTER DATABASE UniversityAutomationDb SET MULTI_USER"'
docker exec -u 0 uas-sqlserver rm -f "$INSIDE"
echo "The database is ready."
