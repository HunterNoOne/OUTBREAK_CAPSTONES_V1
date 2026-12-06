using Outbreak.Api.DTOs.Auth;

namespace Outbreak.Api.Services;

public interface IAuthService
{
    Task<(bool Success, string Message, LoginResponse? Data)> LoginWithEmailPasswordAsync(LoginRequest request);
    Task<UserProfileDto> VerifyAndUpsertAsync(string idToken);
    Task<UserProfileDto> LoginWithGoogleAsync(string idToken);
    Task<ValidateSessionResponse> ValidateSessionAsync(ValidateSessionRequest request);
}
