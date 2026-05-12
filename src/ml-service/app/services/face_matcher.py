from dataclasses import dataclass
from typing import Protocol


@dataclass(frozen=True)
class MatchOutcome:
    similarity_score: float
    is_match: bool
    message: str


class FaceDetectionError(Exception):
    pass


class MatcherUnavailableError(Exception):
    pass


class FaceMatcher(Protocol):
    """Stable contract for swapping face-match implementations without touching the API layer."""

    def match(self, id_document_bytes: bytes, selfie_bytes: bytes) -> MatchOutcome:
        ...


@dataclass(frozen=True)
class PassportValidationOutcome:
    is_likely_passport: bool
    detected_country: str | None
    issuing_country_code: str | None
    mrz_detected: bool
    checksum_valid: bool
    confidence_score: float
    validation_messages: list[str]
    document_type: str | None
    passport_number: str | None
    date_of_birth: str | None
    expiration_date: str | None
    holder_surname: str | None
    holder_given_names: str | None
    nationality_code: str | None
    raw_mrz: str | None


class PassportValidationError(Exception):
    pass


class PassportValidator(Protocol):
    """Current document-validation contract; a broader document strategy can replace this later."""

    def validate(self, id_document_bytes: bytes) -> PassportValidationOutcome:
        ...
