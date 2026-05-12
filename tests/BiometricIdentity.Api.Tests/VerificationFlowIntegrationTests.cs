using System.Net;
using System.Net.Http.Json;
using BiometricIdentity.Api.Contracts;
using BiometricIdentity.Api.Data;
using BiometricIdentity.Api.Options;
using BiometricIdentity.Api.Services;
using BiometricIdentity.Api.Services.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PassportValidationModel = BiometricIdentity.Api.Services.Models.PassportValidationResponse;

namespace BiometricIdentity.Api.Tests;

public sealed class VerificationFlowIntegrationTests : IClassFixture<VerificationApiFactory>
{
    private readonly VerificationApiFactory _factory;

    public VerificationFlowIntegrationTests(VerificationApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PostVerification_ThenFetchResult_CompletesEndToEnd()
    {
        using var client = _factory.CreateClient();
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent("passport"), "documentType");
        content.Add(new StringContent("GBR"), "countryCode");
        content.Add(CreateImageContent("id.png"), "idDocument", "id.png");
        content.Add(CreateImageContent("selfie.png"), "selfie", "selfie.png");

        var createResponse = await client.PostAsync("/api/verifications", content);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createPayload = await createResponse.Content.ReadFromJsonAsync<CreateVerificationResponse>();
        Assert.NotNull(createPayload);
        Assert.Equal(VerificationStatus.Completed, createPayload!.Status);
        Assert.Equal("passport", createPayload.DocumentType);
        Assert.Equal("GBR", createPayload.CountryCode);
        Assert.NotNull(createPayload.PassportValidation);
        Assert.True(createPayload.PassportValidation!.IsLikelyPassport);
        Assert.NotNull(createPayload.Result);

        var requestResponse = await client.GetAsync($"/api/verifications/{createPayload.VerificationId}");
        Assert.Equal(HttpStatusCode.OK, requestResponse.StatusCode);

        var requestPayload = await requestResponse.Content.ReadFromJsonAsync<VerificationRequestResponse>();
        Assert.NotNull(requestPayload);
        Assert.Equal(VerificationStatus.Completed, requestPayload!.Status);
        Assert.Equal("passport", requestPayload.DocumentType);
        Assert.Equal("GBR", requestPayload.CountryCode);
        Assert.NotNull(requestPayload.PassportValidation);
        Assert.Equal("United Kingdom", requestPayload.PassportValidation!.DetectedCountry);

        var resultResponse = await client.GetAsync($"/api/verifications/{createPayload.VerificationId}/result");
        Assert.Equal(HttpStatusCode.OK, resultResponse.StatusCode);

        var resultPayload = await resultResponse.Content.ReadFromJsonAsync<VerificationResultResponse>();
        Assert.NotNull(resultPayload);
        Assert.True(resultPayload!.IsMatch);
        Assert.Equal("High", resultPayload.ConfidenceLevel);
        Assert.Equal(0.86, resultPayload.SimilarityScore, 3);
    }

    [Fact]
    public async Task PostVerification_WhenPassportValidationFails_ReturnsRejectedStatus_AndNoBiometricResult()
    {
        using var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll(typeof(IIdentityMlClient));
                services.AddScoped<IIdentityMlClient, VerificationApiFactory.InvalidPassportMlClient>();
            });
        }).CreateClient();

        using var content = new MultipartFormDataContent();
        content.Add(new StringContent("passport"), "documentType");
        content.Add(new StringContent("GBR"), "countryCode");
        content.Add(CreateImageContent("id.png"), "idDocument", "id.png");
        content.Add(CreateImageContent("selfie.png"), "selfie", "selfie.png");

        var response = await client.PostAsync("/api/verifications", content);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<CreateVerificationResponse>();
        Assert.NotNull(payload);
        Assert.Equal(VerificationStatus.PassportValidationFailed, payload!.Status);
        Assert.NotNull(payload.PassportValidation);
        Assert.False(payload.PassportValidation!.IsLikelyPassport);
        Assert.Null(payload.Result);
    }

    [Fact]
    public async Task PostVerification_WhenDeclaredCountryDoesNotMatchDetectedCountry_ReturnsReviewRequired()
    {
        using var client = _factory.CreateClient();
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent("passport"), "documentType");
        content.Add(new StringContent("USA"), "countryCode");
        content.Add(CreateImageContent("id.png"), "idDocument", "id.png");
        content.Add(CreateImageContent("selfie.png"), "selfie", "selfie.png");

        var response = await client.PostAsync("/api/verifications", content);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<CreateVerificationResponse>();
        Assert.NotNull(payload);
        Assert.Equal(VerificationStatus.ReviewRequired, payload!.Status);
        Assert.Null(payload.Result);
        Assert.Equal("Declared document metadata requires manual review.", payload.FailureReason);
    }

    private static StreamContent CreateImageContent(string fileName)
    {
        var content = new StreamContent(new MemoryStream([1, 2, 3, 4]));
        content.Headers.ContentType = new("image/png");
        return content;
    }
}

public sealed class VerificationApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(IIdentityMlClient));
            services.RemoveAll(typeof(IDatabaseInitializer));

            services.Configure<StorageOptions>(options =>
            {
                options.UploadRoot = Path.Combine(Path.GetTempPath(), "biometric-identity-tests", Guid.NewGuid().ToString("N"));
            });

            services.AddScoped<IIdentityMlClient, FakeIdentityMlClient>();
            services.AddScoped<IDatabaseInitializer, TestDatabaseInitializer>();
        });
    }

    private sealed class FakeIdentityMlClient : IIdentityMlClient
    {
        public Task<PassportValidationModel> ValidatePassportAsync(
            string idDocumentPath,
            string documentType,
            string? countryCode,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new PassportValidationModel
            {
                IsLikelyPassport = true,
                DetectedCountry = "United Kingdom",
                IssuingCountryCode = "GBR",
                MrzDetected = true,
                ChecksumValid = true,
                ConfidenceScore = 0.94,
                ValidationMessages =
                [
                    "Passport heuristics passed for this demo workflow.",
                    "Detected issuing country: United Kingdom."
                ],
                DocumentType = "P",
                PassportNumber = "123456789",
                DateOfBirth = "1990-01-01",
                ExpirationDate = "2030-01-01",
                HolderSurname = "DOE",
                HolderGivenNames = "JANE",
                NationalityCode = "GBR",
                RawMrz = "P<GBRDOE<<JANE<<<<<<<<<<<<<<<<<<<<<<<<<<<<\n1234567897GBR9001012F3001019<<<<<<<<<<<<<<00"
            });
        }

        public Task<FaceMatchResponse> MatchFacesAsync(string idDocumentPath, string selfiePath, CancellationToken cancellationToken)
        {
            return Task.FromResult(new FaceMatchResponse
            {
                SimilarityScore = 0.86,
                IsMatch = true,
                Message = "Faces matched in integration test."
            });
        }
    }

    internal sealed class InvalidPassportMlClient : IIdentityMlClient
    {
        public Task<PassportValidationModel> ValidatePassportAsync(
            string idDocumentPath,
            string documentType,
            string? countryCode,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new PassportValidationModel
            {
                IsLikelyPassport = false,
                DetectedCountry = null,
                IssuingCountryCode = null,
                MrzDetected = false,
                ChecksumValid = false,
                ConfidenceScore = 0.11,
                ValidationMessages =
                [
                    "Document failed passport validation heuristics.",
                    "No MRZ candidate was found near the bottom of the document."
                ]
            });
        }

        public Task<FaceMatchResponse> MatchFacesAsync(string idDocumentPath, string selfiePath, CancellationToken cancellationToken)
            => throw new InvalidOperationException("Biometric matching should not run when passport validation fails.");
    }

    private sealed class TestDatabaseInitializer(AppDbContext dbContext) : IDatabaseInitializer
    {
        public Task InitializeAsync() => dbContext.Database.EnsureCreatedAsync();
    }
}
