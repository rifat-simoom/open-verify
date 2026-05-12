namespace BiometricIdentity.Api.Services.Models;

public sealed class FaceMatchResponse
{
    public double SimilarityScore { get; init; }
    public bool IsMatch { get; init; }
    public string Message { get; init; } = string.Empty;
}
