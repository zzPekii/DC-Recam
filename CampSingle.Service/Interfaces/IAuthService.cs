using CampSingle.Service.DTOs.Auth;

namespace CampSingle.Service.Interfaces;

// define authtication operations for application user
public interface IAuthService
{
    Task<IReadOnlyList<string>> RegisterAsync(RegisterRequestDto request);

    // response is nullable
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request);
}
