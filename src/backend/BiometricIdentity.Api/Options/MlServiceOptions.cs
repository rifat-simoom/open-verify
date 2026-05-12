namespace BiometricIdentity.Api.Options;

public sealed class MlServiceOptions
{
    public const string SectionName = "MlService";
    public string BaseUrl { get; set; } = "http://ml-service:8000";
    public int TimeoutSeconds { get; set; } = 60;
}
