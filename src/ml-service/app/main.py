from functools import lru_cache

from fastapi import Depends, FastAPI, File, Form, HTTPException, UploadFile, status

from app.schemas import ErrorResponse, FaceMatchResponse, PassportValidationResponse
from app.services.document_validation import DocumentValidationRequest, DocumentValidationService
from app.services.face_matcher import (
    FaceDetectionError,
    MatcherUnavailableError,
    PassportValidationOutcome,
    PassportValidationError,
)
from app.services.insightface_matcher import InsightFaceMatcher
from app.services.passport_validator import PassportValidatorService

app = FastAPI(
    title="Biometric Identity ML Service",
    version="1.0.0",
    description=(
        "Demo face matching service for comparing an uploaded ID document face with a selfie. "
        "Use only synthetic or test images."
    ),
)


@lru_cache
def get_face_matcher() -> InsightFaceMatcher:
    return InsightFaceMatcher()


@lru_cache
def get_passport_validator() -> PassportValidatorService:
    return PassportValidatorService()


@lru_cache
def get_document_validator() -> DocumentValidationService:
    return DocumentValidationService([get_passport_validator()])


@app.get("/health")
async def health() -> dict[str, str]:
    return {"status": "ok"}


@app.post(
    "/match-faces",
    response_model=FaceMatchResponse,
    responses={
        422: {"model": ErrorResponse},
        503: {"model": ErrorResponse},
    },
)
async def match_faces(
    idDocument: UploadFile = File(...),
    selfie: UploadFile = File(...),
    matcher: InsightFaceMatcher = Depends(get_face_matcher),
) -> FaceMatchResponse:
    try:
        outcome = matcher.match(await idDocument.read(), await selfie.read())
    except FaceDetectionError as exc:
        raise HTTPException(
            status_code=status.HTTP_422_UNPROCESSABLE_ENTITY,
            detail={"message": str(exc)},
        ) from exc
    except MatcherUnavailableError as exc:
        raise HTTPException(
            status_code=status.HTTP_503_SERVICE_UNAVAILABLE,
            detail={"message": str(exc)},
        ) from exc

    return FaceMatchResponse(
        similarityScore=outcome.similarity_score,
        isMatch=outcome.is_match,
        message=outcome.message,
    )


@app.post(
    "/validate-passport",
    response_model=PassportValidationResponse,
    responses={
        422: {"model": ErrorResponse},
        503: {"model": ErrorResponse},
    },
)
async def validate_passport(
    idDocument: UploadFile = File(...),
    validator: PassportValidatorService = Depends(get_passport_validator),
) -> PassportValidationResponse:
    try:
        outcome = validator.validate(await idDocument.read())
    except PassportValidationError as exc:
        raise HTTPException(
            status_code=status.HTTP_422_UNPROCESSABLE_ENTITY,
            detail={"message": str(exc)},
        ) from exc
    except MatcherUnavailableError as exc:
        raise HTTPException(
            status_code=status.HTTP_503_SERVICE_UNAVAILABLE,
            detail={"message": str(exc)},
        ) from exc

    return _build_passport_validation_response(outcome)


@app.post(
    "/validate-document",
    response_model=PassportValidationResponse,
    responses={
        422: {"model": ErrorResponse},
        503: {"model": ErrorResponse},
    },
)
async def validate_document(
    idDocument: UploadFile = File(...),
    documentType: str = Form(...),
    countryCode: str | None = Form(None),
    validator: DocumentValidationService = Depends(get_document_validator),
) -> PassportValidationResponse:
    try:
        outcome = validator.validate(
            DocumentValidationRequest(
                id_document_bytes=await idDocument.read(),
                document_type=documentType,
                country_code=countryCode,
            )
        )
    except PassportValidationError as exc:
        raise HTTPException(
            status_code=status.HTTP_422_UNPROCESSABLE_ENTITY,
            detail={"message": str(exc)},
        ) from exc
    except MatcherUnavailableError as exc:
        raise HTTPException(
            status_code=status.HTTP_503_SERVICE_UNAVAILABLE,
            detail={"message": str(exc)},
        ) from exc

    return _build_passport_validation_response(outcome)


def _build_passport_validation_response(outcome: PassportValidationOutcome) -> PassportValidationResponse:
    return PassportValidationResponse(
        isLikelyPassport=outcome.is_likely_passport,
        detectedCountry=outcome.detected_country,
        issuingCountryCode=outcome.issuing_country_code,
        mrzDetected=outcome.mrz_detected,
        checksumValid=outcome.checksum_valid,
        confidenceScore=outcome.confidence_score,
        validationMessages=outcome.validation_messages,
        documentType=outcome.document_type,
        passportNumber=outcome.passport_number,
        dateOfBirth=outcome.date_of_birth,
        expirationDate=outcome.expiration_date,
        holderSurname=outcome.holder_surname,
        holderGivenNames=outcome.holder_given_names,
        nationalityCode=outcome.nationality_code,
        rawMrz=outcome.raw_mrz,
    )
