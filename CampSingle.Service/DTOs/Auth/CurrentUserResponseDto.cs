namespace CampSingle.Service.DTOs.Auth;

public sealed class CurrentUserResponseDto
{
    public string Id { get; init; } = string.Empty;

    public string? UserName { get; init; }

    public string? Email { get; init; }

    public IReadOnlyList<string> Roles { get; init; } = [];

    public IReadOnlyList<int> ListingCaseIds { get; init; } = [];

    public DateTime CreatedAt { get; init; }
}