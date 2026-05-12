using BiometricIdentity.Api.Options;
using BiometricIdentity.Api.Services.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace BiometricIdentity.Api.Services;

public sealed class LocalFileStorage(IOptions<StorageOptions> options) : ILocalFileStorage
{
    private readonly string _uploadRoot = options.Value.UploadRoot;

    public async Task<StoredFile> SaveAsync(IFormFile file, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_uploadRoot);

        var extension = Path.GetExtension(file.FileName);
        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var absolutePath = Path.Combine(_uploadRoot, storedFileName);

        // Production systems should add content-type validation, malware scanning,
        // encryption at rest, strict retention rules, and access controls here.
        await using var stream = File.Create(absolutePath);
        await file.CopyToAsync(stream, cancellationToken);

        return new StoredFile(file.FileName, storedFileName, absolutePath);
    }
}
