#!/bin/sh
url=$(echo "${ASPNETCORE_URLS:-http://+:8080}" | cut -d';' -f1 | sed 's#//+#//localhost#; s#//\*#//localhost#; s#//0\.0\.0\.0#//localhost#')
url=${url%/}
base=${url%:*}
urls="$url"
for p in $HEALTH_PORTS; do urls="$urls $base:$p"; done

check() { for u in $urls; do curl -fsS --max-time 2 "$u$1" >/dev/null || return 1; done; }

check /health/ready && { rm -f /tmp/.unlive; exit 0; }

if check /health; then
  rm -f /tmp/.unlive
else
  n=$(( $(cat /tmp/.unlive 2>/dev/null || echo 0) + 1 ))
  echo "$n" > /tmp/.unlive
  [ "$n" -ge 3 ] && kill -TERM 1
fi
exit 1
