using Microsoft.AspNetCore.Http;
using BiometricIdentity.Api.Services.Models;

namespace BiometricIdentity.Api.Services;

public interface ILocalFileStorage
{
    Task<StoredFile> SaveAsync(IFormFile file, CancellationToken cancellationToken);
}
