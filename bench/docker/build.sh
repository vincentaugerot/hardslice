#!/usr/bin/env bash
# Builds the images of the benchmark: hsbench/a, hsbench/b and hsbench/c, one starting application each, from the published packages.
#   build.sh <work-dir> [<apps>]
# <apps> is the folder apps/ of an earlier series: the images then hold the same starting applications, byte for byte, instead of new ones.
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "$here/versions.env"
work="$(mkdir -p "$1" && cd "$1" && pwd)"
context="$work/context"
args=(--build-arg "CLAUDE_VERSION=$CLAUDE_VERSION" --build-arg "HARDSLICE_VERSION=$HARDSLICE_VERSION")

rm -rf "$context" "$work/apps" && mkdir -p "$context/app" "$work/apps/c"
cp "$here/Dockerfile" "$context/"
docker build --quiet --target agent "${args[@]}" --tag hsbench/agent "$context"
if [[ -n "${2:-}" ]]; then
  rm -rf "$work/apps" && cp -a "$2" "$work/apps"
else
  docker build --quiet --target generate "${args[@]}" --tag hsbench/generate "$context"
  docker run --rm hsbench/generate tar -C /work/RoomBooking -cf - . | tar -C "$work/apps/c" -xf -
  python3 "$here/../configs/make.py" "$work/apps/c" "$work/apps" > /dev/null
fi
for config in a b c; do
  rm -rf "$context/app" && cp -R "$work/apps/$config" "$context/app"
  [[ "$config" == a ]] && templates=no || templates=yes
  docker build --quiet --target config "${args[@]}" --build-arg "TEMPLATES=$templates" --tag "hsbench/$config" "$context"
done
docker build --quiet --target duplication --build-arg "JSCPD_VERSION=$JSCPD_VERSION" --tag hsbench/duplication "$context"
"$here/daemon.sh" template
