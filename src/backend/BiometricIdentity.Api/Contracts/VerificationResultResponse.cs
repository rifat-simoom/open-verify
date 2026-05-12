namespace BiometricIdentity.Api.Contracts;

public sealed class VerificationResultResponse
{
    public Guid VerificationId { get; init; }
    public bool IsMatch { get; init; }
    public double SimilarityScore { get; init; }
    public string ConfidenceLevel { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
}
