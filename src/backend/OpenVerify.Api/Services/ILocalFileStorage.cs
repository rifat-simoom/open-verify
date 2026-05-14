using Microsoft.AspNetCore.Http;
using OpenVerify.Api.Services.Models;

namespace OpenVerify.Api.Services;

public interface ILocalFileStorage
{
    Task<StoredFile> SaveAsync(IFormFile file, CancellationToken cancellationToken);
}
