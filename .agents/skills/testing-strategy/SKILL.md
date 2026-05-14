---
name: testing-strategy
description: "Apply repository-specific testing and verification strategy across the .NET backend, Python ML service, and React frontend. Use when a change affects behavior and needs the right verification scope rather than ad hoc test execution."
compatibility: "Requires repository access and the local project toolchains for the affected service."
---

# Testing Strategy

## Trigger On

- implementing or refactoring behavior
- deciding what tests should move with a change
- verifying cross-service contract changes

## Value

- keeps tests aligned with the changed behavior
- avoids over-testing internal details while missing user-visible flow
- makes polyglot verification more consistent

## Do Not Use For

- docs-only changes with no behavioral impact
- environment setup tasks with no code or contract change

## Inputs

- changed behavior
- touched service boundaries
- current tests near the changed path

## Quick Start

1. Start with the smallest service-local test that proves the change.
2. Add or update integration tests when caller-visible flow changes.
3. Run the relevant build or test commands for each affected stack.

## Workflow

1. Match the test level to the behavior:
   - backend service branches: backend unit tests
   - API flow: backend integration tests
   - ML route or parser behavior: ML tests
   - frontend contract or rendering behavior: frontend build and, later, UI tests if present
2. When the change crosses services, validate each affected service locally before broader runtime checks.
3. Keep regression tests close to the failure mode that motivated the change.
4. Prefer proving user-visible or caller-visible behavior over implementation trivia.

## Deliver

- updated tests or verification commands that prove the changed behavior
- explicit verification evidence per affected stack

## Validate

- backend behavior changes are covered by backend tests
- ML route or parser changes are covered by ML tests
- frontend contract changes still build cleanly

## Required Result Format

- `status`: `complete` | `clean` | `improved` | `blocked`
- `test_levels`: which levels were used and why
- `verification`: commands run and high-signal outcomes
- `remaining`: unresolved items or `none`

## Load References

- `tests/BiometricIdentity.Api.Tests/`
- `src/ml-service/tests/`
- `src/frontend/biometric-identity-ui/package.json`
- `README.md`

## Example Requests

- "What tests should we add for this workflow change?"
- "Protect this ML parser refactor with regression coverage."
- "Which commands should run after a cross-service contract change?"
