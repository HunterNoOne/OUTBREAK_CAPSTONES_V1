using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Outbreak.Api.Services;

public sealed class CloudinaryStorageService : ICloudinaryStorageService
{
    private readonly HttpClient _http;
    private readonly string _cloudName;
    private readonly string _apiKey;
    private readonly string _apiSecret;

    public CloudinaryStorageService(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        _cloudName = configuration["Cloudinary:CloudName"]
            ?? Environment.GetEnvironmentVariable("CLOUDINARY_CLOUD_NAME")
            ?? string.Empty;
        _apiKey = configuration["Cloudinary:ApiKey"]
            ?? Environment.GetEnvironmentVariable("CLOUDINARY_API_KEY")
            ?? string.Empty;
        _apiSecret = configuration["Cloudinary:ApiSecret"]
            ?? Environment.GetEnvironmentVariable("CLOUDINARY_API_SECRET")
            ?? string.Empty;
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_cloudName) &&
        !string.IsNullOrWhiteSpace(_apiKey) &&
        !string.IsNullOrWhiteSpace(_apiSecret);

    public async Task<string> UploadImageAsync(IFormFile file, string folder, CancellationToken ct = default)
    {
        if (!IsConfigured)
            throw new InvalidOperationException("Cloudinary credentials are not configured.");

        long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        string cleanFolder = string.IsNullOrWhiteSpace(folder) ? "outbreak/characters" : folder.Trim();
        string toSign = $"folder={cleanFolder}&timestamp={timestamp}{_apiSecret}";
        string signature = ComputeSha1Hex(toSign);

        using var form = new MultipartFormDataContent();
        await using var fileStream = file.OpenReadStream();
        using var streamContent = new StreamContent(fileStream);

        form.Add(streamContent, "file", file.FileName);
        form.Add(new StringContent(_apiKey), "api_key");
        form.Add(new StringContent(timestamp.ToString()), "timestamp");
        form.Add(new StringContent(cleanFolder), "folder");
        form.Add(new StringContent(signature), "signature");

        string endpoint = $"https://api.cloudinary.com/v1_1/{_cloudName}/image/upload";
        using var response = await _http.PostAsync(endpoint, form, ct);
        string body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Cloudinary upload failed ({(int)response.StatusCode}): {body}");

        using var doc = JsonDocument.Parse(body);
        if (doc.RootElement.TryGetProperty("secure_url", out var urlProp) && !string.IsNullOrWhiteSpace(urlProp.GetString()))
        {
            return urlProp.GetString()!;
        }

        throw new InvalidOperationException("Cloudinary response did not contain secure_url.");
    }

    private static string ComputeSha1Hex(string input)
    {
        byte[] hash = SHA1.HashData(Encoding.UTF8.GetBytes(input));
        var sb = new StringBuilder(hash.Length * 2);
        foreach (byte b in hash)
            sb.Append(b.ToString("x2"));
        return sb.ToString();
    }
}
