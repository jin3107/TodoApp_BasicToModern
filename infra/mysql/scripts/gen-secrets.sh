#!/usr/bin/env bash
# Creates random passwords in ./secrets (never overwrites existing files).
set -euo pipefail
cd "$(dirname "$0")/.."

# The directory is private to the host user (700). The files themselves must be readable
# (644) because the init script and the backup job run as non-root users inside the
# containers and see the bind-mounted file with the host's permissions.
chmod 700 secrets
for name in mysql_root_password mysql_backup_password; do
  file="secrets/$name.txt"
  if [[ -e "$file" ]]; then
    echo "keep   $file (already exists)"
  else
    # 32 chars, alphanumeric only: safe to embed in SQL and connection strings.
    openssl rand -base64 48 | tr -dc 'A-Za-z0-9' | head -c 32 > "$file"
    chmod 644 "$file"
    echo "create $file"
  fi
done
echo "Store a copy of secrets/mysql_root_password.txt in your password manager; it is not recoverable."
