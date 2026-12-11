namespace Outbreak.Api.Services.Session;

public sealed record UserSessionState(string ActiveSessionId, bool IsBanned);
