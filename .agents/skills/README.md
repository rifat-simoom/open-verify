# Repo Skills

This folder contains repo-local agent skills for the biometric identity verification project.

The intent is to give an AI coding agent reusable, repo-specific operating guidance across:

- .NET backend work
- Python ML/OCR work
- React frontend work
- Docker Compose local runtime work
- end-to-end verification workflow changes

These skills are intentionally narrower than a company-wide engineering framework. They are designed around the actual service boundaries, contracts, and verification commands in this repository.

## Current Skills

- `repo-architecture`
- `verification-flow`
- `dotnet-backend`
- `python-ml-service`
- `react-frontend`
- `document-validation`
- `testing-strategy`
- `docker-compose-dev`

## Design Principles

- Keep public API and service contracts stable where possible.
- Prefer small implementation seams over large rewrites.
- Validate changes in the narrowest relevant service first, then at the broader integration level.
- Treat documentation, tests, and runtime verification as part of the change.
