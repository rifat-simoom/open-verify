from __future__ import annotations

from dataclasses import dataclass
from typing import Protocol, Sequence

from app.services.face_matcher import PassportValidationError, PassportValidationOutcome


@dataclass(frozen=True)
class DocumentValidationRequest:
    id_document_bytes: bytes
    document_type: str
    country_code: str | None = None


class DocumentValidationStrategy(Protocol):
    def supports(self, document_type: str, country_code: str | None) -> bool:
        ...

    def validate_document(self, request: DocumentValidationRequest) -> PassportValidationOutcome:
        ...


class DocumentValidationService:
    def __init__(self, strategies: Sequence[DocumentValidationStrategy]) -> None:
        self._strategies = tuple(strategies)

    def validate(self, request: DocumentValidationRequest) -> PassportValidationOutcome:
        normalized_document_type = request.document_type.strip().lower()
        normalized_country_code = request.country_code.strip().upper() if request.country_code else None
        normalized_request = DocumentValidationRequest(
            id_document_bytes=request.id_document_bytes,
            document_type=normalized_document_type,
            country_code=normalized_country_code,
        )

        for strategy in self._strategies:
            if strategy.supports(normalized_document_type, normalized_country_code):
                return strategy.validate_document(normalized_request)

        raise PassportValidationError(
            f"Document type '{request.document_type}' is not supported in this demo workflow."
        )
