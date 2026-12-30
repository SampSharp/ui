#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "$0")" && pwd)"
sln="$root/SampSharp.UI.slnx"
case "${1:-}" in
  build) dotnet build "$sln" -c Release ;;
  test) dotnet test "$sln" -c Release ;;
  publish) dotnet pack "$sln" -c Release ;;
  clean) rm -rf "$root/build" ;;
  *) echo "Usage: build.sh build|test|publish|clean" >&2; exit 1 ;;
esac
