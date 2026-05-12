from app.services.passport_validator import PassportValidatorService


def test_parser_handles_common_ocr_drift_in_bangladesh_passport_mrz() -> None:
    service = PassportValidatorService()

    parsed = service._parse_td3_passport_mrz(
        [
            "P<BGDRIENT<<MKRIFAT<KSIMOOM<KCHOWDHURY<<<<<<<".ljust(44, "<")[:44],
            "A147046057BG6D8911137M34060505975049114<<<<3",
        ]
    )

    assert parsed is not None
    assert parsed.detected_country == "Bangladesh"
    assert parsed.passport_number == "A14704605"
    assert parsed.birth_date == "1989-11-13"
    assert parsed.expiration_date == "2034-06-05"
    assert parsed.checksum_valid is True
