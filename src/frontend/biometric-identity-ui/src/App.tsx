import { useEffect, useState } from 'react'
import type { ChangeEvent, FormEvent } from 'react'
import './App.css'

type PassportValidation = {
  isLikelyPassport: boolean
  detectedCountry?: string | null
  issuingCountryCode?: string | null
  mrzDetected: boolean
  checksumValid: boolean
  confidenceScore: number
  validationMessages: string[]
  documentType?: string | null
  passportNumber?: string | null
  dateOfBirth?: string | null
  expirationDate?: string | null
  holderSurname?: string | null
  holderGivenNames?: string | null
  nationalityCode?: string | null
  rawMrz?: string | null
}

type VerificationResult = {
  verificationId: string
  isMatch: boolean
  similarityScore: number
  confidenceLevel: string
  message: string
  createdAtUtc: string
}

type VerificationResponse = {
  verificationId: string
  status: string
  documentType: string
  countryCode?: string | null
  failureReason?: string | null
  passportValidation?: PassportValidation | null
  result?: VerificationResult | null
}

type ApiErrorPayload = {
  message?: string
  detail?: {
    message?: string
  }
}

const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? ''
const progressStages = [
  'Uploading guided document package',
  'Validating document metadata and MRZ',
  'Checking biometric similarity',
]
const countryOptions = [
  { code: 'GBR', label: 'United Kingdom' },
  { code: 'BGD', label: 'Bangladesh' },
  { code: 'USA', label: 'United States' },
  { code: 'CAN', label: 'Canada' },
  { code: 'DEU', label: 'European Union - Germany' },
]

const documentOptionsByCountry: Record<string, { value: string; label: string; helper: string }[]> = {
  GBR: [{ value: 'passport', label: 'Passport', helper: 'Identity page with visible MRZ' }],
  BGD: [{ value: 'passport', label: 'Passport', helper: 'Identity page with visible MRZ' }],
  USA: [{ value: 'passport', label: 'Passport', helper: 'Identity page with visible MRZ' }],
  CAN: [{ value: 'passport', label: 'Passport', helper: 'Identity page with visible MRZ' }],
  DEU: [{ value: 'passport', label: 'Passport', helper: 'Identity page with visible MRZ' }],
}

function App() {
  const [countryCode, setCountryCode] = useState('GBR')
  const [documentType, setDocumentType] = useState('passport')
  const [idDocument, setIdDocument] = useState<File | null>(null)
  const [selfie, setSelfie] = useState<File | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [response, setResponse] = useState<VerificationResponse | null>(null)
  const [progressIndex, setProgressIndex] = useState(0)

  useEffect(() => {
    if (!isSubmitting) {
      setProgressIndex(0)
      return
    }

    const timer = window.setInterval(() => {
      setProgressIndex((current) => Math.min(current + 1, progressStages.length - 1))
    }, 1100)

    return () => window.clearInterval(timer)
  }, [isSubmitting])

  const handleFileChange =
    (setter: (file: File | null) => void) => (event: ChangeEvent<HTMLInputElement>) => {
      setter(event.target.files?.[0] ?? null)
    }

  useEffect(() => {
    const availableDocumentTypes = documentOptionsByCountry[countryCode] ?? []
    if (!availableDocumentTypes.some((option) => option.value === documentType)) {
      setDocumentType(availableDocumentTypes[0]?.value ?? 'passport')
    }
  }, [countryCode, documentType])

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()

    if (!idDocument || !selfie) {
      setErrorMessage('Choose a document image and a selfie before submitting.')
      return
    }

    setIsSubmitting(true)
    setErrorMessage(null)
    setResponse(null)

    const formData = new FormData()
    formData.append('countryCode', countryCode)
    formData.append('documentType', documentType)
    formData.append('idDocument', idDocument)
    formData.append('selfie', selfie)

    try {
      const request = await fetch(`${apiBaseUrl}/api/verifications`, {
        method: 'POST',
        body: formData,
      })

      const payload = await readApiPayload<VerificationResponse | ApiErrorPayload>(request)

      if (!request.ok) {
        const errorPayload = payload as ApiErrorPayload | string | null
        throw new Error(extractErrorMessage(errorPayload) ?? 'Verification request failed.')
      }

      setResponse(payload as VerificationResponse)
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : 'Unexpected verification error.')
    } finally {
      setIsSubmitting(false)
    }
  }

  const renderSelectedFile = (file: File | null, label: string) => {
    if (!file) {
      return <span className="file-empty">No {label.toLowerCase()} selected</span>
    }

    return (
      <div className="file-chip">
        <strong>{label}</strong>
        <span>{file.name}</span>
      </div>
    )
  }

  const validation = response?.passportValidation ?? null
  const biometricResult = response?.result ?? null
  const selectedDocumentOptions = documentOptionsByCountry[countryCode] ?? []
  const selectedCountryLabel =
    countryOptions.find((option) => option.code === countryCode)?.label ?? countryCode
  const selectedDocumentLabel =
    selectedDocumentOptions.find((option) => option.value === documentType)?.label ?? documentType

  return (
    <main className="shell">
      <section className="hero-panel">
        <p className="eyebrow">Portfolio MVP</p>
        <h1>Passport validation before biometric face verification.</h1>
        <p className="hero-copy">
          The workflow now starts with declared country and document type, checks for
          passport-like layout, detects the MRZ, runs OCR, validates ICAO-style checksums,
          and only then compares the document face with the selfie.
        </p>
        <div className="warning-card">
          <h2>Demo-only controls</h2>
          <p>
            Use synthetic or test images only. This is not bank-grade identity verification
            and does not include NFC, hologram, liveness, or anti-spoofing controls.
          </p>
        </div>
      </section>

      <section className="workspace-panel">
        <form className="verification-form" onSubmit={handleSubmit}>
          <div className="field-grid">
            <label className="upload-card">
              <span className="upload-title">Issuing Country</span>
              <span className="upload-copy">Select the country before capture or upload</span>
              <select value={countryCode} onChange={(event) => setCountryCode(event.target.value)}>
                {countryOptions.map((option) => (
                  <option key={option.code} value={option.code}>
                    {option.label}
                  </option>
                ))}
              </select>
            </label>

            <label className="upload-card">
              <span className="upload-title">Document Type</span>
              <span className="upload-copy">
                The current rollout validates passports and is wired for future document types.
              </span>
              <select value={documentType} onChange={(event) => setDocumentType(event.target.value)}>
                {selectedDocumentOptions.map((option) => (
                  <option key={option.value} value={option.value}>
                    {option.label}
                  </option>
                ))}
              </select>
              <span className="helper-chip">
                {selectedDocumentOptions.find((option) => option.value === documentType)?.helper}
              </span>
            </label>
          </div>

          <div className="field-grid">
            <label className="upload-card">
              <span className="upload-title">Upload Document</span>
              <span className="upload-copy">
                {selectedDocumentLabel} for {selectedCountryLabel}
              </span>
              <input accept="image/*" type="file" onChange={handleFileChange(setIdDocument)} />
              {renderSelectedFile(idDocument, 'Document image')}
            </label>

            <label className="upload-card">
              <span className="upload-title">Upload Selfie</span>
              <span className="upload-copy">Clear face image for comparison</span>
              <input accept="image/*" type="file" onChange={handleFileChange(setSelfie)} />
              {renderSelectedFile(selfie, 'Selfie')}
            </label>
          </div>

          <button className="submit-button" disabled={isSubmitting} type="submit">
            {isSubmitting ? 'Running verification...' : 'Submit verification'}
          </button>

          {isSubmitting ? (
            <div className="progress-card" aria-live="polite">
              <span className="metric-label">Progress</span>
              <strong>{progressStages[progressIndex]}</strong>
              <div className="progress-track">
                {progressStages.map((stage, index) => (
                  <span
                    key={stage}
                    className={`progress-pill ${index <= progressIndex ? 'active' : ''}`}
                  />
                ))}
              </div>
            </div>
          ) : null}

          {errorMessage ? <p className="status-message error">{errorMessage}</p> : null}
        </form>

        <section className="result-panel" aria-live="polite">
          <div className="panel-heading">
            <p className="eyebrow">Result</p>
            <h2>Validation and biometric response</h2>
          </div>

          {!response ? (
            <p className="status-message neutral">
              Submit a verification request to inspect passport validation details and the
              biometric decision.
            </p>
          ) : (
            <div className="result-card">
              <div className="result-meta">
                <span
                  className={`badge ${
                    response.status === 'Completed' ? 'success' : response.status === 'ReviewRequired' ? 'review' : 'failed'
                  }`}
                >
                  {response.status}
                </span>
                <code>{response.verificationId}</code>
              </div>

              <div className="selection-summary">
                <span className="metric-label">Declared route</span>
                <strong>
                  {response.documentType} · {response.countryCode ?? 'country not specified'}
                </strong>
              </div>

              {validation ? (
                <>
                  <div className="metric-grid">
                    <article>
                      <span className="metric-label">Passport</span>
                      <strong>{validation.isLikelyPassport ? 'Likely valid' : 'Rejected'}</strong>
                    </article>
                    <article>
                      <span className="metric-label">MRZ</span>
                      <strong>{validation.mrzDetected ? 'Detected' : 'Missing'}</strong>
                    </article>
                    <article>
                      <span className="metric-label">Checksums</span>
                      <strong>{validation.checksumValid ? 'Valid' : 'Invalid'}</strong>
                    </article>
                  </div>

                  <div className="passport-fields">
                    <article>
                      <span className="metric-label">Country</span>
                      <strong>{validation.detectedCountry ?? 'Unknown'}</strong>
                    </article>
                    <article>
                      <span className="metric-label">Passport Number</span>
                      <strong>{validation.passportNumber ?? 'Unavailable'}</strong>
                    </article>
                    <article>
                      <span className="metric-label">Birth Date</span>
                      <strong>{validation.dateOfBirth ?? 'Unavailable'}</strong>
                    </article>
                    <article>
                      <span className="metric-label">Expiry Date</span>
                      <strong>{validation.expirationDate ?? 'Unavailable'}</strong>
                    </article>
                    <article>
                      <span className="metric-label">Holder</span>
                      <strong>
                        {[validation.holderGivenNames, validation.holderSurname]
                          .filter(Boolean)
                          .join(' ') || 'Unavailable'}
                      </strong>
                    </article>
                    <article>
                      <span className="metric-label">Validation Confidence</span>
                      <strong>{validation.confidenceScore.toFixed(4)}</strong>
                    </article>
                  </div>

                  <div className="message-stack">
                    {validation.validationMessages.map((message) => (
                      <p
                        key={message}
                        className={`status-message ${
                          validation.isLikelyPassport ? 'neutral' : 'error'
                        }`}
                      >
                        {message}
                      </p>
                    ))}
                  </div>

                  {validation.rawMrz ? (
                    <div className="mrz-card">
                      <span className="metric-label">Extracted MRZ</span>
                      <pre>{validation.rawMrz}</pre>
                    </div>
                  ) : null}
                </>
              ) : null}

              {biometricResult ? (
                <>
                  <div className="metric-grid">
                    <article>
                      <span className="metric-label">Face Match</span>
                      <strong>{biometricResult.isMatch ? 'Matched' : 'Not matched'}</strong>
                    </article>
                    <article>
                      <span className="metric-label">Similarity</span>
                      <strong>{biometricResult.similarityScore.toFixed(4)}</strong>
                    </article>
                    <article>
                      <span className="metric-label">Confidence</span>
                      <strong>{biometricResult.confidenceLevel}</strong>
                    </article>
                  </div>
                  <p className="result-message">{biometricResult.message}</p>
                </>
              ) : (
                <p
                  className={`status-message ${
                    response.status === 'ReviewRequired' ? 'review' : 'error'
                  }`}
                >
                  {response.failureReason ??
                    'Biometric verification did not run because passport validation failed.'}
                </p>
              )}
            </div>
          )}
        </section>
      </section>
    </main>
  )
}

export default App

async function readApiPayload<T>(response: Response): Promise<T | string | null> {
  const contentType = response.headers.get('content-type')?.toLowerCase() ?? ''
  const rawBody = await response.text()

  if (!rawBody) {
    return null
  }

  if (contentType.includes('application/json')) {
    return JSON.parse(rawBody) as T
  }

  return rawBody
}

function extractErrorMessage(payload: ApiErrorPayload | string | null): string | null {
  if (!payload) {
    return null
  }

  if (typeof payload === 'string') {
    const compact = payload.replace(/\s+/g, ' ').trim()
    if (compact.startsWith('<')) {
      return 'The server returned HTML instead of JSON. Check that the backend and proxy are running correctly.'
    }

    return compact.slice(0, 240)
  }

  return payload.message ?? payload.detail?.message ?? null
}
