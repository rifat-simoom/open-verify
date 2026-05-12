# Improvement Backlog

This backlog is intentionally focused on changes that improve the system without forcing major API rewrites. The guiding rule is to keep public contracts stable and make most future work an internal implementation swap or extension.

## Architecture

- Generalize `validate-passport` into a document-validation pipeline with explicit `countryCode` and `documentType` inputs while preserving backward compatibility during migration.
- Introduce document-validation strategies such as `PassportValidationStrategy`, `NationalIdValidationStrategy`, and `DrivingLicenseValidationStrategy`.
- Split the current passport validator into smaller components such as a document quality checker, document classifier, MRZ region detector, OCR reader, parser, checksum validator, and decision engine.
- Add a normalized `validation signals` object so new checks can be added without changing result consumers.
- Version ML components and policy thresholds in persisted results for traceability and offline comparison.

## Backend

- Refactor `VerificationService` into explicit workflow steps so new checks such as liveness or fraud scoring can be inserted without rewriting orchestration.
- Add a `review_required` status for borderline or mismatched cases instead of forcing pass or fail.
- Store raw ML signal payloads in a structured JSON column for debugging and replay.
- Replace ad hoc schema bootstrap logic with proper EF Core migrations.

## ML / OCR

- Add document-type classification to reject obvious non-ID uploads before document-specific parsing begins.
- Add country and template-family routing so validation logic can be tuned per document family.
- Add VIZ OCR and MRZ-to-VIZ consistency checks.
- Add front/back support for document types that require both sides.
- Introduce passive anti-spoofing and capture-quality heuristics for selfies.

## Frontend

- Replace blind document upload with a guided flow driven by country selection, document-type selection, document-specific capture instructions, and side-specific upload steps when required.
- Show step-by-step validation progress rather than one combined status jump.
- Add clearer separation between validation signals, final decision, and biometric match result.

## Testing

- Add fixture-based tests per supported country and document type.
- Add regression tests for OCR drift and known MRZ edge cases.
- Add contract tests to ensure backend-to-ML payloads stay compatible.
- Add golden-sample tests for frontend rendering of rejection and review states.

## Operations

- Add structured logging with per-step correlation IDs.
- Add model/config version reporting in health endpoints.
- Add CI for backend tests, ML tests, frontend build, and container build verification.
- Add benchmark scripts for threshold tuning against sample datasets.
