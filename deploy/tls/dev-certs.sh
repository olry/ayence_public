#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
DOMAIN="${DOMAIN:-${1:-localhost}}"
mkdir -p certs internal keys

if [ ! -f certs/privkey.pem ]; then
  openssl req -x509 -nodes -newkey rsa:2048 -days 365 \
    -keyout certs/privkey.pem -out certs/fullchain.pem \
    -subj "/CN=$DOMAIN" -addext "subjectAltName=DNS:$DOMAIN,DNS:localhost,IP:127.0.0.1" >/dev/null 2>&1
  echo "edge certificate for $DOMAIN -> tls/certs/"
fi

if [ ! -f internal/ca.pem ]; then
  openssl req -x509 -nodes -newkey rsa:3072 -days 1825 \
    -keyout internal/ca-key.pem -out internal/ca.pem \
    -subj "/CN=Ayence internal CA" -addext "basicConstraints=critical,CA:TRUE" -addext "keyUsage=critical,keyCertSign,cRLSign" >/dev/null 2>&1
  echo "internal CA -> tls/internal/ca.pem"
fi

issue() {
  local name=$1 sans=$2 dir=internal/$1
  [ -f "$dir/cert.pem" ] && return
  mkdir -p "$dir"
  openssl req -new -nodes -newkey rsa:2048 -keyout "$dir/key.pem" -out "$dir/csr.pem" -subj "/CN=$name" >/dev/null 2>&1
  printf "subjectAltName=%s\nextendedKeyUsage=serverAuth,clientAuth\nkeyUsage=digitalSignature,keyEncipherment\n" "$sans" > "$dir/ext.cnf"
  openssl x509 -req -in "$dir/csr.pem" -CA internal/ca.pem -CAkey internal/ca-key.pem -CAcreateserial \
    -out "$dir/cert.pem" -days 825 -extfile "$dir/ext.cnf" >/dev/null 2>&1
  rm -f "$dir/csr.pem" "$dir/ext.cnf"
  chmod 644 "$dir/key.pem"
  echo "certificate for $name -> $dir/"
}
issue gateway  "DNS:gateway,DNS:gateway-a,DNS:gateway-b,DNS:localhost"
for s in identity library learning material mcp; do issue "$s" "DNS:$s,DNS:localhost"; done
chmod 644 internal/ca.pem

if [ ! -f keys/identity-signing.pem ]; then
  openssl genrsa -traditional -out keys/identity-signing.pem 2048 >/dev/null 2>&1
  chmod 644 keys/identity-signing.pem
  echo "token signing key -> tls/keys/identity-signing.pem"
fi
echo "done"
