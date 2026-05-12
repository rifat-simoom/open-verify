from __future__ import annotations

from dataclasses import dataclass
from typing import Any
import re

from app.services.face_matcher import PassportValidationError, PassportValidationOutcome


@dataclass(frozen=True)
class DecodedDocumentImage:
    image: Any
    height: int
    width: int


@dataclass(frozen=True)
class PassportImageQualityAssessment:
    min_dimension_ok: bool
    aspect_ratio_score: float
    blur_score: float
    blur_metric: float


@dataclass(frozen=True)
class MrzExtractionResult:
    lines: list[str]
    confidence: float
    region_detected: bool


@dataclass(frozen=True)
class MrzParseResult:
    document_type: str
    issuing_country_code: str
    detected_country: str | None
    passport_number: str
    birth_date: str
    expiration_date: str
    holder_surname: str | None
    holder_given_names: str | None
    nationality_code: str
    checksum_valid: bool
    raw_mrz: str


class DocumentImageDecoder:
    def __init__(self, cv2, np) -> None:
        self._cv2 = cv2
        self._np = np

    def decode(self, id_document_bytes: bytes) -> DecodedDocumentImage:
        image_array = self._np.frombuffer(id_document_bytes, dtype=self._np.uint8)
        image = self._cv2.imdecode(image_array, self._cv2.IMREAD_COLOR)
        if image is None:
            raise PassportValidationError("Uploaded ID document image could not be decoded.")

        height, width = image.shape[:2]
        return DecodedDocumentImage(image=image, height=height, width=width)


class PassportImageQualityAnalyzer:
    def __init__(self, cv2, blur_threshold: float, min_dimension: int) -> None:
        self._cv2 = cv2
        self._blur_threshold = blur_threshold
        self._min_dimension = min_dimension

    def assess(self, document: DecodedDocumentImage) -> PassportImageQualityAssessment:
        aspect_ratio = document.width / max(document.height, 1)
        aspect_ratio_score = 1.0 if 1.20 <= aspect_ratio <= 1.65 else 0.0

        grayscale = self._cv2.cvtColor(document.image, self._cv2.COLOR_BGR2GRAY)
        blur_metric = float(self._cv2.Laplacian(grayscale, self._cv2.CV_64F).var())
        blur_score = 1.0 if blur_metric >= self._blur_threshold else 0.0

        return PassportImageQualityAssessment(
            min_dimension_ok=min(document.height, document.width) >= self._min_dimension,
            aspect_ratio_score=aspect_ratio_score,
            blur_score=blur_score,
            blur_metric=blur_metric,
        )


class MrzRegionDetector:
    def __init__(self, cv2) -> None:
        self._cv2 = cv2

    def detect(self, image):
        width = image.shape[1]
        scale = 1100.0 / max(width, 1)
        resized = self._cv2.resize(image, None, fx=scale, fy=scale) if scale != 1.0 else image.copy()
        grayscale = self._cv2.cvtColor(resized, self._cv2.COLOR_BGR2GRAY)
        rect_kernel = self._cv2.getStructuringElement(self._cv2.MORPH_RECT, (25, 7))
        sq_kernel = self._cv2.getStructuringElement(self._cv2.MORPH_RECT, (21, 21))

        blackhat = self._cv2.morphologyEx(grayscale, self._cv2.MORPH_BLACKHAT, rect_kernel)
        gradient = self._cv2.Sobel(blackhat, ddepth=self._cv2.CV_32F, dx=1, dy=0, ksize=-1)
        gradient = self._cv2.convertScaleAbs(gradient)
        gradient = self._cv2.GaussianBlur(gradient, (3, 3), 0)
        gradient = self._cv2.morphologyEx(gradient, self._cv2.MORPH_CLOSE, rect_kernel)
        _, threshold = self._cv2.threshold(gradient, 0, 255, self._cv2.THRESH_BINARY | self._cv2.THRESH_OTSU)
        threshold = self._cv2.morphologyEx(threshold, self._cv2.MORPH_CLOSE, sq_kernel)
        threshold = self._cv2.erode(threshold, None, iterations=2)
        threshold = self._cv2.dilate(threshold, None, iterations=2)

        contours, _ = self._cv2.findContours(threshold, self._cv2.RETR_EXTERNAL, self._cv2.CHAIN_APPROX_SIMPLE)
        candidates: list[tuple[float, tuple[int, int, int, int]]] = []
        image_height, image_width = threshold.shape[:2]

        for contour in contours:
            x, y, w, h = self._cv2.boundingRect(contour)
            if y < image_height * 0.45:
                continue
            if w < image_width * 0.45:
                continue
            if h < image_height * 0.06 or h > image_height * 0.32:
                continue

            aspect_ratio = w / max(h, 1)
            if aspect_ratio < 5.0:
                continue

            coverage = (w * h) / max(image_height * image_width, 1)
            candidates.append((coverage, (x, y, w, h)))

        if not candidates:
            return None

        _, (x, y, w, h) = max(candidates, key=lambda item: item[0])
        padding_x = int(w * 0.03)
        padding_y = int(h * 0.25)
        x1 = max(x - padding_x, 0)
        y1 = max(y - padding_y, 0)
        x2 = min(x + w + padding_x, image_width)
        y2 = min(y + h + padding_y, image_height)
        return resized[y1:y2, x1:x2]


class MrzOcrReader:
    def __init__(self, cv2, pytesseract) -> None:
        self._cv2 = cv2
        self._pytesseract = pytesseract

    def read(self, mrz_crop, region_detected: bool) -> MrzExtractionResult:
        grayscale = self._cv2.cvtColor(mrz_crop, self._cv2.COLOR_BGR2GRAY)
        grayscale = self._cv2.resize(grayscale, None, fx=2.5, fy=2.5, interpolation=self._cv2.INTER_CUBIC)
        _, threshold = self._cv2.threshold(
            grayscale, 0, 255, self._cv2.THRESH_BINARY | self._cv2.THRESH_OTSU
        )

        config = (
            "--oem 3 --psm 6 "
            "-c tessedit_char_whitelist=ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789<"
        )

        data = self._pytesseract.image_to_data(
            threshold, config=config, output_type=self._pytesseract.Output.DICT
        )
        text = self._pytesseract.image_to_string(threshold, config=config)

        confidences = [
            float(confidence)
            for confidence in data.get("conf", [])
            if confidence not in {"-1", ""} and float(confidence) >= 0
        ]
        mean_confidence = sum(confidences) / len(confidences) if confidences else 0.0

        lines = []
        for raw_line in text.splitlines():
            normalized = re.sub(r"[^A-Z0-9<]", "", raw_line.upper())
            if len(normalized) >= 30:
                lines.append(normalized)

        if len(lines) > 2:
            lines = sorted(lines, key=len, reverse=True)[:2]

        return MrzExtractionResult(
            lines=self._normalize_ocr_lines(lines),
            confidence=mean_confidence,
            region_detected=region_detected,
        )

    def _normalize_ocr_lines(self, lines: list[str]) -> list[str]:
        if len(lines) == 2 and not lines[0].startswith("P<") and lines[1].startswith("P<"):
            lines = [lines[1], lines[0]]

        normalized_lines: list[str] = []
        for index, line in enumerate(lines):
            if index == 1:
                normalized_lines.append(self._normalize_second_mrz_line(line))
            else:
                normalized_lines.append(line[:44].ljust(44, "<"))

        return normalized_lines

    @staticmethod
    def _normalize_second_mrz_line(line: str) -> str:
        if len(line) >= 44:
            return line[:44]

        return line.ljust(44, "<")


class Td3PassportMrzParser:
    def parse_td3_passport_mrz(self, lines: list[str]) -> MrzParseResult | None:
        if len(lines) != 2:
            return None

        line1, line2 = lines
        if len(line1) != 44 or len(line2) < 43:
            return None
        if not line1.startswith("P<"):
            return None
        if not re.fullmatch(r"[A-Z0-9<]{44}", line1):
            return None
        if not re.fullmatch(r"[A-Z0-9<]{43,44}", line2):
            return None

        normalized_line2 = self._repair_and_normalize_second_line(line2)
        if normalized_line2 is None:
            return None

        issuing_country_code = line1[2:5]
        document_type = line1[0]
        names_field = line1[5:]
        passport_number = normalized_line2[0:9]
        passport_number_check = normalized_line2[9]
        nationality_code = normalized_line2[10:13]
        birth_date = normalized_line2[13:19]
        birth_check = normalized_line2[19]
        expiration_date = normalized_line2[21:27]
        expiration_check = normalized_line2[27]

        if not (birth_date.isdigit() and expiration_date.isdigit()):
            return None

        checksum_valid = all(
            [
                self._validate_checksum(passport_number, passport_number_check),
                self._validate_checksum(birth_date, birth_check),
                self._validate_checksum(expiration_date, expiration_check),
            ]
        )

        surname, given_names = self._parse_names(names_field)

        return MrzParseResult(
            document_type=document_type,
            issuing_country_code=issuing_country_code,
            detected_country=self._detect_country(issuing_country_code),
            passport_number=passport_number.replace("<", ""),
            birth_date=self._format_mrz_date(birth_date),
            expiration_date=self._format_mrz_date(expiration_date),
            holder_surname=surname,
            holder_given_names=given_names,
            nationality_code=nationality_code.replace("<", ""),
            checksum_valid=checksum_valid,
            raw_mrz=f"{line1}\n{normalized_line2}",
        )

    def _repair_and_normalize_second_line(self, line: str) -> str | None:
        candidates = self._generate_second_line_candidates(line)
        for candidate in candidates:
            normalized = self._normalize_second_line_fields(candidate)
            if normalized is None:
                continue

            passport_number = normalized[0:9]
            passport_number_check = normalized[9]
            nationality_code = normalized[10:13]
            birth_date = normalized[13:19]
            birth_check = normalized[19]
            sex = normalized[20]
            expiration_date = normalized[21:27]
            expiration_check = normalized[27]

            if nationality_code not in self._supported_country_codes():
                continue
            if sex not in {"M", "F", "X", "<"}:
                continue
            if not (birth_date.isdigit() and expiration_date.isdigit()):
                continue
            if not all(
                [
                    self._validate_checksum(passport_number, passport_number_check),
                    self._validate_checksum(birth_date, birth_check),
                    self._validate_checksum(expiration_date, expiration_check),
                ]
            ):
                continue

            return normalized

        return None

    def _generate_second_line_candidates(self, line: str) -> list[str]:
        padded = line.ljust(44, "<")[:44]
        candidates = [padded]

        original = line[:44]
        for index in range(max(0, len(original) - 6)):
            if 10 <= index <= 15:
                candidates.append((original[:index] + original[index + 1 :]).ljust(44, "<")[:44])

        return list(dict.fromkeys(candidates))

    def _normalize_second_line_fields(self, line: str) -> str | None:
        if len(line) != 44:
            return None

        chars = list(line)
        for index in [9, 13, 14, 15, 16, 17, 18, 19, 21, 22, 23, 24, 25, 26, 27]:
            chars[index] = self._normalize_digit_character(chars[index])

        for index in [10, 11, 12]:
            chars[index] = self._normalize_alpha_character(chars[index])

        chars[20] = {"K": "M", "H": "M"}.get(chars[20], chars[20])
        return "".join(chars)

    @staticmethod
    def _validate_checksum(value: str, check_digit: str) -> bool:
        if not check_digit.isdigit():
            return False

        total = 0
        weights = (7, 3, 1)
        for index, character in enumerate(value):
            total += Td3PassportMrzParser._mrz_character_value(character) * weights[index % 3]
        return total % 10 == int(check_digit)

    @staticmethod
    def _mrz_character_value(character: str) -> int:
        if character.isdigit():
            return int(character)
        if "A" <= character <= "Z":
            return ord(character) - 55
        if character == "<":
            return 0
        return 0

    @staticmethod
    def _parse_names(names_field: str) -> tuple[str | None, str | None]:
        parts = names_field.split("<<", 1)
        surname = parts[0].replace("<", " ").strip() or None
        given_names = parts[1].replace("<", " ").strip() if len(parts) > 1 else None
        return surname, given_names or None

    @staticmethod
    def _format_mrz_date(value: str) -> str:
        if int(value[0:2]) < 40:
            return f"20{value[0:2]}-{value[2:4]}-{value[4:6]}"

        return f"19{value[0:2]}-{value[2:4]}-{value[4:6]}"

    @staticmethod
    def _detect_country(code: str) -> str | None:
        supported = {
            "GBR": "United Kingdom",
            "BGD": "Bangladesh",
            "USA": "United States",
            "CAN": "Canada",
            "AUT": "European Union - Austria",
            "BEL": "European Union - Belgium",
            "BGR": "European Union - Bulgaria",
            "HRV": "European Union - Croatia",
            "CYP": "European Union - Cyprus",
            "CZE": "European Union - Czech Republic",
            "DNK": "European Union - Denmark",
            "EST": "European Union - Estonia",
            "FIN": "European Union - Finland",
            "FRA": "European Union - France",
            "DEU": "European Union - Germany",
            "GRC": "European Union - Greece",
            "HUN": "European Union - Hungary",
            "IRL": "European Union - Ireland",
            "ITA": "European Union - Italy",
            "LVA": "European Union - Latvia",
            "LTU": "European Union - Lithuania",
            "LUX": "European Union - Luxembourg",
            "MLT": "European Union - Malta",
            "NLD": "European Union - Netherlands",
            "POL": "European Union - Poland",
            "PRT": "European Union - Portugal",
            "ROU": "European Union - Romania",
            "SVK": "European Union - Slovakia",
            "SVN": "European Union - Slovenia",
            "ESP": "European Union - Spain",
            "SWE": "European Union - Sweden",
        }
        return supported.get(code)

    @staticmethod
    def _supported_country_codes() -> set[str]:
        return {
            "GBR", "BGD", "USA", "CAN", "AUT", "BEL", "BGR", "HRV", "CYP", "CZE",
            "DNK", "EST", "FIN", "FRA", "DEU", "GRC", "HUN", "IRL", "ITA", "LVA",
            "LTU", "LUX", "MLT", "NLD", "POL", "PRT", "ROU", "SVK", "SVN", "ESP", "SWE",
        }

    @staticmethod
    def _normalize_alpha_character(character: str) -> str:
        return {
            "0": "O",
            "1": "I",
            "2": "Z",
            "5": "S",
            "6": "G",
            "8": "B",
        }.get(character, character)

    @staticmethod
    def _normalize_digit_character(character: str) -> str:
        return {
            "O": "0",
            "Q": "0",
            "D": "0",
            "U": "0",
            "I": "1",
            "L": "1",
            "Z": "2",
            "S": "5",
            "B": "8",
        }.get(character, character)


class PassportDecisionEngine:
    def __init__(self, confidence_threshold: float) -> None:
        self._confidence_threshold = confidence_threshold

    def build_outcome(
        self,
        document: DecodedDocumentImage,
        quality: PassportImageQualityAssessment,
        mrz_extraction: MrzExtractionResult,
        parse_result: MrzParseResult | None,
    ) -> PassportValidationOutcome:
        validation_messages: list[str] = []

        if not quality.min_dimension_ok:
            validation_messages.append("Document dimensions are too small for reliable passport validation.")

        if quality.aspect_ratio_score == 0.0:
            validation_messages.append("Document dimensions are unrealistic for a passport identity page.")

        if quality.blur_score == 0.0:
            validation_messages.append(
                f"Image appears blurry for OCR processing (variance={quality.blur_metric:.2f})."
            )

        mrz_detected = mrz_extraction.region_detected or parse_result is not None or len(mrz_extraction.lines) >= 2
        if not mrz_detected:
            validation_messages.append("No MRZ candidate was found near the bottom of the document.")

        ocr_score = min(max(mrz_extraction.confidence / 85.0, 0.0), 1.0)
        if mrz_extraction.confidence < 40 and parse_result is None:
            validation_messages.append(
                f"OCR confidence is too low for reliable MRZ parsing ({mrz_extraction.confidence:.2f})."
            )

        if parse_result is None:
            validation_messages.append("MRZ text does not satisfy ICAO TD3 passport formatting rules.")

        checksum_valid = parse_result.checksum_valid if parse_result else False
        if parse_result and not checksum_valid:
            validation_messages.append("MRZ checksum validation failed for one or more key passport fields.")

        country_supported = parse_result is not None and parse_result.detected_country is not None
        if parse_result and not country_supported:
            validation_messages.append(
                f"Issuing country code '{parse_result.issuing_country_code}' is outside the demo support set."
            )

        if parse_result and parse_result.detected_country:
            validation_messages.append(f"Detected issuing country: {parse_result.detected_country}.")

        layout_score = 1.0 if mrz_detected and parse_result is not None else 0.0
        confidence_score = round(
            (quality.aspect_ratio_score * 0.18)
            + (quality.blur_score * 0.12)
            + (layout_score * 0.25)
            + (ocr_score * 0.20)
            + (1.0 if checksum_valid else 0.0) * 0.25,
            4,
        )

        is_likely_passport = bool(
            document.height > 0
            and document.width > 0
            and mrz_detected
            and parse_result is not None
            and checksum_valid
            and country_supported
            and confidence_score >= self._confidence_threshold
            and quality.blur_score > 0.0
            and quality.aspect_ratio_score > 0.0
            and (mrz_extraction.confidence >= 40 or checksum_valid)
        )

        if is_likely_passport:
            validation_messages.insert(0, "Passport heuristics passed for this demo workflow.")
        else:
            validation_messages.insert(0, "Document failed passport validation heuristics.")

        return PassportValidationOutcome(
            is_likely_passport=is_likely_passport,
            detected_country=parse_result.detected_country if parse_result else None,
            issuing_country_code=parse_result.issuing_country_code if parse_result else None,
            mrz_detected=mrz_detected,
            checksum_valid=checksum_valid,
            confidence_score=confidence_score,
            validation_messages=validation_messages,
            document_type=parse_result.document_type if parse_result else None,
            passport_number=parse_result.passport_number if parse_result else None,
            date_of_birth=parse_result.birth_date if parse_result else None,
            expiration_date=parse_result.expiration_date if parse_result else None,
            holder_surname=parse_result.holder_surname if parse_result else None,
            holder_given_names=parse_result.holder_given_names if parse_result else None,
            nationality_code=parse_result.nationality_code if parse_result else None,
            raw_mrz=parse_result.raw_mrz if parse_result else "\n".join(mrz_extraction.lines) if mrz_extraction.lines else None,
        )
