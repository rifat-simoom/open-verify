namespace BiometricIdentity.Api.Entities;

public sealed class AuditLog
{
    public Guid Id { get; set; }
    public Guid VerificationRequestId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public VerificationRequest VerificationRequest { get; set; } = null!;
}
