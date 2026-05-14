---
name: repo-architecture
description: "Orient work in this repository across the ASP.NET backend, Python ML service, React frontend, PostgreSQL persistence, and Docker Compose runtime. Use when a task spans services, changes boundaries, or needs a system map before implementation."
compatibility: "Requires repository access. Works best when the task may affect more than one service or contract."
---

# Repo Architecture

## Trigger On

- cross-service feature changes
- onboarding to this repository
- boundary or contract changes between backend, frontend, and ML service
- deciding where new logic should live

## Value

- reduces mixed-stack confusion before implementation starts
- keeps ownership and service boundaries explicit
- helps avoid putting orchestration logic in the wrong service

## Do Not Use For

- a small one-file fix that clearly belongs to a single service
- generic architecture theory with no repo impact

## Inputs

- requested user outcome
- affected service or endpoint
- current request and response contracts
- docs under `docs/` and the repo root `README.md`

## Quick Start

1. Read `README.md`, `docs/ml-service-models.md`, and `docs/improvement-backlog.md`.
2. Identify which layer owns the change:
   - frontend for capture flow and presentation
   - backend for orchestration, persistence, and API contracts
   - ML service for OCR, document validation, and face matching
3. Only then route into the narrower service-specific skill.

## Workflow

1. Map the user flow end to end:
   - frontend form or capture flow
   - backend API controller and service orchestration
   - ML service endpoint and validator or matcher
   - persistence and audit trail
2. Decide whether the change is:
   - UI only
   - backend only
   - ML only
   - coordinated across services
3. Keep service responsibilities clean:
   - frontend collects declared metadata and renders results
   - backend owns workflow state, audit logs, and persistence
   - ML service extracts signals and performs model-driven checks
4. Prefer stable contracts with swappable internals over endpoint churn.
5. If a change crosses boundaries, update tests and docs in the same task.

## Deliver

- a clear service ownership decision
- coordinated implementation notes when multiple services are affected
- stable contracts with explicit extension seams

## Validate

- new logic lives in the correct service
- backend remains the orchestration boundary
- ML service remains the document and biometric inference boundary
- frontend does not encode trust decisions by itself

## Required Result Format

- `status`: `complete` | `improved` | `configured` | `not_applicable` | `blocked`
- `ownership`: which service owns the change and why
- `affected_contracts`: APIs, DTOs, or persisted entities touched
- `verification`: commands or checks run
- `remaining`: unresolved follow-up items or `none`

## Load References

- `README.md`
- `docs/ml-service-models.md`
- `docs/improvement-backlog.md`
- `src/backend/BiometricIdentity.Api/Services/VerificationService.cs`
- `src/ml-service/app/main.py`
- `src/frontend/biometric-identity-ui/src/App.tsx`

## Example Requests

- "Where should we add liveness detection in this repo?"
- "Which service should own document-type routing?"
- "Explain the current system boundaries before we add a new country flow."
