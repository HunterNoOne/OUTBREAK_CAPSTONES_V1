namespace Outbreak.Api.Services;

public interface IRequestAuthenticator
{
    Task<string?> AuthenticateAsync(HttpRequest request);
}
