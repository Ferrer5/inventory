#!/usr/bin/env bash

set -euo pipefail

PROJECT_DIR="/home/inventoryweb/projects/inventoryweb"
BACKUP_DIR="/home/inventoryweb/projects/backups"
RUNTIME_DIR="$PROJECT_DIR/runtime"

set -a
source "$PROJECT_DIR/.env"
set +a

mkdir -p "$BACKUP_DIR"

DATE=$(date +"%Y-%m-%d_%H-%M-%S")

echo "Checking database..."

TMP_DUMP=$(mktemp)

docker exec inventoryweb-mysql \
    mysqldump -u root -p"$DB_ROOT_PASSWORD" "$DB_NAME" > "$TMP_DUMP"

CURRENT_DB_HASH=$(sha256sum "$TMP_DUMP" | awk '{print $1}')
DB_HASH_FILE="$BACKUP_DIR/.db_last_hash"

if [ ! -f "$DB_HASH_FILE" ] || [ "$CURRENT_DB_HASH" != "$(cat "$DB_HASH_FILE")" ]; then
    gzip -c "$TMP_DUMP" > "$BACKUP_DIR/${DB_NAME}_${DATE}.sql.gz"
    echo "$CURRENT_DB_HASH" > "$DB_HASH_FILE"
    echo "Database changed. Backup created."
else
    echo "Database unchanged. Skipping backup."
fi

rm -f "$TMP_DUMP"

echo "Checking runtime configuration..."

RUNTIME_HASH_FILE="$BACKUP_DIR/.runtime_last_hash"

if [ -d "$RUNTIME_DIR" ] && [ -n "$(find "$RUNTIME_DIR" -type f -print -quit)" ]; then
    CURRENT_RUNTIME_HASH=$(
        find "$RUNTIME_DIR" -type f -print0 \
        | sort -z \
        | xargs -0 sha256sum 2>/dev/null \
        | sha256sum \
        | awk '{print $1}'
    )

    if [ ! -f "$RUNTIME_HASH_FILE" ] || [ "$CURRENT_RUNTIME_HASH" != "$(cat "$RUNTIME_HASH_FILE")" ]; then
        tar -czf "$BACKUP_DIR/${DB_NAME}_runtime_${DATE}.tar.gz" -C "$RUNTIME_DIR" .
        echo "$CURRENT_RUNTIME_HASH" > "$RUNTIME_HASH_FILE"
        echo "Runtime configuration changed. Backup created."
    else
        echo "Runtime configuration unchanged. Skipping backup."
    fi
else
    echo "Runtime configuration not found. Skipping."
fi

echo "Cleaning old backups..."

find "$BACKUP_DIR" -type f -name "*.sql.gz" -mtime +3 -delete
find "$BACKUP_DIR" -type f -name "*_runtime_*.tar.gz" -mtime +3 -delete

echo "Cleanup completed."

# Restore database:
# gunzip -c /path/to/backup.sql.gz | docker exec -i inventoryweb-mysql mysql -u root -p"$DB_ROOT_PASSWORD" "$DB_NAME"

# Restore runtime authentication configuration:
# tar -xzf /path/to/runtime-backup.tar.gz -C /home/inventoryweb/projects/inventoryweb/runtime
