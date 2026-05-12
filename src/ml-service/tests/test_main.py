from fastapi.testclient import TestClient

from app.main import app, get_document_validator, get_face_matcher, get_passport_validator
from app.services.document_validation import DocumentValidationRequest
from app.services.face_matcher import (
    FaceDetectionError,
    MatchOutcome,
    PassportValidationOutcome,
)


class StubMatcher:
    def __init__(self, should_fail: bool = False) -> None:
        self.should_fail = should_fail

    def match(self, id_document_bytes: bytes, selfie_bytes: bytes) -> MatchOutcome:
        if self.should_fail:
            raise FaceDetectionError("No face found in the uploaded selfie image.")

        return MatchOutcome(
            similarity_score=0.88,
            is_match=True,
            message="Face comparison matched using test stub.",
        )


class StubPassportValidator:
    def __init__(self, is_valid: bool = True) -> None:
        self.is_valid = is_valid

    def validate(self, id_document_bytes: bytes) -> PassportValidationOutcome:
        return PassportValidationOutcome(
            is_likely_passport=self.is_valid,
            detected_country="United Kingdom" if self.is_valid else None,
            issuing_country_code="GBR" if self.is_valid else None,
            mrz_detected=self.is_valid,
            checksum_valid=self.is_valid,
            confidence_score=0.91 if self.is_valid else 0.12,
            validation_messages=[
                "Passport heuristics passed for this demo workflow."
                if self.is_valid
                else "Document failed passport validation heuristics."
            ],
            document_type="P" if self.is_valid else None,
            passport_number="123456789" if self.is_valid else None,
            date_of_birth="1990-01-01" if self.is_valid else None,
            expiration_date="2030-01-01" if self.is_valid else None,
            holder_surname="DOE" if self.is_valid else None,
            holder_given_names="JANE" if self.is_valid else None,
            nationality_code="GBR" if self.is_valid else None,
            raw_mrz="P<GBRDOE<<JANE<<<<<<<<<<<<<<<<<<<<<<<<<<<<\n1234567897GBR9001012F3001019<<<<<<<<<<<<<<00"
            if self.is_valid
            else None,
        )


class StubDocumentValidator:
    def validate(self, request: DocumentValidationRequest) -> PassportValidationOutcome:
        assert request.document_type == "passport"
        assert request.country_code == "GBR"

        return PassportValidationOutcome(
            is_likely_passport=True,
            detected_country="United Kingdom",
            issuing_country_code="GBR",
            mrz_detected=True,
            checksum_valid=True,
            confidence_score=0.92,
            validation_messages=["Passport heuristics passed for this demo workflow."],
            document_type="P",
            passport_number="123456789",
            date_of_birth="1990-01-01",
            expiration_date="2030-01-01",
            holder_surname="DOE",
            holder_given_names="JANE",
            nationality_code="GBR",
            raw_mrz="P<GBRDOE<<JANE<<<<<<<<<<<<<<<<<<<<<<<<<<<<\n1234567897GBR9001012F3001019<<<<<<<<<<<<<<00",
        )


def test_match_faces_returns_expected_shape() -> None:
    app.dependency_overrides[get_face_matcher] = lambda: StubMatcher()
    client = TestClient(app)

    response = client.post(
        "/match-faces",
        files={
            "idDocument": ("id.png", b"id-bytes", "image/png"),
            "selfie": ("selfie.png", b"selfie-bytes", "image/png"),
        },
    )

    assert response.status_code == 200
    assert response.json() == {
        "similarityScore": 0.88,
        "isMatch": True,
        "message": "Face comparison matched using test stub.",
    }

    app.dependency_overrides.clear()


def test_match_faces_returns_clear_error_when_face_missing() -> None:
    app.dependency_overrides[get_face_matcher] = lambda: StubMatcher(should_fail=True)
    client = TestClient(app)

    response = client.post(
        "/match-faces",
        files={
            "idDocument": ("id.png", b"id-bytes", "image/png"),
            "selfie": ("selfie.png", b"selfie-bytes", "image/png"),
        },
    )

    assert response.status_code == 422
    assert response.json() == {
        "detail": {"message": "No face found in the uploaded selfie image."}
    }

    app.dependency_overrides.clear()


def test_validate_passport_returns_expected_shape() -> None:
    app.dependency_overrides[get_passport_validator] = lambda: StubPassportValidator()
    client = TestClient(app)

    response = client.post(
        "/validate-passport",
        files={"idDocument": ("passport.png", b"id-bytes", "image/png")},
    )

    assert response.status_code == 200
    assert response.json() == {
        "isLikelyPassport": True,
        "detectedCountry": "United Kingdom",
        "issuingCountryCode": "GBR",
        "mrzDetected": True,
        "checksumValid": True,
        "confidenceScore": 0.91,
        "validationMessages": ["Passport heuristics passed for this demo workflow."],
        "documentType": "P",
        "passportNumber": "123456789",
        "dateOfBirth": "1990-01-01",
        "expirationDate": "2030-01-01",
        "holderSurname": "DOE",
        "holderGivenNames": "JANE",
        "nationalityCode": "GBR",
        "rawMrz": "P<GBRDOE<<JANE<<<<<<<<<<<<<<<<<<<<<<<<<<<<\n1234567897GBR9001012F3001019<<<<<<<<<<<<<<00",
    }

    app.dependency_overrides.clear()


def test_validate_document_routes_using_declared_document_type() -> None:
    app.dependency_overrides[get_document_validator] = lambda: StubDocumentValidator()
    client = TestClient(app)

    response = client.post(
        "/validate-document",
        data={"documentType": "passport", "countryCode": "GBR"},
        files={"idDocument": ("passport.png", b"id-bytes", "image/png")},
    )

    assert response.status_code == 200
    assert response.json()["isLikelyPassport"] is True
    assert response.json()["issuingCountryCode"] == "GBR"

    app.dependency_overrides.clear()
