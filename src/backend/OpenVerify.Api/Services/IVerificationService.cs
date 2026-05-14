using OpenVerify.Api.Contracts;
using OpenVerify.Api.Services.Models;
using Microsoft.AspNetCore.Http;

namespace OpenVerify.Api.Services;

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
