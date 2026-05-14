---
name: react-frontend
description: "Implement, refactor, or verify changes in the React frontend. Use when work touches guided capture flow, request payload construction, result rendering, error handling, or frontend presentation of verification state."
compatibility: "Requires the frontend app under `src/frontend/biometric-identity-ui`."
---

# React Frontend

## Trigger On

- guided capture flow changes
- request payload or result rendering changes
- frontend error handling improvements
- UX changes related to verification steps

## Value

- keeps frontend behavior aligned with backend contracts
- makes document-capture flows clearer for users
- keeps result rendering explicit across success, failure, and review paths

## Do Not Use For

- backend persistence or service logic
- OCR or biometric implementation details

## Inputs

- frontend user flow to change
- API request and response fields
- states that must be rendered clearly

## Quick Start

1. Inspect `src/frontend/biometric-identity-ui/src/App.tsx`.
2. Inspect `src/frontend/biometric-identity-ui/src/App.css`.
3. Check the current backend response contracts before changing UI assumptions.

## Workflow

1. Start from the user flow, not component abstraction preference.
2. Keep the API payload explicit in the form submission code.
3. If backend status or response fields change, update:
   - TypeScript types
   - request payload
   - rendering branches
   - error messaging
4. Make review and rejection states visually distinct from success.
5. Validate with a production build after changes.

## Deliver

- a clearer guided capture or result experience
- frontend types aligned with backend contracts
- stable error handling for non-JSON or proxy failures

## Validate

- request payload matches backend expectations
- success, failure, and review states are all renderable
- `npm run build` passes in `src/frontend/biometric-identity-ui`

## Required Result Format

- `status`: `complete` | `improved` | `blocked`
- `frontend_scope`: flow, payload, or rendering changes
- `verification`: commands run
- `remaining`: unresolved items or `none`

## Load References

- `src/frontend/biometric-identity-ui/src/App.tsx`
- `src/frontend/biometric-identity-ui/src/App.css`
- `src/backend/BiometricIdentity.Api/Contracts/CreateVerificationResponse.cs`
- `src/backend/BiometricIdentity.Api/Contracts/VerificationRequestResponse.cs`

## Example Requests

- "Add a country and document-type guided capture flow."
- "Show review-required states more clearly."
- "Handle API contract changes in the result page."
