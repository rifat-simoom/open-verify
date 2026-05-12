from dataclasses import dataclass
import os


@dataclass(frozen=True)
class Settings:
    match_threshold: float = float(os.getenv("MATCH_THRESHOLD", "0.72"))
    model_name: str = os.getenv("INSIGHTFACE_MODEL_NAME", "buffalo_l")
    model_root: str = os.getenv("INSIGHTFACE_MODEL_ROOT", "/models")
    passport_confidence_threshold: float = float(os.getenv("PASSPORT_CONFIDENCE_THRESHOLD", "0.65"))
    passport_blur_threshold: float = float(os.getenv("PASSPORT_BLUR_THRESHOLD", "75.0"))
    passport_min_dimension: int = int(os.getenv("PASSPORT_MIN_DIMENSION", "500"))


settings = Settings()
