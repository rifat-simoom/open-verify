using BiometricIdentity.Api.Services.Models;

namespace BiometricIdentity.Api.Services;

public interface IIdentityMlClient
{
    Task<PassportValidationResponse> ValidatePassportAsync(string idDocumentPath, CancellationToken cancellationToken);
    Task<FaceMatchResponse> MatchFacesAsync(string idDocumentPath, string selfiePath, CancellationToken cancellationToken);
}
