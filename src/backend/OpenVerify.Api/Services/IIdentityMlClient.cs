using OpenVerify.Api.Services.Models;

namespace OpenVerify.Api.Services;

public interface IIdentityMlClient
{
    Task<PassportValidationResponse> ValidatePassportAsync(
        string idDocumentPath,
        string documentType,
        string? countryCode,
        CancellationToken cancellationToken);
    Task<FaceMatchResponse> MatchFacesAsync(string idDocumentPath, string selfiePath, CancellationToken cancellationToken);
}
