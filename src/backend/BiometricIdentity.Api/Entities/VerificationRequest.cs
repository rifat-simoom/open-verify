namespace BiometricIdentity.Api.Entities;

public sealed class VerificationRequest
{
    public Guid Id { get; set; }
    public string Status { get; set; } = "Pending";
    public string DeclaredDocumentType { get; set; } = "passport";
    public string? DeclaredCountryCode { get; set; }
    public string IdDocumentOriginalFileName { get; set; } = string.Empty;
    public string IdDocumentStoredFileName { get; set; } = string.Empty;
    public string SelfieOriginalFileName { get; set; } = string.Empty;
    public string SelfieStoredFileName { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? FailureReason { get; set; }
    public PassportValidationResult? PassportValidationResult { get; set; }
    public VerificationResult? Result { get; set; }
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}
