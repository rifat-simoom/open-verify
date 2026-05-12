using System.Net.Http.Headers;
using System.Text.Json;
using BiometricIdentity.Api.Services.Models;

namespace BiometricIdentity.Api.Services;

/// <summary>
/// Encapsulates all HTTP calls to the ML service so the backend can evolve from
/// passport-only validation to document strategy routing without leaking transport
/// details into the orchestration layer.
/// </summary>
public sealed class IdentityMlClient(HttpClient httpClient) : IIdentityMlClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<PassportValidationResponse> ValidatePassportAsync(
        string idDocumentPath,
        string documentType,
        string? countryCode,
        CancellationToken cancellationToken)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(documentType), "documentType");
        if (!string.IsNullOrWhiteSpace(countryCode))
        {
            form.Add(new StringContent(countryCode), "countryCode");
        }
        form.Add(CreateFileContent(idDocumentPath), "idDocument", Path.GetFileName(idDocumentPath));

        using var response = await httpClient.PostAsync("/validate-document", form, cancellationToken);
        return await ReadJsonResponseAsync<PassportValidationResponse>(response, cancellationToken);
    }

    public async Task<FaceMatchResponse> MatchFacesAsync(
        string idDocumentPath,
        string selfiePath,
        CancellationToken cancellationToken)
    {
        using var form = new MultipartFormDataContent();

        form.Add(CreateFileContent(idDocumentPath), "idDocument", Path.GetFileName(idDocumentPath));
        form.Add(CreateFileContent(selfiePath), "selfie", Path.GetFileName(selfiePath));

        using var response = await httpClient.PostAsync("/match-faces", form, cancellationToken);
        return await ReadJsonResponseAsync<FaceMatchResponse>(response, cancellationToken);
    }

    private static async Task<T> ReadJsonResponseAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var content = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"ML service failed with status {(int)response.StatusCode} {response.StatusCode}: {content}");
        }

        var payload = JsonSerializer.Deserialize<T>(content, JsonOptions);
        if (payload is null)
        {
            throw new InvalidOperationException("ML service returned an unreadable response.");
        }

        return payload;
    }

    private static StreamContent CreateFileContent(string path)
    {
        var stream = File.OpenRead(path);
        var content = new StreamContent(stream);
        content.Headers.ContentType = new MediaTypeHeaderValue(GetContentType(path));
        return content;
    }

    private static string GetContentType(string path)
    {
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => "application/octet-stream"
        };
    }
}
