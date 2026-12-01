#!/bin/sh
set -eu
dir=${1:?run directory under /backups}
shift
dbs=${*:-${DATABASES:-ayence_identity ayence_library ayence_learning ayence_material}}
for db in $dbs; do
  [ -f "$dir/$db.dump" ] || { echo "no $db.dump in $dir"; exit 1; }
  echo "restore: $db"
  psql -d postgres -v ON_ERROR_STOP=1 -q -c "DROP DATABASE IF EXISTS \"$db\" WITH (FORCE)" -c "CREATE DATABASE \"$db\""
  pg_restore --no-owner --dbname="$db" "$dir/$db.dump"
done
if [ -f "$dir/material-blobs.tgz" ] && [ -w /data ]; then
  echo "restore: blobs"
  tar -xzf "$dir/material-blobs.tgz" -C /data
fi
echo "restore: done"
