#!/usr/bin/env bash
# The Docker daemon of one run: its own, with the images that the tests start already pulled, in a container of its own whose network the
# agent shares. The agent therefore never reaches the daemon of the machine, nor the containers that run there.
#   daemon.sh template            pulls the images once into the volume hsbench-images.
#   daemon.sh up <name>           starts the daemon <name> on a fresh copy of that volume.
#   daemon.sh down <name>         removes the daemon <name> and its volume.
# github.com resolves to nothing in that network: no run can read the sources of HardSlice, nor this benchmark.
set -euo pipefail
source "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/versions.env"

start() {
  docker run --detach --quiet --privileged --name "$1" --volume "$2:/var/lib/docker" --env DOCKER_TLS_CERTDIR= \
    --add-host github.com:127.0.0.1 --add-host www.github.com:127.0.0.1 --add-host api.github.com:127.0.0.1 \
    --add-host codeload.github.com:127.0.0.1 --add-host raw.githubusercontent.com:127.0.0.1 \
    "$DIND_IMAGE" dockerd --host tcp://127.0.0.1:2375 --host unix:///var/run/docker.sock > /dev/null
  for _ in $(seq 60); do
    docker exec "$1" docker info > /dev/null 2>&1 && return 0
    sleep 1
  done
  echo "error: the Docker daemon of $1 did not start." >&2
  docker logs --tail 20 "$1" >&2
  return 1
}

case "$1" in
  template)
    docker rm --force --volumes hsbench-template > /dev/null 2>&1 || true
    docker volume rm hsbench-images > /dev/null 2>&1 || true
    start hsbench-template hsbench-images
    docker exec hsbench-template docker pull --quiet "$POSTGRES_IMAGE"
    docker exec hsbench-template docker pull --quiet "$RYUK_IMAGE"
    docker stop hsbench-template > /dev/null
    docker rm hsbench-template > /dev/null
    ;;
  up)
    docker volume create "$2" > /dev/null
    docker run --rm --volume hsbench-images:/from:ro --volume "$2:/to" --entrypoint sh "$DIND_IMAGE" -c 'cp -a /from/. /to/'
    start "$2" "$2"
    ;;
  down)
    docker rm --force --volumes "$2" > /dev/null 2>&1 || true
    docker volume rm "$2" > /dev/null 2>&1 || true
    ;;
  *) exit 2 ;;
esac
