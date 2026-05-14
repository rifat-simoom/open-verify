---
name: python-ml-service
description: "Implement, refactor, or verify changes in the FastAPI ML/OCR service. Use when work touches document validation, OCR, MRZ parsing, face matching, ML service endpoints, or ML-facing tests."
compatibility: "Requires the Python ML service under `src/ml-service` and its test environment."
---

# Python ML Service

## Trigger On

- FastAPI endpoint changes
- OCR or MRZ parsing changes
- document-validation routing changes
- face matching changes
- ML service tests or requirements changes

## Value

- keeps inference logic and signal extraction inside the ML service
- separates API transport from reusable validation components
- makes model and OCR behavior easier to test independently

## Do Not Use For

- backend workflow-only changes
- frontend-only UX changes

## Inputs

- target endpoint
- expected request and response contract
- validator or matcher behavior to change
- regression examples or failing OCR cases

## Quick Start

1. Inspect `src/ml-service/app/main.py`.
2. Inspect the targeted service under `src/ml-service/app/services/`.
3. Inspect the nearest ML tests under `src/ml-service/tests/`.
4. Check `src/ml-service/requirements.txt` if a new dependency is needed.

## Workflow

1. Keep endpoint contracts stable when possible.
2. Prefer adding or swapping components behind the router or validator instead of expanding one large class.
3. For document validation, separate:
   - routing
   - image quality
   - OCR extraction
   - MRZ parsing
   - decision policy
4. Add regression tests for OCR drift or parser edge cases.
5. If a new dependency is introduced, keep it explicit in requirements and ensure tests still run in the project venv.

## Deliver

- ML service code with clearer seams for future model or rule changes
- route and parser coverage for changed behavior
- dependency declarations that match runtime needs

## Validate

- FastAPI endpoints still serialize the expected shape
- parser changes have regression tests
- `.venv-test/bin/pytest` passes in `src/ml-service`

## Required Result Format

- `status`: `complete` | `improved` | `blocked`
- `ml_scope`: endpoint, validator, matcher, or parser changes
- `verification`: commands run
- `remaining`: unresolved items or `none`

## Load References

- `src/ml-service/app/main.py`
- `src/ml-service/app/services/document_validation.py`
- `src/ml-service/app/services/passport_validator.py`
- `src/ml-service/app/services/passport_validation_components.py`
- `src/ml-service/app/services/insightface_matcher.py`
- `src/ml-service/tests/`
- `docs/ml-service-models.md`

## Example Requests

- "Add a new document-validation strategy."
- "Fix MRZ OCR drift for a specific country."
- "Refactor the ML service without changing the backend contract."
