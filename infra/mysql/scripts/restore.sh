#!/usr/bin/env bash
# Restores a dump produced by the backup container.
# Usage: scripts/restore.sh <backup.sql.gz> [target_database] [--yes]
# Without target_database the dump restores into the database name it was taken from
# (the dump contains CREATE DATABASE / USE). Passing another name restores into a scratch
# copy, which is the safe way to test a backup.
set -euo pipefail

FILE="${1:?usage: restore.sh <backup.sql.gz> [target_database] [--yes]}"
TARGET="${2:-}"
YES="${3:-}"
CONTAINER="${MYSQL_CONTAINER:-mysql-prod}"

[[ -f "$FILE" ]] || { echo "No such file: $FILE"; exit 1; }
gzip -t "$FILE"   || { echo "Corrupt archive: $FILE"; exit 1; }

if [[ -n "$TARGET" ]]; then
  [[ "$TARGET" =~ ^[A-Za-z0-9_]{1,64}$ ]] || { echo "Invalid database name"; exit 1; }
  echo "Restoring $FILE into NEW database '$TARGET'"
else
  echo "Restoring $FILE into the ORIGINAL database. Existing tables of the same name are replaced."
fi

if [[ "$YES" != "--yes" && "$TARGET" == "" ]]; then
  read -r -p "Type 'restore' to continue: " answer
  [[ "$answer" == "restore" ]] || { echo "Aborted."; exit 1; }
fi

MYSQL='MYSQL_PWD="$(cat /run/secrets/mysql_root_password)" mysql -uroot'

if [[ -n "$TARGET" ]]; then
  docker exec -i "$CONTAINER" sh -c "$MYSQL -e 'CREATE DATABASE \`$TARGET\` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci'"
  # Drop the CREATE DATABASE / USE statements so the data lands in the scratch database.
  gunzip -c "$FILE" | grep -Ev '^(CREATE DATABASE|USE `)' | docker exec -i "$CONTAINER" sh -c "$MYSQL $TARGET"
else
  gunzip -c "$FILE" | docker exec -i "$CONTAINER" sh -c "$MYSQL"
fi
echo "Done."
