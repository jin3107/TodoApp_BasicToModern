# Production-like MySQL 8.0 stack

A standalone Docker Compose stack for running MySQL the way a real deployment would:
TLS-only connections, per-project least-privilege users, a hardened container, tuned
InnoDB settings, binary log, slow-query log and automated, verified backups.

It is independent of the TodoApp code: other projects join the `mysql-net` network and
reach the server as host `mysql`.

## Quick start

```bash
cd infra/mysql
./scripts/gen-secrets.sh          # random root + backup passwords in ./secrets (git-ignored)
cp .env.example .env              # pin MYSQL_VERSION to the customer's version
docker compose up -d
docker compose ps                 # mysql should become "healthy"

./scripts/create-app-db.sh qltgd qltgd_app   # prints the generated password ONCE
```

Windows without Git Bash: run the scripts inside WSL, or create the two password files
manually (`secrets/mysql_root_password.txt`, `secrets/mysql_backup_password.txt`, 24+ random
alphanumeric characters, no trailing newline needed).

Connect an app from another compose project:

```yaml
services:
  api:
    networks: [default, mysql-net]
    environment:
      ConnectionStrings__DefaultConnection: Server=mysql;Port=3306;Database=qltgd;User=qltgd_app;Password=${DB_PASSWORD};SslMode=Required;
networks:
  mysql-net:
    external: true
```

## What is configured, and why

| Area | Setting | Why |
|---|---|---|
| Network | Port published on `127.0.0.1` only | MySQL on a public IP is scanned and brute-forced within minutes |
| Network | `mysqlx=OFF`, `skip-name-resolve` | Removes the unused X Protocol port and DNS-based auth |
| Auth | `root` only as `root@localhost` (`MYSQL_ROOT_HOST=localhost`) | The official image otherwise also creates `root@'%'` |
| Auth | `require_secure_transport=ON`, users `REQUIRE SSL`, TLS 1.2/1.3 | Passwords and data never travel in clear text |
| Auth | `validate_password` (length 14) | Weak passwords are rejected at `CREATE USER` |
| Auth | One user per project, privileges on its own database only, `MAX_USER_CONNECTIONS 50` | A leaked app credential cannot touch other projects or exhaust the server |
| Files | `local-infile=0`, `secure-file-priv=NULL` | No file read/write through SQL |
| Container | `read_only`, `cap_drop: ALL` (+5 needed by the entrypoint), `no-new-privileges`, `pids_limit`, memory/CPU limits | Limits the damage of a container escape or runaway query |
| Secrets | Passwords in Docker secrets files, not in `.env` or compose | They do not show up in `docker inspect` or git |
| Durability | `innodb_flush_log_at_trx_commit=1`, `sync_binlog=1`, `O_DIRECT` | No committed transaction is lost on a crash |
| SQL mode | Strict (`STRICT_TRANS_TABLES`, `ONLY_FULL_GROUP_BY`, ...) | Bad data is rejected instead of silently truncated |
| Charset | `utf8mb4`, `utf8mb4_0900_ai_ci`, time zone `+07:00` | See "Collation" below |
| Performance | `innodb_buffer_pool_size=1G`, redo capacity 512M, 200 connections, `stop_grace_period: 120s` | Sized for a 2 GB container; see "Sizing" |
| Observability | Slow query log (>1 s) in the data volume, performance_schema, 7-day binlog | Find slow queries; point-in-time recovery |
| Backups | Daily dump per database, `gzip -t` verified, 7-day retention | See "Backups" |

## Sizing

Keep `innodb_buffer_pool_size` (in `conf/mysql.cnf`) at about 50% of `MYSQL_MEM_LIMIT`; the
rest is for per-connection buffers and the OS cache.

| Container memory | `innodb_buffer_pool_size` | `max_connections` |
|---|---|---|
| 1 GB | 512M | 100 |
| 2 GB (default) | 1G | 200 |
| 4 GB | 2G | 300 |
| 8 GB | 5G | 500 |

## Collation (decide before the first import)

The default `utf8mb4_0900_ai_ci` is accent-insensitive: `LIKE '%anh%'` matches `Ánh`. If the
application must tell `Anh` from `Ánh`, use an accent-sensitive collation such as
`utf8mb4_0900_as_ci` in **both** `conf/mysql.cnf` (`collation-server`) and `scripts/create-app-db.sh`
(`CREATE DATABASE ... COLLATE`); if they differ, databases get a collation different from the server's.
Settle it before importing data: changing it later means `ALTER`ing every table. **Match whatever the
customer's production server uses**, otherwise sorting, comparison and unique indexes behave
differently after hand-over. Compare with `SELECT @@version, @@collation_server, @@sql_mode,
@@time_zone;` on the target.

`lower_case_table_names` is `0` on Linux (table names are case-sensitive) and cannot be changed
after initialisation. A schema developed on Windows MySQL (which uses `1`) can break here if code
refers to a table with inconsistent casing: that is exactly what this stack is meant to catch.

## Remote access

Never publish 3306 to the Internet. From your laptop use an SSH tunnel and point the client
(DBeaver, MySQL Workbench) at `127.0.0.1:3307` with SSL required. The tunnel forwards your local
port to the port the server published on its loopback (`MYSQL_PORT`):

```bash
ssh -N -L 3307:127.0.0.1:3307 user@your-server
```

(the host port is `MYSQL_PORT`, default 3307; apps on `mysql-net` always use `mysql:3306`),
or put the server and your machines on Tailscale / WireGuard and set `MYSQL_BIND_ADDR` to the
private interface address.

The server certificate is the self-signed one MySQL generates. That encrypts traffic; to also
authenticate the server, mount your own CA-signed `server-cert.pem`/`server-key.pem`/`ca.pem`
and use `SslMode=VerifyCA`.

## Backups

* `backup` service writes `/backups/<db>/<db>-<timestamp>.sql.gz` (volume `mysql-backups`) every
  `BACKUP_INTERVAL_HOURS`, using `--single-transaction` (no table locks for InnoDB), including
  routines, triggers and events. The `backup` user can only read databases that
  `create-app-db.sh` granted to it.
* **A backup that was never restored is not a backup.** Test one:
  ```bash
  docker run --rm -v mysql-prod_mysql-backups:/b busybox ls -la /b/qltgd
  docker run --rm -v mysql-prod_mysql-backups:/b busybox cat /b/qltgd/<file>.sql.gz > /tmp/test.sql.gz
  ./scripts/restore.sh /tmp/test.sql.gz qltgd_restore_test      # restores into a scratch database
  ```
  Restoring without a target name replaces the original database and asks for confirmation.
* The volume lives on the same disk as the data. Copy it off the server (rclone to Cloudflare R2
  or Backblaze B2, or `restic`) before relying on it, and keep a copy of
  `secrets/mysql_root_password.txt` in a password manager.
* Point-in-time recovery: binary logs are kept for 7 days in the data volume; replay them with
  `mysqlbinlog` on top of the latest dump.

## Operating

```bash
docker compose logs -f mysql                       # server log
docker exec mysql-prod tail -n 50 /var/lib/mysql/slow.log
docker compose pull && docker compose up -d        # after bumping MYSQL_VERSION (take a backup first)
docker compose down                                # keeps data; add -v to delete the volumes
```

Upgrading within 8.0.x is safe; do not jump to another major version without testing a restore of a
backup on the new version first.

## Verified on

Docker 29.9.3 (Ubuntu 24.04 under WSL2), MySQL 8.0.44: the stack reaches `healthy`; TLS is
required and plain-text and remote-root logins are refused; weak passwords are rejected; the app
user sees only its own database; strict mode rejects over-long data; a dump restores into a scratch
database with identical rows (Vietnamese text intact); the data survives a container restart.

Not covered: heavy load tests, replication/failover, and a real server behind a firewall.
