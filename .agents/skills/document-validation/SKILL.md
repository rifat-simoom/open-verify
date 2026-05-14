---
name: document-validation
description: "Work on declared document metadata, document routing, passport validation, MRZ extraction, and document-review policy in this repository. Use when changing how uploaded identity documents are classified, validated, or routed before biometric matching."
compatibility: "Requires repository access across the backend and ML service. Best for tasks that touch `/validate-document`, document strategies, or document-related workflow decisions."
---

# Document Validation

## Trigger On

- adding a new document type
- changing document routing by country or type
- updating MRZ extraction or document heuristics
- introducing document review logic

## Value

- keeps document validation extensible instead of passport-hardcoded
- protects the route between declared metadata, detected metadata, and workflow policy
- makes new document support easier to add without rewriting the stack

## Do Not Use For

- isolated face embedding changes
- generic frontend styling work

## Inputs

- declared document metadata
- target document family or country
- current ML validation signals
- backend workflow policy for pass, fail, or review

## Quick Start

1. Inspect `src/ml-service/app/main.py` and `/validate-document`.
2. Inspect `src/ml-service/app/services/document_validation.py`.
3. Inspect `src/ml-service/app/services/passport_validator.py`.
4. Inspect backend handling in `src/backend/BiometricIdentity.Api/Services/VerificationService.cs`.

## Workflow

1. Treat declared metadata and detected signals as separate concepts.
2. Keep strategy routing in the ML service and business policy in the backend.
3. Prefer adding a new strategy or component over branching deeper inside one validator.
4. If document signals change, update:
   - ML response shape if truly needed
   - backend service model
   - audit or review logic
   - tests
5. Use `ReviewRequired` for mismatches or uncertainty when a hard reject is not the right policy.

## Deliver

- a more extensible document-validation pipeline
- cleaner declared-vs-detected routing
- tests that protect the new document path

## Validate

- `/validate-document` still produces the expected response shape
- backend review and rejection rules still match document signals
- document-type additions do not break the current passport flow

## Required Result Format

- `status`: `complete` | `improved` | `blocked`
- `document_scope`: routing, parser, policy, or review change
- `verification`: commands run
- `remaining`: unresolved items or `none`

## Load References

- `src/ml-service/app/main.py`
- `src/ml-service/app/services/document_validation.py`
- `src/ml-service/app/services/passport_validator.py`
- `src/ml-service/app/services/passport_validation_components.py`
- `src/backend/BiometricIdentity.Api/Services/VerificationService.cs`
- `docs/improvement-backlog.md`

## Example Requests

- "Add support for a non-passport document family."
- "Route unsupported document types to review or rejection."
- "Keep document validation extensible without changing the API."
