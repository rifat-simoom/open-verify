namespace BiometricIdentity.Api.Services;

public static class ConfidenceLevelCalculator
{
    public static string FromSimilarity(double similarityScore)
    {
        if (similarityScore >= 0.80)
        {
            return "High";
        }

        if (similarityScore >= 0.60)
        {
            return "Medium";
        }

        return "Low";
    }
}
