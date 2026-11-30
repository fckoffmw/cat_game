#!/bin/sh
set -eu

root=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
destination="$root/deploy/steam-runtime"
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
unzip -p "$stage/steamcmd.zip" linux64/steamclient.so > "$stage/steamclient.so"
mkdir -p "$destination"
install -m 644 "$stage/steamclient.so" "$destination/steamclient.so"
