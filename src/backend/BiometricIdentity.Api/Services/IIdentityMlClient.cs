using BiometricIdentity.Api.Services.Models;

namespace BiometricIdentity.Api.Services;

public interface IIdentityMlClient
{
    Task<PassportValidationResponse> ValidatePassportAsync(
        string idDocumentPath,
        string documentType,
        string? countryCode,
        CancellationToken cancellationToken);
    Task<FaceMatchResponse> MatchFacesAsync(string idDocumentPath, string selfiePath, CancellationToken cancellationToken);
}
