from pydantic import BaseModel, Field


class FaceMatchResponse(BaseModel):
    similarityScore: float = Field(..., ge=0.0, le=1.0)
    isMatch: bool
    message: str


class PassportValidationResponse(BaseModel):
    isLikelyPassport: bool
    detectedCountry: str | None = None
    issuingCountryCode: str | None = None
    mrzDetected: bool
    checksumValid: bool
    confidenceScore: float = Field(..., ge=0.0, le=1.0)
    validationMessages: list[str]
    documentType: str | None = None
    passportNumber: str | None = None
    dateOfBirth: str | None = None
    expirationDate: str | None = None
    holderSurname: str | None = None
    holderGivenNames: str | None = None
    nationalityCode: str | None = None
    rawMrz: str | None = None


class ErrorResponse(BaseModel):
    message: str
