#!/usr/bin/env bash
# Creates one database + one least-privilege user for a project, and lets the backup user read it.
# Usage: scripts/create-app-db.sh <database> <user>
# The generated password is printed ONCE; put it in the project's .env / secret store.
set -euo pipefail

DB="${1:?usage: create-app-db.sh <database> <user>}"
APP_USER="${2:?usage: create-app-db.sh <database> <user>}"
CONTAINER="${MYSQL_CONTAINER:-mysql-prod}"

[[ "$DB" =~ ^[A-Za-z0-9_]{1,64}$ ]]       || { echo "Invalid database name (use A-Z a-z 0-9 _)"; exit 1; }
[[ "$APP_USER" =~ ^[A-Za-z0-9_]{1,32}$ ]] || { echo "Invalid user name (use A-Z a-z 0-9 _, max 32)"; exit 1; }

PASSWORD="$(openssl rand -base64 48 | tr -dc 'A-Za-z0-9' | head -c 24)"

# The SQL goes over stdin so the password never appears in a process list or shell history.
docker exec -i "$CONTAINER" sh -c 'MYSQL_PWD="$(cat /run/secrets/mysql_root_password)" mysql -uroot' <<SQL
CREATE DATABASE \`${DB}\` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;

-- REQUIRE SSL + connection cap: a leaked app password cannot be used in clear text or to exhaust the server.
CREATE USER '${APP_USER}'@'%' IDENTIFIED BY '${PASSWORD}' REQUIRE SSL WITH MAX_USER_CONNECTIONS 50;

-- DML + DDL on this database only (DDL is needed for EF Core / Flyway migrations).
-- No GRANT OPTION, FILE, PROCESS, SUPER, and nothing on other databases.
GRANT SELECT, INSERT, UPDATE, DELETE, CREATE, ALTER, DROP, INDEX, REFERENCES,
      CREATE TEMPORARY TABLES, LOCK TABLES
  ON \`${DB}\`.* TO '${APP_USER}'@'%';

-- Read-only access for the backup user, scoped to this database.
GRANT SELECT, SHOW VIEW, TRIGGER, EVENT, EXECUTE, LOCK TABLES
  ON \`${DB}\`.* TO 'backup'@'%';
SQL

cat <<EOF

Database : ${DB}
User     : ${APP_USER}
Password : ${PASSWORD}
Host     : mysql (inside the mysql-net network) or 127.0.0.1:${MYSQL_PORT:-3307} (through an SSH tunnel)
Connection string: Server=mysql;Port=3306;Database=${DB};User=${APP_USER};Password=${PASSWORD};SslMode=Required;
EOF
