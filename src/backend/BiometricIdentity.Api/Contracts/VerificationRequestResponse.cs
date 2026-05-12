namespace BiometricIdentity.Api.Contracts;

public sealed class VerificationRequestResponse
{
    public Guid Id { get; init; }
    public string Status { get; init; } = string.Empty;
    public string DocumentType { get; init; } = string.Empty;
    public string? CountryCode { get; init; }
    public string IdDocumentFileName { get; init; } = string.Empty;
    public string SelfieFileName { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? CompletedAtUtc { get; init; }
    public string? FailureReason { get; init; }
    public PassportValidationResponse? PassportValidation { get; init; }
}
