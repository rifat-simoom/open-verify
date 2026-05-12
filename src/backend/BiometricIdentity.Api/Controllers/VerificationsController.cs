using BiometricIdentity.Api.Contracts;
using BiometricIdentity.Api.Services;
using Microsoft.AspNetCore.Mvc;
using PassportValidationContract = BiometricIdentity.Api.Contracts.PassportValidationResponse;

namespace BiometricIdentity.Api.Controllers;

[ApiController]
[Route("api/verifications")]
public sealed class VerificationsController(IVerificationService verificationService) : ControllerBase
{
    /// <summary>
    /// Submits an ID document and selfie for biometric face matching.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(CreateVerificationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CreateVerificationResponse>> Create(
        IFormFile? idDocument,
        IFormFile? selfie,
        [FromForm] string? documentType,
        [FromForm] string? countryCode,
        CancellationToken cancellationToken)
    {
        if (idDocument is null || selfie is null)
        {
            return BadRequest(new ApiErrorResponse
            {
                Message = "Both 'idDocument' and 'selfie' files are required."
            });
        }

        if (string.IsNullOrWhiteSpace(documentType))
        {
            return BadRequest(new ApiErrorResponse
            {
                Message = "The 'documentType' field is required."
            });
        }

        // Production systems should enforce stronger validation, authenticated caller identity,
        // consent capture, rate limiting, and privacy retention controls at this boundary.
        var result = await verificationService.CreateAsync(
            idDocument,
            selfie,
            documentType,
            countryCode,
            cancellationToken);
        var response = new CreateVerificationResponse
        {
            VerificationId = result.VerificationId,
            Status = result.Status,
            DocumentType = result.DocumentType,
            CountryCode = result.CountryCode,
            FailureReason = result.FailureReason,
            PassportValidation = result.PassportValidation is null
                ? null
                : new PassportValidationContract
                {
                    IsLikelyPassport = result.PassportValidation.IsLikelyPassport,
                    DetectedCountry = result.PassportValidation.DetectedCountry,
                    IssuingCountryCode = result.PassportValidation.IssuingCountryCode,
                    MrzDetected = result.PassportValidation.MrzDetected,
                    ChecksumValid = result.PassportValidation.ChecksumValid,
                    ConfidenceScore = result.PassportValidation.ConfidenceScore,
                    ValidationMessages = result.PassportValidation.ValidationMessages,
                    DocumentType = result.PassportValidation.DocumentType,
                    PassportNumber = result.PassportValidation.PassportNumber,
                    DateOfBirth = result.PassportValidation.DateOfBirth,
                    ExpirationDate = result.PassportValidation.ExpirationDate,
                    HolderSurname = result.PassportValidation.HolderSurname,
                    HolderGivenNames = result.PassportValidation.HolderGivenNames,
                    NationalityCode = result.PassportValidation.NationalityCode,
                    RawMrz = result.PassportValidation.RawMrz
                },
            Result = result.MatchResult is null
                ? null
                : new VerificationResultResponse
                {
                    VerificationId = result.VerificationId,
                    IsMatch = result.MatchResult.IsMatch,
                    SimilarityScore = result.MatchResult.SimilarityScore,
                    ConfidenceLevel = ConfidenceLevelCalculator.FromSimilarity(result.MatchResult.SimilarityScore),
                    Message = result.MatchResult.Message,
                    CreatedAtUtc = DateTime.UtcNow
                }
        };

        return CreatedAtAction(nameof(GetById), new { id = response.VerificationId }, response);
    }

    /// <summary>
    /// Retrieves verification request metadata by identifier.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(VerificationRequestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VerificationRequestResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var response = await verificationService.GetRequestAsync(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    /// <summary>
    /// Retrieves the verification result for a request.
    /// </summary>
    [HttpGet("{id:guid}/result")]
    [ProducesResponseType(typeof(VerificationResultResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VerificationResultResponse>> GetResult(Guid id, CancellationToken cancellationToken)
    {
        var response = await verificationService.GetResultAsync(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }
}
