using Outbreak.Api.DTOs.Auth;

namespace Outbreak.Api.Services;

public interface IAuthService
{
    Task<(bool Success, string Message)> SendRegisterOtpAsync(RegisterSendOtpRequest request);
    Task<(bool Success, string Message, LoginResponse? Data)> ConfirmRegisterAsync(RegisterConfirmRequest request);
    Task<(bool Success, string Message)> SendForgotPasswordOtpAsync(ForgotPasswordSendOtpRequest request);
    Task<(bool Success, string Message)> ConfirmForgotPasswordAsync(ForgotPasswordConfirmRequest request);
    Task<(bool Success, string Message, LoginResponse? Data)> LoginWithEmailPasswordAsync(LoginRequest request);
    Task<UserProfileDto> VerifyAndUpsertAsync(string idToken);
    Task<UserProfileDto> LoginWithGoogleAsync(string idToken);
    Task<UserProfileDto?> GetProfileAsync(string uid);
    Task<(bool Success, int StatusCode, string Message, string? Username)> UpdateUsernameAsync(string uid, string? username);
}
