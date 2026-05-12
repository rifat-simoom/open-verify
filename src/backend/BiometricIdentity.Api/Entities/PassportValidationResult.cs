namespace BiometricIdentity.Api.Entities;

public sealed class PassportValidationResult
{
    public Guid Id { get; set; }
    public Guid VerificationRequestId { get; set; }
    public bool IsLikelyPassport { get; set; }
    public string? DetectedCountry { get; set; }
    public string? IssuingCountryCode { get; set; }
    public bool MrzDetected { get; set; }
    public bool ChecksumValid { get; set; }
    public double ConfidenceScore { get; set; }
    public string? DocumentType { get; set; }
    public string? PassportNumber { get; set; }
    public string? DateOfBirth { get; set; }
    public string? ExpirationDate { get; set; }
    public string? HolderSurname { get; set; }
    public string? HolderGivenNames { get; set; }
    public string? NationalityCode { get; set; }
    public string? RawMrz { get; set; }
    public List<string> ValidationMessages { get; set; } = [];
    public DateTime CreatedAtUtc { get; set; }
    public VerificationRequest VerificationRequest { get; set; } = null!;
}
