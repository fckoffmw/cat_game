#!/bin/sh
set -eu

project=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
unity=${UNITY_EXE:-/Applications/Unity/Hub/Editor/6000.3.10f1/Unity.app/Contents/MacOS/Unity}
case ${1:-} in
    linux-server) target=Linux64; subtarget=Server; method=BuildServer ;;
    linux-client) target=Linux64; subtarget=Player; method=BuildLinuxClient ;;
    macos) target=OSXUniversal; subtarget=Player; method=BuildMacClient ;;
    windows) target=Win64; subtarget=Player; method=BuildWindowsClient ;;
    *) echo "Usage: $0 {linux-server|linux-client|macos|windows}" >&2; exit 2 ;;
esac

mkdir -p "$project/Logs"
log="$project/Logs/pr7-$1-build.log"
echo "Unity build log: $log"
# Unity 6.3 can block batch startup while resolving the IL2CPP toolchain. These builds use Mono.
UNITY_DISABLE_LINUX_TOOLCHAIN_MIGRATOR=1 UNITY_DISABLE_LINUX_AUTO_TOOLCHAIN_INSTALLATION=1 \
    "$unity" -quit -batchmode -nographics -projectPath "$project" -buildTarget "$target" \
    -standaloneBuildSubtarget "$subtarget" -executeMethod "Rooftop.Editor.BuildLinuxServer.$method" -logFile "$log"
grep -F "BUILD SUCCESS" "$log"
