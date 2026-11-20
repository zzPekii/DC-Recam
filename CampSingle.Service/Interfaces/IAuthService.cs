using CampSingle.Service.DTOs.Auth;
using CampSingle.Service.DTOs.Common;

namespace CampSingle.Service.Interfaces;

// define authtication operations for application user
public interface IAuthService
{
    Task<IReadOnlyList<string>> RegisterAsync(RegisterRequestDto request, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);

    // response is nullable
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request);

    Task<PaginatedResponseDto<UserResponseDto>> GetUsersAsync(GetUsersQueryDto query, CancellationToken cancellationToken = default);

    Task<CurrentUserResponseDto?> GetCurrentUserAsync(
        string userId, 
        IReadOnlyCollection<string> roles, 
        CancellationToken cancellationToken = default);
}
