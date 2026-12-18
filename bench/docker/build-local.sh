#!/usr/bin/env bash
# Builds the image of configuration C, and its starting application, from the packages of a folder instead of those of NuGet.org.
#   build-local.sh <work-dir> <packages> <version> <images>
# <packages> holds the three packages at the bare <version>, packed as the job pack of .github/workflows/release.yml does. <images> is the
# prefix of the images, other than hsbench, so that those of the earlier series stay: run.py reads it from BENCH_IMAGES.
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "$here/versions.env"
work="$(mkdir -p "$1" && cd "$1" && pwd)"
packages="$2" version="$3" images="$4" context="$work/context"
[[ "$images" != hsbench ]] || { echo "error: hsbench names the images of the earlier series." >&2; exit 2; }

rm -rf "$context" "$work/apps" && mkdir -p "$context/app" "$context/packages" "$work/apps/c"
cp "$here/Dockerfile" "$here/Dockerfile.local" "$context/"
cp "$packages"/HardSlice.{Analyzers,Templates,Tool}."$version".nupkg "$context/packages/"
chmod -R a+rX "$context/packages"
docker build --quiet --target agent --build-arg "CLAUDE_VERSION=$CLAUDE_VERSION" --tag "$images/agent" "$context"
build=(docker build --quiet --file "$context/Dockerfile.local" --build-arg "AGENT=$images/agent" --build-arg "HARDSLICE_VERSION=$version")
"${build[@]}" --target generate --tag "$images/generate" "$context"
docker run --rm "$images/generate" tar -C /work/RoomBooking -cf - . | tar -C "$work/apps/c" -xf -
rm -rf "$context/app" && cp -R "$work/apps/c" "$context/app"
"${build[@]}" --target config --tag "$images/c" "$context"
