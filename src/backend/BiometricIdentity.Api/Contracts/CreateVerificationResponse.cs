namespace BiometricIdentity.Api.Contracts;

public sealed class CreateVerificationResponse
{
    public Guid VerificationId { get; init; }
    public string Status { get; init; } = string.Empty;
    public string DocumentType { get; init; } = string.Empty;
    public string? CountryCode { get; init; }
    public string? FailureReason { get; init; }
    public PassportValidationResponse? PassportValidation { get; init; }
    public VerificationResultResponse? Result { get; init; }
}
