from app.services.document_validation import (
    DocumentValidationRequest,
    DocumentValidationService,
)
from app.services.face_matcher import PassportValidationError, PassportValidationOutcome


class StubStrategy:
    def __init__(self, supported_document_type: str, outcome: PassportValidationOutcome) -> None:
        self.supported_document_type = supported_document_type
        self.outcome = outcome
        self.calls: list[DocumentValidationRequest] = []

    def supports(self, document_type: str, country_code: str | None) -> bool:
        del country_code
        return document_type == self.supported_document_type

    def validate_document(self, request: DocumentValidationRequest) -> PassportValidationOutcome:
        self.calls.append(request)
        return self.outcome


def test_document_validation_service_routes_to_matching_strategy() -> None:
    passport_strategy = StubStrategy(
        "passport",
        PassportValidationOutcome(
            is_likely_passport=True,
            detected_country="United Kingdom",
            issuing_country_code="GBR",
            mrz_detected=True,
            checksum_valid=True,
            confidence_score=0.91,
            validation_messages=["Passport heuristics passed for this demo workflow."],
            document_type="P",
            passport_number="123456789",
            date_of_birth="1990-01-01",
            expiration_date="2030-01-01",
            holder_surname="DOE",
            holder_given_names="JANE",
            nationality_code="GBR",
            raw_mrz=None,
        ),
    )
    service = DocumentValidationService([passport_strategy])

    result = service.validate(
        DocumentValidationRequest(
            id_document_bytes=b"test",
            document_type="passport",
            country_code="gbr",
        )
    )

    assert result.is_likely_passport is True
    assert passport_strategy.calls[0].document_type == "passport"
    assert passport_strategy.calls[0].country_code == "GBR"


def test_document_validation_service_rejects_unsupported_document_type() -> None:
    service = DocumentValidationService([])

    try:
        service.validate(
            DocumentValidationRequest(
                id_document_bytes=b"test",
                document_type="driver_license",
            )
        )
    except PassportValidationError as exc:
        assert "driver_license" in str(exc)
    else:
        raise AssertionError("Expected unsupported document type to raise PassportValidationError.")
