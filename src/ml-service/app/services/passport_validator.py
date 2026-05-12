from __future__ import annotations

from functools import cached_property

from app.config import settings
from app.services.document_validation import DocumentValidationRequest
from app.services.face_matcher import (
    MatcherUnavailableError,
    PassportValidationOutcome,
)
from app.services.passport_validation_components import (
    DocumentImageDecoder,
    MrzParseResult,
    MrzOcrReader,
    MrzRegionDetector,
    PassportDecisionEngine,
    PassportImageQualityAnalyzer,
    Td3PassportMrzParser,
)


class PassportValidatorService:
    """Passport-focused validation pipeline.

    The public contract stays passport-oriented for the current MVP, but the
    implementation is now decomposed so document-specific strategies can reuse
    quality, OCR, parsing, and policy pieces over time.
    """

    def __init__(self) -> None:
        self._confidence_threshold = settings.passport_confidence_threshold
        self._blur_threshold = settings.passport_blur_threshold
        self._min_dimension = settings.passport_min_dimension

    @cached_property
    def _runtime(self):
        try:
            import cv2  # type: ignore
            import numpy as np  # type: ignore
            import pytesseract  # type: ignore
        except ImportError as exc:
            raise MatcherUnavailableError(
                "Passport validation dependencies are not installed. Build the ML service image or install requirements first."
            ) from exc

        return {"cv2": cv2, "np": np, "pytesseract": pytesseract}

    @cached_property
    def _image_decoder(self) -> DocumentImageDecoder:
        return DocumentImageDecoder(self._runtime["cv2"], self._runtime["np"])

    @cached_property
    def _quality_analyzer(self) -> PassportImageQualityAnalyzer:
        return PassportImageQualityAnalyzer(
            self._runtime["cv2"],
            blur_threshold=self._blur_threshold,
            min_dimension=self._min_dimension,
        )

    @cached_property
    def _mrz_region_detector(self) -> MrzRegionDetector:
        return MrzRegionDetector(self._runtime["cv2"])

    @cached_property
    def _mrz_ocr_reader(self) -> MrzOcrReader:
        return MrzOcrReader(self._runtime["cv2"], self._runtime["pytesseract"])

    @cached_property
    def _mrz_parser(self) -> Td3PassportMrzParser:
        return Td3PassportMrzParser()

    @cached_property
    def _decision_engine(self) -> PassportDecisionEngine:
        return PassportDecisionEngine(self._confidence_threshold)

    def supports(self, document_type: str, country_code: str | None) -> bool:
        del country_code
        return document_type in {"passport", "travel_passport", "passport_identity_page"}

    def validate_document(self, request: DocumentValidationRequest) -> PassportValidationOutcome:
        return self.validate(request.id_document_bytes)

    def validate(self, id_document_bytes: bytes) -> PassportValidationOutcome:
        document = self._image_decoder.decode(id_document_bytes)
        quality = self._quality_analyzer.assess(document)

        mrz_crop = self._mrz_region_detector.detect(document.image)
        mrz_region_detected = mrz_crop is not None
        if not mrz_region_detected:
            mrz_crop = document.image[int(document.height * 0.62) :, :]

        mrz_extraction = self._mrz_ocr_reader.read(mrz_crop, mrz_region_detected)
        parse_result = self._mrz_parser.parse_td3_passport_mrz(mrz_extraction.lines)

        return self._decision_engine.build_outcome(
            document=document,
            quality=quality,
            mrz_extraction=mrz_extraction,
            parse_result=parse_result,
        )

    def _parse_td3_passport_mrz(self, lines: list[str]) -> MrzParseResult | None:
        return self._mrz_parser.parse_td3_passport_mrz(lines)
