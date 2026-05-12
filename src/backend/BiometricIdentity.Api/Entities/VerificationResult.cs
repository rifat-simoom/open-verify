namespace BiometricIdentity.Api.Entities;

public sealed class VerificationResult
{
    public Guid Id { get; set; }
    public Guid VerificationRequestId { get; set; }
    public bool IsMatch { get; set; }
    public double SimilarityScore { get; set; }
    public string ConfidenceLevel { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public VerificationRequest VerificationRequest { get; set; } = null!;
}
