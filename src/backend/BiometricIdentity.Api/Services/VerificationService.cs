using BiometricIdentity.Api.Contracts;
using BiometricIdentity.Api.Data;
using BiometricIdentity.Api.Entities;
using BiometricIdentity.Api.Services.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PassportValidationContract = BiometricIdentity.Api.Contracts.PassportValidationResponse;
using PassportValidationModel = BiometricIdentity.Api.Services.Models.PassportValidationResponse;

namespace BiometricIdentity.Api.Services;

/// <summary>
/// Orchestrates the verification workflow while keeping the API contract stable.
/// Future document types or fraud checks should be added as separate steps behind
/// this service rather than expanding controller logic or changing endpoint shapes.
/// </summary>
public sealed class VerificationService(
    AppDbContext dbContext,
    ILocalFileStorage fileStorage,
    IIdentityMlClient identityMlClient,
    ILogger<VerificationService> logger) : IVerificationService
{
    public async Task<VerificationProcessingResult> CreateAsync(
        IFormFile idDocument,
        IFormFile selfie,
        string documentType,
        string? countryCode,
        CancellationToken cancellationToken)
    {
        var normalizedDocumentType = documentType.Trim().ToLowerInvariant();
        var normalizedCountryCode = string.IsNullOrWhiteSpace(countryCode)
            ? null
            : countryCode.Trim().ToUpperInvariant();
        var storedIdDocument = await fileStorage.SaveAsync(idDocument, cancellationToken);
        var storedSelfie = await fileStorage.SaveAsync(selfie, cancellationToken);

        var verificationRequest = new VerificationRequest
        {
            Id = Guid.NewGuid(),
            Status = VerificationStatus.ValidatingPassport,
            DeclaredDocumentType = normalizedDocumentType,
            DeclaredCountryCode = normalizedCountryCode,
            IdDocumentOriginalFileName = storedIdDocument.OriginalFileName,
            IdDocumentStoredFileName = storedIdDocument.StoredFileName,
            SelfieOriginalFileName = storedSelfie.OriginalFileName,
            SelfieStoredFileName = storedSelfie.StoredFileName,
            CreatedAtUtc = DateTime.UtcNow
        };

        verificationRequest.AuditLogs.Add(CreateAuditLog(
            verificationRequest.Id,
            "VerificationRequested",
            $"Verification request created. DocumentType={normalizedDocumentType}, CountryCode={normalizedCountryCode ?? "unspecified"}."));

        dbContext.VerificationRequests.Add(verificationRequest);
        await dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            var passportValidation = await identityMlClient.ValidatePassportAsync(
                storedIdDocument.AbsolutePath,
                normalizedDocumentType,
                normalizedCountryCode,
                cancellationToken);
            passportValidation = EnrichValidationWithDeclaredMetadata(
                passportValidation,
                normalizedDocumentType,
                normalizedCountryCode);

            var persistedPassportValidation = new PassportValidationResult
            {
                Id = Guid.NewGuid(),
                VerificationRequestId = verificationRequest.Id,
                IsLikelyPassport = passportValidation.IsLikelyPassport,
                DetectedCountry = passportValidation.DetectedCountry,
                IssuingCountryCode = passportValidation.IssuingCountryCode,
                MrzDetected = passportValidation.MrzDetected,
                ChecksumValid = passportValidation.ChecksumValid,
                ConfidenceScore = passportValidation.ConfidenceScore,
                DocumentType = passportValidation.DocumentType,
                PassportNumber = passportValidation.PassportNumber,
                DateOfBirth = passportValidation.DateOfBirth,
                ExpirationDate = passportValidation.ExpirationDate,
                HolderSurname = passportValidation.HolderSurname,
                HolderGivenNames = passportValidation.HolderGivenNames,
                NationalityCode = passportValidation.NationalityCode,
                RawMrz = passportValidation.RawMrz,
                ValidationMessages = passportValidation.ValidationMessages.ToList(),
                CreatedAtUtc = DateTime.UtcNow
            };

            dbContext.PassportValidationResults.Add(persistedPassportValidation);
            dbContext.AuditLogs.Add(CreateAuditLog(
                verificationRequest.Id,
                "PassportValidationCompleted",
                BuildPassportValidationSummary(passportValidation)));

            if (!passportValidation.IsLikelyPassport)
            {
                verificationRequest.Status = VerificationStatus.PassportValidationFailed;
                verificationRequest.CompletedAtUtc = DateTime.UtcNow;
                verificationRequest.FailureReason = "Passport validation failed.";
                dbContext.AuditLogs.Add(CreateAuditLog(
                    verificationRequest.Id,
                    "SuspiciousUploadRejected",
                    string.Join(" | ", passportValidation.ValidationMessages)));

                await dbContext.SaveChangesAsync(cancellationToken);

                return new VerificationProcessingResult
                {
                    VerificationId = verificationRequest.Id,
                    Status = verificationRequest.Status,
                    DocumentType = normalizedDocumentType,
                    CountryCode = normalizedCountryCode,
                    FailureReason = verificationRequest.FailureReason,
                    PassportValidation = passportValidation
                };
            }

            if (RequiresReview(passportValidation, normalizedCountryCode))
            {
                verificationRequest.Status = VerificationStatus.ReviewRequired;
                verificationRequest.CompletedAtUtc = DateTime.UtcNow;
                verificationRequest.FailureReason = "Declared document metadata requires manual review.";
                dbContext.AuditLogs.Add(CreateAuditLog(
                    verificationRequest.Id,
                    "DocumentMetadataMismatch",
                    $"Declared country '{normalizedCountryCode}' did not match detected country code '{passportValidation.IssuingCountryCode ?? "unknown"}'."));

                await dbContext.SaveChangesAsync(cancellationToken);

                return new VerificationProcessingResult
                {
                    VerificationId = verificationRequest.Id,
                    Status = verificationRequest.Status,
                    DocumentType = normalizedDocumentType,
                    CountryCode = normalizedCountryCode,
                    FailureReason = verificationRequest.FailureReason,
                    PassportValidation = passportValidation
                };
            }

            verificationRequest.Status = VerificationStatus.Processing;
            dbContext.AuditLogs.Add(CreateAuditLog(
                verificationRequest.Id,
                "PassportValidationPassed",
                "Passport heuristics, MRZ detection, and checksum validation passed."));

            await dbContext.SaveChangesAsync(cancellationToken);

            var faceMatchResponse = await identityMlClient.MatchFacesAsync(
                storedIdDocument.AbsolutePath,
                storedSelfie.AbsolutePath,
                cancellationToken);

            verificationRequest.Status = VerificationStatus.Completed;
            verificationRequest.CompletedAtUtc = DateTime.UtcNow;
            dbContext.VerificationResults.Add(new VerificationResult
            {
                Id = Guid.NewGuid(),
                VerificationRequestId = verificationRequest.Id,
                IsMatch = faceMatchResponse.IsMatch,
                SimilarityScore = faceMatchResponse.SimilarityScore,
                ConfidenceLevel = ConfidenceLevelCalculator.FromSimilarity(faceMatchResponse.SimilarityScore),
                Message = faceMatchResponse.Message,
                CreatedAtUtc = DateTime.UtcNow
            });
            dbContext.AuditLogs.Add(CreateAuditLog(
                verificationRequest.Id,
                "VerificationCompleted",
                $"Verification completed. Match={faceMatchResponse.IsMatch}, score={faceMatchResponse.SimilarityScore:F4}."));

            await dbContext.SaveChangesAsync(cancellationToken);

            return new VerificationProcessingResult
            {
                VerificationId = verificationRequest.Id,
                Status = verificationRequest.Status,
                DocumentType = normalizedDocumentType,
                CountryCode = normalizedCountryCode,
                PassportValidation = passportValidation,
                MatchResult = faceMatchResponse
            };
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Verification {VerificationId} failed.", verificationRequest.Id);

            verificationRequest.Status = VerificationStatus.Failed;
            verificationRequest.CompletedAtUtc = DateTime.UtcNow;
            verificationRequest.FailureReason = exception.Message;
            dbContext.AuditLogs.Add(CreateAuditLog(
                verificationRequest.Id,
                "VerificationFailed",
                exception.Message));

            await dbContext.SaveChangesAsync(cancellationToken);

            return new VerificationProcessingResult
            {
                VerificationId = verificationRequest.Id,
                Status = verificationRequest.Status,
                DocumentType = normalizedDocumentType,
                CountryCode = normalizedCountryCode,
                FailureReason = verificationRequest.FailureReason,
                PassportValidation = await GetStoredPassportValidationAsync(verificationRequest.Id, cancellationToken)
            };
        }
    }

    public async Task<VerificationRequestResponse?> GetRequestAsync(Guid id, CancellationToken cancellationToken)
    {
        return await dbContext.VerificationRequests
            .Where(x => x.Id == id)
            .Select(x => new VerificationRequestResponse
            {
                Id = x.Id,
                Status = x.Status,
                DocumentType = x.DeclaredDocumentType,
                CountryCode = x.DeclaredCountryCode,
                IdDocumentFileName = x.IdDocumentOriginalFileName,
                SelfieFileName = x.SelfieOriginalFileName,
                CreatedAtUtc = x.CreatedAtUtc,
                CompletedAtUtc = x.CompletedAtUtc,
                FailureReason = x.FailureReason,
                PassportValidation = x.PassportValidationResult == null
                    ? null
                    : new PassportValidationContract
                    {
                        IsLikelyPassport = x.PassportValidationResult.IsLikelyPassport,
                        DetectedCountry = x.PassportValidationResult.DetectedCountry,
                        IssuingCountryCode = x.PassportValidationResult.IssuingCountryCode,
                        MrzDetected = x.PassportValidationResult.MrzDetected,
                        ChecksumValid = x.PassportValidationResult.ChecksumValid,
                        ConfidenceScore = x.PassportValidationResult.ConfidenceScore,
                        ValidationMessages = x.PassportValidationResult.ValidationMessages.ToArray(),
                        DocumentType = x.PassportValidationResult.DocumentType,
                        PassportNumber = x.PassportValidationResult.PassportNumber,
                        DateOfBirth = x.PassportValidationResult.DateOfBirth,
                        ExpirationDate = x.PassportValidationResult.ExpirationDate,
                        HolderSurname = x.PassportValidationResult.HolderSurname,
                        HolderGivenNames = x.PassportValidationResult.HolderGivenNames,
                        NationalityCode = x.PassportValidationResult.NationalityCode,
                        RawMrz = x.PassportValidationResult.RawMrz
                    }
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<VerificationResultResponse?> GetResultAsync(Guid id, CancellationToken cancellationToken)
    {
        return await dbContext.VerificationResults
            .Where(x => x.VerificationRequestId == id)
            .Select(x => new VerificationResultResponse
            {
                VerificationId = x.VerificationRequestId,
                IsMatch = x.IsMatch,
                SimilarityScore = x.SimilarityScore,
                ConfidenceLevel = x.ConfidenceLevel,
                Message = x.Message,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<PassportValidationModel?> GetStoredPassportValidationAsync(Guid verificationId, CancellationToken cancellationToken)
    {
        return await dbContext.PassportValidationResults
            .Where(x => x.VerificationRequestId == verificationId)
            .Select(x => new PassportValidationModel
            {
                IsLikelyPassport = x.IsLikelyPassport,
                DetectedCountry = x.DetectedCountry,
                IssuingCountryCode = x.IssuingCountryCode,
                MrzDetected = x.MrzDetected,
                ChecksumValid = x.ChecksumValid,
                ConfidenceScore = x.ConfidenceScore,
                ValidationMessages = x.ValidationMessages.ToArray(),
                DocumentType = x.DocumentType,
                PassportNumber = x.PassportNumber,
                DateOfBirth = x.DateOfBirth,
                ExpirationDate = x.ExpirationDate,
                HolderSurname = x.HolderSurname,
                HolderGivenNames = x.HolderGivenNames,
                NationalityCode = x.NationalityCode,
                RawMrz = x.RawMrz
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static string BuildPassportValidationSummary(PassportValidationModel validation)
    {
        var details = new List<string>
        {
            $"LikelyPassport={validation.IsLikelyPassport}",
            $"MrzDetected={validation.MrzDetected}",
            $"ChecksumValid={validation.ChecksumValid}",
            $"Confidence={validation.ConfidenceScore:F2}"
        };

        if (!string.IsNullOrWhiteSpace(validation.DetectedCountry))
        {
            details.Add($"Country={validation.DetectedCountry}");
        }

        if (validation.ValidationMessages.Length > 0)
        {
            details.Add($"Messages={string.Join("; ", validation.ValidationMessages)}");
        }

        return string.Join(", ", details);
    }

    private static AuditLog CreateAuditLog(Guid verificationId, string eventType, string details)
    {
        return new AuditLog
        {
            Id = Guid.NewGuid(),
            VerificationRequestId = verificationId,
            EventType = eventType,
            Details = details,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    private static PassportValidationModel EnrichValidationWithDeclaredMetadata(
        PassportValidationModel validation,
        string documentType,
        string? countryCode)
    {
        var messages = validation.ValidationMessages.ToList();

        if (!string.Equals(documentType, "passport", StringComparison.OrdinalIgnoreCase))
        {
            messages.Add($"Declared document type '{documentType}' is not yet supported by the current validation policy.");
        }

        if (!string.IsNullOrWhiteSpace(countryCode))
        {
            messages.Add($"Declared issuing country: {countryCode}.");
        }

        return new PassportValidationModel
        {
            IsLikelyPassport = validation.IsLikelyPassport,
            DetectedCountry = validation.DetectedCountry,
            IssuingCountryCode = validation.IssuingCountryCode,
            MrzDetected = validation.MrzDetected,
            ChecksumValid = validation.ChecksumValid,
            ConfidenceScore = validation.ConfidenceScore,
            ValidationMessages = messages.ToArray(),
            DocumentType = validation.DocumentType,
            PassportNumber = validation.PassportNumber,
            DateOfBirth = validation.DateOfBirth,
            ExpirationDate = validation.ExpirationDate,
            HolderSurname = validation.HolderSurname,
            HolderGivenNames = validation.HolderGivenNames,
            NationalityCode = validation.NationalityCode,
            RawMrz = validation.RawMrz
        };
    }

    private static bool RequiresReview(PassportValidationModel validation, string? countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode) || string.IsNullOrWhiteSpace(validation.IssuingCountryCode))
        {
            return false;
        }

        return !string.Equals(countryCode, validation.IssuingCountryCode, StringComparison.OrdinalIgnoreCase);
    }
}
