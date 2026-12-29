#!/usr/bin/env bash
# Builds Dragon Blaze for a desktop target with the local Unity CLI.
# Usage: Tools/build.sh [StandaloneLinux64|StandaloneWindows64|StandaloneOSX] [output-dir]
set -euo pipefail
target="${1:-StandaloneLinux64}"
out="${2:-Builds/$target}"
case "$target" in
    StandaloneLinux64)   exe="$out/DragonBlaze.x86_64" ;;
    StandaloneWindows64) exe="$out/DragonBlaze.exe" ;;
    StandaloneOSX)       exe="$out/DragonBlaze.app" ;;
    *) echo "Unknown target: $target" >&2; exit 1 ;;
esac
mkdir -p "$out"
echo "Building $target -> $exe"
unity build --target "$target" -o "$exe" .
