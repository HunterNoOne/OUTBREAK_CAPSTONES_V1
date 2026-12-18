namespace Outbreak.Api.Services.Session;

public interface ISessionCache
{
    Task<UserSessionState?> GetAsync(string uid, CancellationToken ct = default);
    void Set(string uid, UserSessionState state);
    void Invalidate(string uid);
}
