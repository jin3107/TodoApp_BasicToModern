#!/bin/bash
# Runs once, on first start with an empty data volume (official image entrypoint).
# - removes the anonymous/test leftovers (none in 8.0, but keeps the check explicit)
# - enforces a password policy through the validate_password component
# - creates the backup user WITHOUT any privileges; scripts/create-app-db.sh grants it
#   read-only access per database, so it never gets a global SELECT.
set -euo pipefail

BACKUP_PASSWORD="$(cat /run/secrets/mysql_backup_password)"

MYSQL_PWD="${MYSQL_ROOT_PASSWORD}" mysql -uroot <<SQL
INSTALL COMPONENT 'file://component_validate_password';
SET PERSIST validate_password.length = 14;
SET PERSIST validate_password.policy = LOW;

DELETE FROM mysql.user WHERE User = '';
DROP DATABASE IF EXISTS test;

CREATE USER 'backup'@'%' IDENTIFIED BY '${BACKUP_PASSWORD}' REQUIRE SSL WITH MAX_USER_CONNECTIONS 2;
SQL
