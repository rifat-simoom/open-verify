using BiometricIdentity.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace BiometricIdentity.Api.Services;

public sealed class DatabaseInitializer(AppDbContext dbContext) : IDatabaseInitializer
{
    public async Task InitializeAsync()
    {
        await dbContext.Database.EnsureCreatedAsync();

        if (!dbContext.Database.IsRelational())
        {
            return;
        }

        await dbContext.Database.ExecuteSqlRawAsync(
            """
            ALTER TABLE "VerificationRequests"
            ADD COLUMN IF NOT EXISTS "DeclaredDocumentType" character varying(64) NOT NULL DEFAULT 'passport';
            """);

        await dbContext.Database.ExecuteSqlRawAsync(
            """
            ALTER TABLE "VerificationRequests"
            ADD COLUMN IF NOT EXISTS "DeclaredCountryCode" character varying(8);
            """);

        await dbContext.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE IF NOT EXISTS "PassportValidationResults" (
                "Id" uuid NOT NULL,
                "VerificationRequestId" uuid NOT NULL,
                "IsLikelyPassport" boolean NOT NULL,
                "DetectedCountry" character varying(128),
                "IssuingCountryCode" character varying(8),
                "MrzDetected" boolean NOT NULL,
                "ChecksumValid" boolean NOT NULL,
                "ConfidenceScore" double precision NOT NULL,
                "DocumentType" character varying(16),
                "PassportNumber" character varying(32),
                "DateOfBirth" character varying(16),
                "ExpirationDate" character varying(16),
                "HolderSurname" character varying(128),
                "HolderGivenNames" character varying(256),
                "NationalityCode" character varying(8),
                "RawMrz" character varying(128),
                "ValidationMessages" character varying(4000) NOT NULL,
                "CreatedAtUtc" timestamp with time zone NOT NULL,
                CONSTRAINT "PK_PassportValidationResults" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_PassportValidationResults_VerificationRequests_VerificationRequestId"
                    FOREIGN KEY ("VerificationRequestId") REFERENCES "VerificationRequests" ("Id") ON DELETE CASCADE
            );
            """);

        await dbContext.Database.ExecuteSqlRawAsync(
            """
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_PassportValidationResults_VerificationRequestId"
            ON "PassportValidationResults" ("VerificationRequestId");
            """);
    }
}
