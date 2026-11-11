using CampSingle.Service.DTOs.Auth;

namespace CampSingle.Service.Interfaces;

// define authtication operations for application user
public interface IAuthService
{
    Task<IReadOnlyList<string>> RegisterAsync(
        RegisterRequestDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);

    // response is nullable
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request);
}
