#!/usr/bin/env bash
set -euo pipefail

services=("$@")
if [ ${#services[@]} -eq 0 ]; then
  services=(e2e-db analytics-api sitebite-api)
fi

compose=(docker compose --project-name sitebite-e2e --file compose.e2e.yaml)
deadline=$((SECONDS + 150))

for service in "${services[@]}"; do
  container_id="$("${compose[@]}" ps --quiet "$service")"
  if [ -z "$container_id" ]; then
    echo "No container found for service: $service" >&2
    exit 1
  fi

  until [ "$(docker inspect --format '{{.State.Health.Status}}' "$container_id" 2>/dev/null || true)" = "healthy" ]; do
    if [ "$SECONDS" -ge "$deadline" ]; then
      echo "Timed out waiting for $service to become healthy." >&2
      docker logs "$container_id" >&2 || true
      exit 1
    fi
    sleep 2
  done

  echo "$service is healthy"
done
