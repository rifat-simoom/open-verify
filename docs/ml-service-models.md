# ML Service Models and Approach

This document explains the ML/OCR parts of the project in plain language.

It is written for someone who is new to ML and wants to understand:

- what each model or algorithm does
- why it was chosen
- where it is used in the code
- what the strengths and weaknesses are

Important context:

- This project does **not** train its own ML models.
- It uses **open-source pretrained components** plus some rule-based document checks.
- The goal is a **demo/portfolio pipeline**, not production-grade identity verification.

---

## 1. High-Level ML Service Flow

The Python service has two jobs:

1. Validate whether the uploaded ID image looks like a passport.
2. Compare the passport face against the selfie face.

In code, those two API endpoints are:

- `POST /validate-passport`
- `POST /match-faces`

Main entry point:

- [src/ml-service/app/main.py](/var/www/html/repos/biometric-identity/src/ml-service/app/main.py)

The flow looks like this:

```text
Passport image
   |
   v
Passport validation pipeline
   |
   |-- OpenCV heuristics
   |-- MRZ region detection
   |-- Tesseract OCR
   |-- MRZ parsing + checksum validation
   v
Passport validation result

Passport image + Selfie image
   |
   v
InsightFace face analysis
   |
   |-- face detection
   |-- face embedding generation
   |-- cosine similarity
   v
Face match result
```

---

## 2. What Counts as a "Model" Here?

In this project, "model" means one of these:

- a pretrained ML model from a library
- an OCR engine
- a computer vision pipeline that is not learned but still performs visual analysis

So the service currently uses these components:

1. `InsightFace` for face detection and face embeddings
2. `Tesseract OCR` for reading MRZ text
3. `OpenCV` image-processing heuristics for finding the MRZ area and checking image quality
4. `ICAO MRZ checksum rules` for validating passport fields

Only the first two are true pretrained ML/OCR engines. The last two are rule-based but still essential to the pipeline.

---

## 3. Model 1: InsightFace

### Purpose

InsightFace is used to answer this question:

> Does the face in the passport image match the face in the selfie?

Code:

- [src/ml-service/app/services/insightface_matcher.py](/var/www/html/repos/biometric-identity/src/ml-service/app/services/insightface_matcher.py)

### Why this was chosen

InsightFace was chosen because:

- it is open source
- it is widely used for face analysis tasks
- it provides both face detection and face embeddings
- it can run with CPU inference for a demo
- it fits a portfolio project better than training a face model from scratch

### What it does

InsightFace performs two main steps:

1. **Face detection**
   It finds face regions inside the image.

2. **Face embedding generation**
   It converts the detected face into a numeric vector.

That vector is called an **embedding**.

An embedding is a compact numerical representation of a face.

You can think of it like this:

- two photos of the same person should produce embeddings that are close together
- photos of different people should produce embeddings that are farther apart

### How the project uses it

The service:

1. decodes the uploaded image
2. finds all faces
3. picks the largest face
4. gets the embedding
5. compares the passport embedding to the selfie embedding using cosine similarity

### Similarity calculation

The project uses **cosine similarity**:

- high similarity means the vectors point in a similar direction
- lower similarity means they are less alike

The code then converts that similarity into a score between `0.0` and `1.0`.

### Why cosine similarity

Cosine similarity is common for embedding comparison because:

- it is simple
- it is fast
- it works well with normalized embedding vectors

### Current decision rule

The service marks a match if the normalized similarity is above a configured threshold.

Configuration:

- [src/ml-service/app/config.py](/var/www/html/repos/biometric-identity/src/ml-service/app/config.py)

### Strengths

- good developer experience
- open source
- no custom model training needed
- useful for demos and prototypes

### Weaknesses

- no liveness detection
- no spoof detection
- sensitive to blur, angle, lighting, and occlusion
- should not be treated as production-grade assurance by itself

---

## 4. Model 2: Tesseract OCR

### Purpose

Tesseract is used to answer this question:

> What text appears in the passport MRZ?

Code:

- [src/ml-service/app/services/passport_validator.py](/var/www/html/repos/biometric-identity/src/ml-service/app/services/passport_validator.py)

### What is OCR?

OCR stands for **Optical Character Recognition**.

OCR means:

- take an image
- detect characters in the image
- convert them into text

In this project, OCR is used only for the **Machine Readable Zone (MRZ)** at the bottom of a passport.

### Why Tesseract was chosen

Tesseract was chosen because:

- it is open source
- easy to package in Docker
- good enough for a portfolio project
- works well for machine-readable text if preprocessing is decent

### How the project uses it

The service:

1. crops the likely MRZ region
2. converts it to grayscale
3. enlarges it
4. thresholds it to improve contrast
5. runs Tesseract with a restricted character set

Restricted character set:

- uppercase letters `A-Z`
- digits `0-9`
- filler character `<`

That matters because MRZ text uses a limited alphabet. Restricting the OCR character set reduces garbage output.

### OCR confidence

Tesseract also gives confidence values.

The project uses that to estimate whether the text is reliable enough to parse.

Important:

- OCR confidence is a heuristic
- low confidence does not always mean the text is unusable
- that is why the validator also tries structure and checksum checks

### Strengths

- open source
- lightweight
- no training needed for this demo
- decent for high-contrast structured text

### Weaknesses

- struggles with blur, skew, glare, low resolution, and decorative backgrounds
- can confuse letters and digits such as:
  - `O` and `0`
  - `B` and `8`
  - `G` and `6`
  - `I` and `1`

The code includes some correction rules for those common OCR mistakes.

---

## 5. Model 3: OpenCV-Based MRZ Detection Heuristics

### Purpose

OpenCV is used to answer this question:

> Where is the MRZ likely located inside the passport image?

This is not a learned model. It is a classic computer vision pipeline.

Code:

- [src/ml-service/app/services/passport_validator.py](/var/www/html/repos/biometric-identity/src/ml-service/app/services/passport_validator.py)

### Why OpenCV was chosen

OpenCV was chosen because:

- it is open source
- it is standard for image preprocessing
- it is good for fast prototyping
- MRZ detection can often be handled with morphology and contour logic instead of a custom trained detector

### What it does

The pipeline tries to locate the MRZ by using the fact that MRZ text:

- is near the bottom of the passport page
- appears as dense horizontal text
- spans a wide rectangular region

The code uses steps like:

1. grayscale conversion
2. blackhat morphology
3. horizontal gradient emphasis
4. thresholding
5. contour detection
6. filtering by position, width, height, and aspect ratio

### Why this approach

For a demo, this is much simpler than training a dedicated MRZ detector.

It also makes the system easier to explain.

### Strengths

- fast
- understandable
- no training required
- works decently for reasonably aligned passport images

### Weaknesses

- fragile under heavy perspective distortion
- fragile under bad cropping
- can miss the MRZ entirely
- can be confused by patterned backgrounds or noise

That is why the code has a fallback:

- if MRZ region detection fails, it still OCRs the lower part of the document

---

## 6. Rule Engine: ICAO MRZ Parsing and Checksum Validation

### Purpose

This stage answers:

> Does the OCR output look like a real passport MRZ, and do the important check digits make sense?

This is not an ML model. It is rule-based validation.

### Why it exists

OCR alone is not enough.

Random text, screenshots, and noisy images can still produce OCR output.

So after OCR, the project checks whether the text matches expected passport structure.

### What is being validated

The code currently validates these fields:

- passport number
- date of birth
- expiration date

These are validated using MRZ checksum rules.

### Why checksum validation matters

A checksum is a small digit calculated from the field value.

If the OCR text is wrong, the checksum often stops matching.

That makes checksum validation a strong second filter after OCR.

### Country detection

The service also reads the issuing country code from MRZ text and maps it to a supported set.

Initial support includes:

- United Kingdom
- Bangladesh
- United States
- Canada
- European Union member-state passport codes included in the mapping

### OCR error repair

Because OCR is imperfect, the parser also tries limited repairs such as:

- handling a 43-character second MRZ line
- removing one likely spurious OCR character in a narrow range
- normalizing common letter-digit confusions by field

This is a practical demo tradeoff:

- not mathematically perfect
- but better than rejecting many real-looking samples immediately

### Strengths

- very interpretable
- cheap to run
- good for filtering obvious bad inputs
- easy to explain in a portfolio project

### Weaknesses

- not enough for real forensic document validation
- depends heavily on OCR quality
- can still accept convincing-looking fake structured text

---

## 7. Passport Validation Is a Pipeline, Not One Model

The passport validator is best understood as a pipeline of smaller parts:

1. **Image quality checks**
   - minimum dimensions
   - blur estimate
   - layout ratio

2. **MRZ region detection**
   - OpenCV heuristics

3. **OCR**
   - Tesseract reads the text

4. **Structure checks**
   - does it look like TD3 passport MRZ text?

5. **Checksum checks**
   - passport number
   - birth date
   - expiration date

6. **Country support check**
   - is the issuing country code recognized by this demo?

7. **Confidence aggregation**
   - combine several signals into a final confidence score

So this part is not "one classifier model".
It is a **hybrid ML + OCR + rule-based system**.

---

## 8. Why This Hybrid Approach Was Chosen

For a beginner-friendly demo, this approach is useful because:

- each step is understandable
- each step has a clear responsibility
- it is easier to debug than a single black-box model
- it is easy to extend later

If this were a production product, you would likely add:

- document template matching
- hologram analysis
- NFC chip verification
- fraud scoring
- anti-spoofing
- liveness detection
- device and behavior signals

This project intentionally stops well before that.

---

## 9. Where Each Component Lives in Code

### API wiring

- [src/ml-service/app/main.py](/var/www/html/repos/biometric-identity/src/ml-service/app/main.py)

### Face matching

- [src/ml-service/app/services/insightface_matcher.py](/var/www/html/repos/biometric-identity/src/ml-service/app/services/insightface_matcher.py)

### Shared output types

- [src/ml-service/app/services/face_matcher.py](/var/www/html/repos/biometric-identity/src/ml-service/app/services/face_matcher.py)

### Passport validation

- [src/ml-service/app/services/passport_validator.py](/var/www/html/repos/biometric-identity/src/ml-service/app/services/passport_validator.py)

### Settings

- [src/ml-service/app/config.py](/var/www/html/repos/biometric-identity/src/ml-service/app/config.py)

### Dependency list

- [src/ml-service/requirements.txt](/var/www/html/repos/biometric-identity/src/ml-service/requirements.txt)

---

## 10. Libraries Used and Why

### InsightFace

Used for:

- face detection
- face embeddings

Why:

- strong open-source face analysis toolkit

### ONNX Runtime

Used for:

- running pretrained models efficiently on CPU

Why:

- helps execute model inference without needing GPU-only tooling

### OpenCV

Used for:

- image decoding
- preprocessing
- morphology
- MRZ region heuristics
- blur estimation

Why:

- standard vision toolkit

### Tesseract / pytesseract

Used for:

- MRZ OCR

Why:

- open source
- simple to containerize
- good enough for a demo

### NumPy

Used for:

- image arrays
- vector math

Why:

- standard numerical foundation for Python vision work

---

## 11. Limitations You Should Keep in Mind

This ML service is intentionally limited.

It can still fail on:

- poor lighting
- blur
- perspective distortion
- glare on laminated documents
- low-resolution phone screenshots
- aggressive OCR mistakes
- fake documents with plausible visible structure

It also does **not** do:

- liveness detection
- deepfake detection
- hologram analysis
- NFC chip reading
- cross-document forensic analysis
- production fraud scoring

So the correct way to describe this service is:

> a demo passport validation and face-matching pipeline using open-source components

Not:

> a high-assurance identity verification engine

---

## 12. Beginner Summary

If you are brand new to ML, the simplest mental model is:

- **InsightFace** decides whether two faces are similar
- **Tesseract** reads text from the MRZ
- **OpenCV** helps find the MRZ and clean the image
- **MRZ rules** check whether the OCR text behaves like a real passport

So the project uses:

- one pretrained face model
- one OCR engine
- classic image processing
- rule-based validation

That combination was chosen because it is:

- practical
- explainable
- open source
- good for a portfolio MVP

---

## 13. Suggested Next Docs

If you want, the next useful docs would be:

1. `docs/ml-service-request-flow.md`
   Explain exactly what happens for a single API request from upload to response.

2. `docs/mrz-validation-rules.md`
   Explain MRZ field positions, checksums, and country-code handling in more detail.

3. `docs/face-matching-thresholds.md`
   Explain cosine similarity, thresholds, and how to tune false positives vs false negatives.
