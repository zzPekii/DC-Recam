
namespace CampSingle.Service.DTOs.ListingCases;

public sealed class ListingCaseAgentDto
{
    public string Id { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string? AvatarUrl { get; init; }
    public string? CompanyName { get; init; }
}