from __future__ import annotations

from functools import cached_property
import math

from app.config import settings
from app.services.face_matcher import (
    FaceDetectionError,
    MatchOutcome,
    MatcherUnavailableError,
)


class InsightFaceMatcher:
    """InsightFace adapter kept behind a small interface so the recognition model can change later."""

    def __init__(self) -> None:
        self._threshold = settings.match_threshold

    @cached_property
    def _runtime(self):
        try:
            import cv2  # type: ignore
            import numpy as np  # type: ignore
            from insightface.app import FaceAnalysis  # type: ignore
        except ImportError as exc:
            raise MatcherUnavailableError(
                "InsightFace dependencies are not installed. Build the ML service image or install requirements first."
            ) from exc

        face_analysis = FaceAnalysis(
            name=settings.model_name,
            root=settings.model_root,
            providers=["CPUExecutionProvider"],
        )
        face_analysis.prepare(ctx_id=-1, det_size=(640, 640))
        return {"cv2": cv2, "np": np, "analyzer": face_analysis}

    def match(self, id_document_bytes: bytes, selfie_bytes: bytes) -> MatchOutcome:
        id_embedding = self._extract_embedding(id_document_bytes, "ID document")
        selfie_embedding = self._extract_embedding(selfie_bytes, "selfie")

        cosine_similarity = float(id_embedding.dot(selfie_embedding))
        normalized_score = max(0.0, min(1.0, (cosine_similarity + 1.0) / 2.0))
        is_match = normalized_score >= self._threshold
        verdict = "matched" if is_match else "did not match"

        return MatchOutcome(
            similarity_score=normalized_score,
            is_match=is_match,
            message=f"Face comparison {verdict} using InsightFace embeddings.",
        )

    def _extract_embedding(self, image_bytes: bytes, label: str):
        runtime = self._runtime
        cv2 = runtime["cv2"]
        np = runtime["np"]
        analyzer = runtime["analyzer"]

        image_array = np.frombuffer(image_bytes, dtype=np.uint8)
        image = cv2.imdecode(image_array, cv2.IMREAD_COLOR)
        if image is None:
            raise FaceDetectionError(f"Uploaded {label} image could not be decoded.")

        faces = analyzer.get(image)
        if not faces:
            raise FaceDetectionError(f"No face found in the uploaded {label} image.")

        largest_face = max(faces, key=lambda face: self._face_area(face.bbox))
        embedding = getattr(largest_face, "normed_embedding", None)
        if embedding is not None:
            return embedding

        vector = largest_face.embedding
        norm = math.sqrt(float((vector ** 2).sum()))
        if norm == 0:
            raise FaceDetectionError(f"Face embedding for {label} could not be normalized.")
        return vector / norm

    @staticmethod
    def _face_area(bbox) -> float:
        x1, y1, x2, y2 = bbox
        return float(max(x2 - x1, 0) * max(y2 - y1, 0))
