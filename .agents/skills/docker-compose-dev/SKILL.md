---
name: docker-compose-dev
description: "Work on local multi-service runtime configuration for this repository. Use when changing Dockerfiles, Compose wiring, proxy behavior, host-port exposure, or local dev runtime expectations."
compatibility: "Requires repository access to Dockerfiles, `docker-compose.yml`, and service runtime config."
---

# Docker Compose Dev

## Trigger On

- Docker Compose changes
- service exposure or port mapping changes
- Nginx proxy or local routing changes
- local runtime troubleshooting across services

## Value

- keeps local dev runtime behavior explicit
- reduces repeated confusion around host port conflicts and internal service routing
- helps preserve the intended frontend-proxy-to-backend shape

## Do Not Use For

- pure application logic changes with no local runtime impact
- production Kubernetes planning

## Inputs

- changed service wiring
- intended host-visible URLs
- runtime errors or port conflicts

## Quick Start

1. Inspect `docker-compose.yml`.
2. Inspect service Dockerfiles and frontend `nginx.conf` when proxying is involved.
3. Confirm whether the issue is:
   - host port exposure
   - internal service communication
   - image build dependency
   - local database volume drift

## Workflow

1. Preserve internal service-to-service communication where host exposure is not required.
2. Prefer exposing only the frontend by default unless there is a strong debugging need.
3. When port mappings change, update docs and any frontend assumptions.
4. If local schema drift is involved, distinguish between:
   - bootstrapping a fresh DB
   - upgrading an old dev volume
5. Validate the config after changes.

## Deliver

- clearer local runtime behavior
- safer default host exposure
- fewer ambiguous dev-environment failures

## Validate

- Compose wiring matches the intended URLs
- internal service dependencies do not rely on host-published ports
- docs reflect the real local runtime path

## Required Result Format

- `status`: `complete` | `improved` | `configured` | `blocked`
- `runtime_scope`: service wiring or proxy behavior changed
- `verification`: commands run
- `remaining`: unresolved items or `none`

## Load References

- `docker-compose.yml`
- `src/backend/BiometricIdentity.Api/Dockerfile`
- `src/ml-service/Dockerfile`
- `src/frontend/biometric-identity-ui/Dockerfile`
- `src/frontend/biometric-identity-ui/nginx.conf`
- `README.md`

## Example Requests

- "Why does this Compose stack fail on local ports?"
- "Should the backend be exposed directly or only through the frontend proxy?"
- "Update the local runtime path after changing document-validation endpoints."
