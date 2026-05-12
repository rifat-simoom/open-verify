using BiometricIdentity.Api.Contracts;
using BiometricIdentity.Api.Services.Models;
using Microsoft.AspNetCore.Http;

namespace BiometricIdentity.Api.Services;

public interface IVerificationService
{
    Task<VerificationProcessingResult> CreateAsync(
        IFormFile idDocument,
        IFormFile selfie,
        string documentType,
        string? countryCode,
        CancellationToken cancellationToken);
    Task<VerificationRequestResponse?> GetRequestAsync(Guid id, CancellationToken cancellationToken);
    Task<VerificationResultResponse?> GetResultAsync(Guid id, CancellationToken cancellationToken);
}
