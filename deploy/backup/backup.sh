#!/bin/sh
set -eu
: "${DATABASES:=ayence_identity ayence_library ayence_learning ayence_material}"
: "${BACKUP_KEEP_DAYS:=14}"
: "${BACKUP_TIME:=03:30}"
: "${BACKUP_REMOTE:=}"
root=/backups

run() {
  stamp=$(date +%Y-%m-%d_%H%M)
  dir="$root/$stamp"
  mkdir -p "$dir"
  for db in $DATABASES; do
    pg_dump --format=custom --compress=6 --no-owner --file="$dir/$db.dump" "$db"
  done
  if [ -d /data/material ]; then
    tar -czf "$dir/material-blobs.tgz" -C /data material
  fi
  du -sh "$dir" | sed 's/^/backup: /'
  find "$root" -mindepth 1 -maxdepth 1 -type d -mtime +"$BACKUP_KEEP_DAYS" -exec rm -rf {} +
  if [ -n "$BACKUP_REMOTE" ]; then
    rclone sync "$root" "$BACKUP_REMOTE" --transfers 4 --quiet && echo "backup: synced to $BACKUP_REMOTE"
  fi
}

seconds_until() {
  target=$(date -d "$(date +%Y-%m-%d) $1" +%s 2>/dev/null || date -d "$1" +%s)
  now=$(date +%s)
  if [ "$target" -le "$now" ]; then target=$((target + 86400)); fi
  echo $((target - now))
}

case "${1:-daemon}" in
  now) run ;;
  daemon)
    echo "backup: daily at $BACKUP_TIME, keeping $BACKUP_KEEP_DAYS days${BACKUP_REMOTE:+, syncing to $BACKUP_REMOTE}"
    while true; do
      sleep "$(seconds_until "$BACKUP_TIME")"
      run || echo "backup: FAILED (see above)"
    done ;;
  *) echo "usage: backup.sh [daemon|now]"; exit 2 ;;
esac
