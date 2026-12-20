namespace Outbreak.Api.Services;

public interface ICloudinaryStorageService
{
    bool IsConfigured { get; }
    Task<string> UploadImageAsync(IFormFile file, string folder, CancellationToken ct = default);
}
