
namespace CampSingle.Service.DTOs.ListingCases;

public sealed class ListingMediaResponseDto
{
    public int ListingCaseId { get; init; }

    public IReadOnlyList<MediaGroupDto> Groups { get; init; } = [];
}

public sealed class MediaGroupDto
{
    public string MediaType { get; init; } = string.Empty;

    public IReadOnlyList<MediaAssetDto> Items { get; init; } = [];
}

public sealed class MediaAssetDto
{
    public int Id { get; init; }

    public string MediaType { get; init; } = string.Empty;

    public string FileUrl { get; init; } = string.Empty;
}
