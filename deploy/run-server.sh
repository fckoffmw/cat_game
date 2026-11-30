#!/bin/sh
set -eu

state=$(mktemp -d)
stop_requested=0
trap 'rm -rf "$state"' EXIT
trap 'stop_requested=1; touch "$state/stop"' TERM INT

export LD_LIBRARY_PATH="/srv/rooftop:$HOME/.steam/sdk64:${LD_LIBRARY_PATH:-/usr/lib/x86_64-linux-gnu}"
./Rooftop.x86_64 -server -batchmode -nographics -logFile - -roofStopFile "$state/stop" "$@" &
server=$!
status=0
wait "$server" || status=$?
if [ "$stop_requested" = 1 ]; then
    # A signal can interrupt wait before Unity handles the stop request.
    status=0
    wait "$server" || status=$?
fi
exit "$status"
