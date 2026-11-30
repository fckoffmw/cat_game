#!/bin/sh
set -eu

root=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
destination="$root/deploy/steam-runtime"
unzip_path=$(command -v unzip || true)
if [ -z "$unzip_path" ] && ! command -v python3 >/dev/null 2>&1; then
    echo "Install unzip or Python 3 to extract the Steam runtime archive." >&2
    exit 1
fi

stage=$(mktemp -d)
trap 'rm -rf "$stage"' EXIT

# Valve's SteamCMD Linux binary bundle, pinned to the version used during integration.
bundle=steamcmd_bins_linux.zip.436e41ab00db49835f88d53b537b00c3fc2856fd
checksum=d9ecd48d7943dbeaafcfafbdef3307a57e4f31188885c371a2e817a6b708620f
curl --fail --location --silent --show-error --retry 3 \
    "https://steamcdn-a.akamaihd.net/client/$bundle" -o "$stage/steamcmd.zip"
(
    cd "$stage"
    if command -v sha256sum >/dev/null 2>&1; then
        printf '%s  steamcmd.zip\n' "$checksum" | sha256sum -c -
    else
        printf '%s  steamcmd.zip\n' "$checksum" | shasum -a 256 -c -
    fi
)
if [ -n "$unzip_path" ]; then
    "$unzip_path" -p "$stage/steamcmd.zip" linux64/steamclient.so > "$stage/steamclient.so"
else
    python3 - "$stage/steamcmd.zip" > "$stage/steamclient.so" <<'PY'
import shutil
import sys
from zipfile import ZipFile

with ZipFile(sys.argv[1]) as archive, archive.open("linux64/steamclient.so") as library:
    shutil.copyfileobj(library, sys.stdout.buffer)
PY
fi

mkdir -p "$destination"
install -m 644 "$stage/steamclient.so" "$destination/steamclient.so"
