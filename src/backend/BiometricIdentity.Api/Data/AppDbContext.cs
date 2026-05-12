using BiometricIdentity.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.Text.Json;

namespace BiometricIdentity.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<VerificationRequest> VerificationRequests => Set<VerificationRequest>();
    public DbSet<PassportValidationResult> PassportValidationResults => Set<PassportValidationResult>();
    public DbSet<VerificationResult> VerificationResults => Set<VerificationResult>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var stringListConverter = new ValueConverter<List<string>, string>(
            value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
            value => JsonSerializer.Deserialize<List<string>>(value, (JsonSerializerOptions?)null) ?? new List<string>());

        modelBuilder.Entity<VerificationRequest>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Status).HasMaxLength(32).IsRequired();
            entity.Property(x => x.DeclaredDocumentType).HasMaxLength(64).IsRequired();
            entity.Property(x => x.DeclaredCountryCode).HasMaxLength(8);
            entity.Property(x => x.IdDocumentOriginalFileName).HasMaxLength(260).IsRequired();
            entity.Property(x => x.IdDocumentStoredFileName).HasMaxLength(260).IsRequired();
            entity.Property(x => x.SelfieOriginalFileName).HasMaxLength(260).IsRequired();
            entity.Property(x => x.SelfieStoredFileName).HasMaxLength(260).IsRequired();
            entity.Property(x => x.FailureReason).HasMaxLength(512);

            entity.HasOne(x => x.Result)
                .WithOne(x => x.VerificationRequest)
                .HasForeignKey<VerificationResult>(x => x.VerificationRequestId);

            entity.HasOne(x => x.PassportValidationResult)
                .WithOne(x => x.VerificationRequest)
                .HasForeignKey<PassportValidationResult>(x => x.VerificationRequestId);

            entity.HasMany(x => x.AuditLogs)
                .WithOne(x => x.VerificationRequest)
                .HasForeignKey(x => x.VerificationRequestId);
        });

        modelBuilder.Entity<PassportValidationResult>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DetectedCountry).HasMaxLength(128);
            entity.Property(x => x.IssuingCountryCode).HasMaxLength(8);
            entity.Property(x => x.DocumentType).HasMaxLength(16);
            entity.Property(x => x.PassportNumber).HasMaxLength(32);
            entity.Property(x => x.DateOfBirth).HasMaxLength(16);
            entity.Property(x => x.ExpirationDate).HasMaxLength(16);
            entity.Property(x => x.HolderSurname).HasMaxLength(128);
            entity.Property(x => x.HolderGivenNames).HasMaxLength(256);
            entity.Property(x => x.NationalityCode).HasMaxLength(8);
            entity.Property(x => x.RawMrz).HasMaxLength(128);
            entity.Property(x => x.ValidationMessages)
                .HasConversion(stringListConverter)
                .HasMaxLength(4000);
        });

        modelBuilder.Entity<VerificationResult>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Message).HasMaxLength(512).IsRequired();
            entity.Property(x => x.ConfidenceLevel).HasMaxLength(32).IsRequired();
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.EventType).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Details).HasMaxLength(1024).IsRequired();
        });
    }
}
