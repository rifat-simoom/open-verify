namespace BiometricIdentity.Api.Services.Models;

public sealed class PassportValidationResponse
{
    public bool IsLikelyPassport { get; init; }
    public string? DetectedCountry { get; init; }
    public string? IssuingCountryCode { get; init; }
    public bool MrzDetected { get; init; }
    public bool ChecksumValid { get; init; }
    public double ConfidenceScore { get; init; }
    public string[] ValidationMessages { get; init; } = [];
    public string? DocumentType { get; init; }
    public string? PassportNumber { get; init; }
    public string? DateOfBirth { get; init; }
    public string? ExpirationDate { get; init; }
    public string? HolderSurname { get; init; }
    public string? HolderGivenNames { get; init; }
    public string? NationalityCode { get; init; }
    public string? RawMrz { get; init; }
}
