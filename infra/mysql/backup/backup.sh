#!/bin/bash
# Dumps every database visible to the `backup` user into /backups/<db>/<db>-<timestamp>.sql.gz,
# verifies the archive, then prunes files older than BACKUP_RETENTION_DAYS.
set -uo pipefail

: "${MYSQL_HOST:=mysql}"
: "${BACKUP_INTERVAL_HOURS:=24}"
: "${BACKUP_RETENTION_DAYS:=7}"
: "${BACKUP_RUN_ONCE:=0}"

# Read the password from the Docker secret; MYSQL_PWD keeps it out of the process list.
MYSQL_PWD="$(cat /run/secrets/mysql_backup_password)"
export MYSQL_PWD
MYSQL_OPTS=(-h "$MYSQL_HOST" -ubackup --ssl-mode=REQUIRED)

log() { echo "[$(date '+%F %T')] $*"; }

backup_once() {
  local all_dbs dbs db ts dir tmp out failed=0
  ts="$(date +%Y%m%d-%H%M%S)"

  # Keep the mysql exit status separate: grep exits 1 when nothing matches, which is not an error.
  all_dbs="$(mysql "${MYSQL_OPTS[@]}" -N -e 'SHOW DATABASES' 2>/tmp/list.err)" || {
    log "ERROR: cannot list databases: $(tr '\n' ' ' < /tmp/list.err)"; return 1; }
  dbs="$(echo "$all_dbs" | grep -Ev '^(information_schema|performance_schema|mysql|sys)$' || true)"

  if [[ -z "$dbs" ]]; then
    log "No databases granted to the backup user yet; nothing to do."
    return 0
  fi

  for db in $dbs; do
    dir="/backups/$db"; mkdir -p "$dir"
    tmp="$dir/.$db-$ts.sql.gz.partial"; out="$dir/$db-$ts.sql.gz"
    if mysqldump "${MYSQL_OPTS[@]}" \
         --single-transaction --routines --triggers --events \
         --no-tablespaces --set-gtid-purged=OFF --hex-blob \
         --default-character-set=utf8mb4 --databases "$db" 2>/tmp/dump.err | gzip -9 > "$tmp" \
       && [[ "${PIPESTATUS[0]}" -eq 0 ]] && gzip -t "$tmp"; then
      mv "$tmp" "$out"
      log "OK   $db -> $out ($(du -h "$out" | cut -f1))"
    else
      rm -f "$tmp"; failed=1
      log "FAIL $db: $(tr '\n' ' ' < /tmp/dump.err)"
    fi
    find "$dir" -name "$db-*.sql.gz" -type f -mtime +"$BACKUP_RETENTION_DAYS" -print -delete \
      | sed 's/^/pruned /'
  done
  return "$failed"
}

while true; do
  backup_once; rc=$?
  [[ "$BACKUP_RUN_ONCE" == "1" ]] && exit "$rc"
  log "Sleeping ${BACKUP_INTERVAL_HOURS}h"
  sleep "$((BACKUP_INTERVAL_HOURS * 3600))"
done
