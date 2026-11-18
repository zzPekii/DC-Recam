using CampSingle.Models.Enums;

namespace CampSingle.Service.DTOs.ListingCases;

public sealed class ListingCaseDetailsResponseDto
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }

    public ListingCaseAddressDto Address { get; init; } = new();

    public ListingCasePropertyAttributesDto PropertyAttributes { get; init; } = new();

    public ListingCaseStatus Status { get; init; }

    public DateTime CreatedAt { get; init; }

    public IReadOnlyList<ListingCaseMediaDto> Media { get; init; } = [];

    public IReadOnlyList<ListingCaseAgentDto> Agents { get; init; } = [];
}