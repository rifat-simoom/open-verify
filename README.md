# Biometric Identity Verification MVP

Developer-focused demo platform for validating whether an uploaded image looks like a real passport identity page before verifying whether the passport face matches a selfie.

This repository is intentionally limited to a portfolio/MVP use case:

- It stores uploaded images locally for development.
- It uses open-source OCR and computer-vision heuristics for passport validation.
- It does not implement bank-grade document authenticity, liveness, NFC, or anti-spoofing controls.
- It must be used with sample or synthetic test images only.

## Stack

- Backend: ASP.NET Core Web API
- Frontend: React + TypeScript + Vite
- Database: PostgreSQL
- ML service: Python FastAPI + InsightFace
- Deployment: Docker Compose

## Architecture

```text
[React UI]
    |
    | HTTP multipart upload
    v
[ASP.NET Core API]
    |
    | stores metadata + audit logs
    | stores uploaded files locally (dev only)
    | HTTP POST /validate-passport
    v
[FastAPI ML Service]
    |
    | detect MRZ region + OCR + checksum validation
    | reject suspicious uploads before face matching
    |
    | HTTP POST /match-faces
    v
[FastAPI ML Service]
    |
    | detect faces + generate embeddings + cosine similarity
    v
[Verification Result]

[ASP.NET Core API] <----> [PostgreSQL]
```

## Services

- `frontend`: UI for uploading a passport image and selfie, visualizing validation progress, and showing extracted fields plus final match outcome.
- `backend`: verification API, metadata persistence, audit logging, passport-validation orchestration, and ML-service orchestration.
- `ml-service`: passport validation with OpenCV + Tesseract OCR heuristics, then face detection and embedding comparison using InsightFace.
- `postgres`: database for verification requests, results, and audit logs.

## Data Model

- `VerificationRequest`: request metadata, stored filenames, status, timestamps, failure reason.
- `PassportValidationResult`: MRZ detection result, checksum status, issuing country, extracted fields, validation messages, and confidence score.
- `VerificationResult`: match decision, similarity score, confidence level, message.
- `AuditLog`: timestamped event trail for verification attempts.

## API Endpoints

- `POST /api/verifications`
  - Multipart form fields: `idDocument`, `selfie`
- `GET /api/verifications/{id}`
- `GET /api/verifications/{id}/result`
- `GET /health`

ML service:

- `POST /validate-passport`
- `POST /match-faces`
- `GET /health`

Swagger UI:

- `http://localhost:8080/swagger`

## Local Development

### Prerequisites

- .NET SDK 10
- Node.js 22+
- Python 3.11+ for the ML service runtime
- Docker + Docker Compose

### Run with Docker Compose

```bash
docker compose up --build
```

Endpoints after startup:

- Frontend: `http://localhost:3000`

Notes:

- The ML image preloads the InsightFace `buffalo_l` model during build.
- The ML image also installs `tesseract-ocr` for MRZ OCR.
- Uploaded files are stored in the `backend-storage` Docker volume for development only.
- The backend is not published to the host in `docker-compose.yml`; the frontend proxies `/api` to it over Docker's internal network.
- If you want direct host access to the backend or Swagger, add a temporary mapping such as `"8081:8080"` to the `backend` service and use `http://localhost:8081/swagger`.
- The ML service is not published to the host in `docker-compose.yml`; the backend calls it over Docker's internal network.
- If you want to inspect the ML API directly from your host, add a temporary mapping such as `"8001:8000"` and then open `http://localhost:8001/docs`.

### Run services manually

Backend:

```bash
dotnet run --project src/backend/BiometricIdentity.Api
```

Frontend:

```bash
cd src/frontend/biometric-identity-ui
npm install
npm run dev
```

ML service:

```bash
cd src/ml-service
sudo apt-get install -y tesseract-ocr
python3 -m venv .venv
source .venv/bin/activate
pip install -r requirements.txt -r requirements-dev.txt
uvicorn app.main:app --reload --port 8000
```

PostgreSQL:

```bash
docker run --rm -p 5432:5432 \
  -e POSTGRES_DB=biometric_identity \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=postgres \
  postgres:17-alpine
```

Compose note:

- `postgres` is not published to the host in `docker-compose.yml`, because the backend connects over the internal Docker network.
- If you need host access to the container database for local debugging, add a temporary mapping such as `"55432:5432"` instead of `5432:5432`.
- If you previously ran an older version of this project and hit a missing-table error such as `PassportValidationResults does not exist`, recreate the dev database once with `docker compose down -v` and then `docker compose up --build`.

## Example curl Commands

Create a verification:

```bash
curl -X POST http://localhost:3000/api/verifications \
  -F "idDocument=@/absolute/path/to/sample-id.png" \
  -F "selfie=@/absolute/path/to/sample-selfie.png"
```

Direct passport validation through the ML service:

```bash
curl -X POST http://localhost:8001/validate-passport \
  -F "idDocument=@/absolute/path/to/sample-passport.png"
```

Fetch request metadata:

```bash
curl http://localhost:3000/api/verifications/{verificationId}
```

Fetch verification result:

```bash
curl http://localhost:3000/api/verifications/{verificationId}/result
```

Call the face-matching ML endpoint directly:

```bash
curl -X POST http://localhost:8001/match-faces \
  -F "idDocument=@/absolute/path/to/sample-passport.png" \
  -F "selfie=@/absolute/path/to/sample-selfie.png"
```

## Passport Validation Rules

The Python service rejects the document upload when one or more of these checks fail:

- no plausible MRZ region is found near the bottom of the identity page
- OCR confidence is too low for reliable MRZ parsing
- MRZ text does not fit the ICAO TD3 passport structure
- MRZ checksum validation fails for passport number, birth date, or expiration date
- document dimensions are too small or aspect ratio is unrealistic for a passport page
- the image is blurry enough to undermine OCR reliability
- the issuing country code is outside the demo support set

Current issuing-country support:

- United Kingdom (`GBR`)
- Bangladesh (`BGD`)
- United States (`USA`)
- Canada (`CAN`)
- European Union passports via major EU member-state ICAO codes

Returned passport validation fields:

- `isLikelyPassport`
- `detectedCountry`
- `issuingCountryCode`
- `mrzDetected`
- `checksumValid`
- `confidenceScore`
- `validationMessages[]`
- extracted fields such as passport number, date of birth, expiry date, holder name, and raw MRZ text

## Testing

Backend tests:

```bash
dotnet test
```

ML tests:

```bash
cd src/ml-service
pytest
```

Frontend build check:

```bash
cd src/frontend/biometric-identity-ui
npm run build
```

## Security and Privacy Notes

- Local file storage is for development only.
- Production systems would require encryption at rest, strict retention policies, consent logging, authenticated access, malware scanning, and secret management.
- This demo does not attempt to bypass identity checks or simulate real-world verification assurance.
- Passport validation is heuristic and portfolio-oriented, not a substitute for real document forensics or regulated KYC controls.

## TODO / Next Steps

- NFC chip verification
- Hologram analysis
- Anti-spoofing
- Liveness detection
- Fraud scoring
- Document template matching
- Deepfake detection
- Stronger document authenticity and tamper checks
- Async queue-based processing
- Kubernetes deployment
- Observability and tracing
- CI/CD pipelines
- Stronger upload validation and rate limiting
- Data retention controls and encrypted blob/object storage
