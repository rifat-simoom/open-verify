---
name: dotnet-backend
description: "Implement, refactor, review, or verify changes in the ASP.NET Core backend. Use when work touches controllers, services, entities, DTOs, EF persistence, or backend tests."
compatibility: "Requires the .NET solution and backend test project in this repository."
---

# .NET Backend

## Trigger On

- ASP.NET API changes
- DTO or entity changes
- backend orchestration logic changes
- backend tests or persistence behavior changes

## Value

- keeps controller, service, and entity responsibilities clean
- ensures API contracts and tests move together
- preserves backend ownership of orchestration and persistence

## Do Not Use For

- ML implementation details that belong in FastAPI
- frontend-only request or rendering work

## Inputs

- affected endpoint or service
- persisted entity changes
- test coverage expectations

## Quick Start

1. Inspect the relevant controller.
2. Inspect the corresponding service and service models.
3. Inspect the entity and `AppDbContext` if persistence changes are involved.
4. Inspect nearby tests before editing code.

## Workflow

1. Keep controllers thin and use services for business orchestration.
2. Keep service models and API contracts explicit.
3. If persistence changes:
   - update entity
   - update `AppDbContext`
   - update bootstrap logic in `DatabaseInitializer.cs` when needed for dev compatibility
4. If a contract changes, update:
   - controller mapping
   - service model
   - tests
   - frontend types if needed
5. Prefer integration tests for caller-visible flow changes and unit tests for service-branch behavior.

## Deliver

- backend code that preserves service boundaries
- API and persistence changes that stay synchronized
- tests that cover the behavior change

## Validate

- controller remains a translation layer, not an orchestration layer
- service logic is testable without the full app
- new contract fields are mapped through consistently
- `dotnet test BiometricIdentity.sln` passes

## Required Result Format

- `status`: `complete` | `improved` | `blocked`
- `backend_scope`: files or layers changed
- `contracts_changed`: yes or no, with summary
- `verification`: commands run
- `remaining`: unresolved items or `none`

## Load References

- `BiometricIdentity.sln`
- `src/backend/BiometricIdentity.Api/Controllers/`
- `src/backend/BiometricIdentity.Api/Services/`
- `src/backend/BiometricIdentity.Api/Data/AppDbContext.cs`
- `tests/BiometricIdentity.Api.Tests/`

## Example Requests

- "Add a new field to verification requests."
- "Refactor the backend flow to support a new review path."
- "Persist more ML validation details in PostgreSQL."
