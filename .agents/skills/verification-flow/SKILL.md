---
name: verification-flow
description: "Work on the end-to-end identity verification workflow: declared country and document type, document validation, review-required routing, biometric match execution, and audit logging. Use when the task changes system behavior across workflow states."
compatibility: "Requires repository access. Best for tasks that touch backend orchestration, request status transitions, or end-to-end verification outcomes."
---

# Verification Flow

## Trigger On

- changing the user-visible verification flow
- adding or adjusting workflow states
- updating audit log behavior
- adding a new review or rejection path

## Value

- keeps the verification workflow coherent across services
- prevents hidden behavioral regressions in state transitions
- ensures audit and result outputs move with the behavior change

## Do Not Use For

- isolated OCR tuning with no workflow impact
- isolated UI styling changes

## Inputs

- desired business behavior
- current verification states
- API request and response shapes
- audit expectations

## Quick Start

1. Inspect `src/backend/BiometricIdentity.Api/Controllers/VerificationsController.cs`.
2. Inspect `src/backend/BiometricIdentity.Api/Services/VerificationService.cs`.
3. Check the frontend request payload in `src/frontend/biometric-identity-ui/src/App.tsx`.
4. Check tests under `tests/BiometricIdentity.Api.Tests/`.

## Workflow

1. Identify the workflow entry point and caller-visible outcomes.
2. Update backend orchestration first:
   - request metadata
   - ML calls
   - status transitions
   - failure and review behavior
   - audit logs
3. Keep the API contract explicit and stable where possible.
4. Update frontend request and result rendering if contract or behavior changed.
5. Add or update:
   - backend unit tests
   - backend integration tests
   - frontend build verification
6. Update docs if the meaning of the flow changed.

## Deliver

- consistent verification behavior across API, persistence, and UI
- explicit status transitions
- audit entries that explain why a request completed, failed, or requires review

## Validate

- every new branch has a clear final status
- review-required paths do not accidentally continue to biometric verification
- failure reasons are caller-visible where appropriate
- tests cover the main workflow branches

## Required Result Format

- `status`: `complete` | `improved` | `blocked`
- `workflow_change`: concise summary of the behavior change
- `states_touched`: statuses added or changed
- `verification`: tests or build checks run
- `remaining`: unresolved items or `none`

## Load References

- `src/backend/BiometricIdentity.Api/Services/VerificationStatus.cs`
- `src/backend/BiometricIdentity.Api/Services/VerificationService.cs`
- `src/backend/BiometricIdentity.Api/Contracts/CreateVerificationResponse.cs`
- `src/backend/BiometricIdentity.Api/Contracts/VerificationRequestResponse.cs`
- `tests/BiometricIdentity.Api.Tests/VerificationServiceTests.cs`
- `tests/BiometricIdentity.Api.Tests/VerificationFlowIntegrationTests.cs`

## Example Requests

- "Add a review-required state when declared and detected country differ."
- "Change the flow so unsupported document types stop before biometric matching."
- "Audit every suspicious upload path."
