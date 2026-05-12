namespace BiometricIdentity.Api.Services;

public static class VerificationStatus
{
    public const string ValidatingPassport = "ValidatingPassport";
    public const string PassportValidationFailed = "PassportValidationFailed";
    public const string ReviewRequired = "ReviewRequired";
    public const string Processing = "Processing";
    public const string Completed = "Completed";
    public const string Failed = "Failed";
}
