using BiometricIdentity.Api.Data;
using BiometricIdentity.Api.Services;
using BiometricIdentity.Api.Services.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace BiometricIdentity.Api.Tests;

public sealed class VerificationServiceTests
{
    [Fact]
    public async Task CreateAsync_PersistsCompletedResult_AndAuditLogs()
    {
        await using var dbContext = CreateDbContext();
        var service = new VerificationService(
            dbContext,
            new FakeLocalFileStorage(),
            new FakeIdentityMlClient(
                passportValidation: CreateValidPassportValidation(),
                faceMatchResponse: new FaceMatchResponse
                {
                    SimilarityScore = 0.91,
                    IsMatch = true,
                    Message = "Faces matched in unit test."
                }),
            NullLogger<VerificationService>.Instance);

        var result = await service.CreateAsync(
            CreateFormFile("id.png"),
            CreateFormFile("selfie.png"),
            "passport",
            "GBR",
            CancellationToken.None);

        Assert.Equal(VerificationStatus.Completed, result.Status);
        Assert.NotEqual(Guid.Empty, result.VerificationId);
        Assert.NotNull(result.MatchResult);
        Assert.NotNull(result.PassportValidation);
        Assert.Equal("passport", result.DocumentType);
        Assert.Equal("GBR", result.CountryCode);

        var request = await dbContext.VerificationRequests
            .Include(x => x.Result)
            .Include(x => x.PassportValidationResult)
            .Include(x => x.AuditLogs)
            .SingleAsync();

        Assert.Equal(VerificationStatus.Completed, request.Status);
        Assert.Equal("passport", request.DeclaredDocumentType);
        Assert.Equal("GBR", request.DeclaredCountryCode);
        Assert.True(request.PassportValidationResult!.IsLikelyPassport);
        Assert.Equal("United Kingdom", request.PassportValidationResult.DetectedCountry);
        Assert.Equal(0.91, request.Result!.SimilarityScore, 3);
        Assert.Equal("High", request.Result.ConfidenceLevel);
        Assert.Equal(4, request.AuditLogs.Count);
    }

    [Fact]
    public async Task CreateAsync_WhenPassportValidationFails_StopsBeforeFaceMatch()
    {
        await using var dbContext = CreateDbContext();
        var service = new VerificationService(
            dbContext,
            new FakeLocalFileStorage(),
            new FakeIdentityMlClient(
                passportValidation: new PassportValidationResponse
                {
                    IsLikelyPassport = false,
                    DetectedCountry = null,
                    IssuingCountryCode = null,
                    MrzDetected = false,
                    ChecksumValid = false,
                    ConfidenceScore = 0.18,
                    ValidationMessages =
                    [
                        "Document failed passport validation heuristics.",
                        "No MRZ candidate was found near the bottom of the document."
                    ]
                }),
            NullLogger<VerificationService>.Instance);

        var result = await service.CreateAsync(
            CreateFormFile("id.png"),
            CreateFormFile("selfie.png"),
            "passport",
            "GBR",
            CancellationToken.None);

        Assert.Equal(VerificationStatus.PassportValidationFailed, result.Status);
        Assert.Equal("Passport validation failed.", result.FailureReason);
        Assert.NotNull(result.PassportValidation);
        Assert.Null(result.MatchResult);

        var request = await dbContext.VerificationRequests
            .Include(x => x.PassportValidationResult)
            .Include(x => x.AuditLogs)
            .SingleAsync();

        Assert.Equal(VerificationStatus.PassportValidationFailed, request.Status);
        Assert.NotNull(request.PassportValidationResult);
        Assert.Equal(3, request.AuditLogs.Count);
        Assert.Contains(request.AuditLogs, x => x.EventType == "SuspiciousUploadRejected");
    }

    [Fact]
    public async Task CreateAsync_WhenBiometricStepFails_MarksRequestFailed_AndStoresAuditLog()
    {
        await using var dbContext = CreateDbContext();
        var service = new VerificationService(
            dbContext,
            new FakeLocalFileStorage(),
            new ThrowingIdentityMlClient(CreateValidPassportValidation(), "No face found in uploaded selfie image."),
            NullLogger<VerificationService>.Instance);

        var result = await service.CreateAsync(
            CreateFormFile("id.png"),
            CreateFormFile("selfie.png"),
            "passport",
            "GBR",
            CancellationToken.None);

        Assert.Equal(VerificationStatus.Failed, result.Status);
        Assert.Equal("No face found in uploaded selfie image.", result.FailureReason);
        Assert.NotNull(result.PassportValidation);

        var request = await dbContext.VerificationRequests
            .Include(x => x.PassportValidationResult)
            .Include(x => x.AuditLogs)
            .SingleAsync();

        Assert.Equal(VerificationStatus.Failed, request.Status);
        Assert.Null(request.Result);
        Assert.NotNull(request.PassportValidationResult);
        Assert.Equal(4, request.AuditLogs.Count);
        Assert.Contains(request.AuditLogs, x => x.EventType == "VerificationFailed");
    }

    [Fact]
    public async Task CreateAsync_WhenDeclaredCountryDoesNotMatchDetectedCountry_MarksReviewRequired()
    {
        await using var dbContext = CreateDbContext();
        var service = new VerificationService(
            dbContext,
            new FakeLocalFileStorage(),
            new FakeIdentityMlClient(CreateValidPassportValidation()),
            NullLogger<VerificationService>.Instance);

        var result = await service.CreateAsync(
            CreateFormFile("id.png"),
            CreateFormFile("selfie.png"),
            "passport",
            "USA",
            CancellationToken.None);

        Assert.Equal(VerificationStatus.ReviewRequired, result.Status);
        Assert.Equal("Declared document metadata requires manual review.", result.FailureReason);
        Assert.Null(result.MatchResult);

        var request = await dbContext.VerificationRequests
            .Include(x => x.AuditLogs)
            .SingleAsync();

        Assert.Equal(VerificationStatus.ReviewRequired, request.Status);
        Assert.Contains(request.AuditLogs, x => x.EventType == "DocumentMetadataMismatch");
    }

    private static PassportValidationResponse CreateValidPassportValidation()
    {
        return new PassportValidationResponse
        {
            IsLikelyPassport = true,
            DetectedCountry = "United Kingdom",
            IssuingCountryCode = "GBR",
            MrzDetected = true,
            ChecksumValid = true,
            ConfidenceScore = 0.93,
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
        };
    }

    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        return new AppDbContext(options);
    }

    private static FormFile CreateFormFile(string fileName)
    {
        var bytes = new byte[] { 1, 2, 3, 4 };
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, fileName, fileName);
    }

    private sealed class FakeLocalFileStorage : ILocalFileStorage
    {
        public async Task<StoredFile> SaveAsync(IFormFile file, CancellationToken cancellationToken)
        {
            var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}-{file.FileName}");
            await using var output = File.Create(path);
            await file.CopyToAsync(output, cancellationToken);
            return new StoredFile(file.FileName, Path.GetFileName(path), path);
        }
    }

    private sealed class FakeIdentityMlClient(
        PassportValidationResponse passportValidation,
        FaceMatchResponse? faceMatchResponse = null) : IIdentityMlClient
    {
        public Task<PassportValidationResponse> ValidatePassportAsync(
            string idDocumentPath,
            string documentType,
            string? countryCode,
            CancellationToken cancellationToken)
        {
            Assert.Equal("passport", documentType);
            return Task.FromResult(passportValidation);
        }

        public Task<FaceMatchResponse> MatchFacesAsync(string idDocumentPath, string selfiePath, CancellationToken cancellationToken)
            => Task.FromResult(faceMatchResponse ?? new FaceMatchResponse
            {
                SimilarityScore = 0.88,
                IsMatch = true,
                Message = "Faces matched in unit test."
            });
    }

    private sealed class ThrowingIdentityMlClient(
        PassportValidationResponse passportValidation,
        string message) : IIdentityMlClient
    {
        public Task<PassportValidationResponse> ValidatePassportAsync(
            string idDocumentPath,
            string documentType,
            string? countryCode,
            CancellationToken cancellationToken)
            => Task.FromResult(passportValidation);

        public Task<FaceMatchResponse> MatchFacesAsync(string idDocumentPath, string selfiePath, CancellationToken cancellationToken)
            => throw new InvalidOperationException(message);
    }
}
