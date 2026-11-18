using CampSingle.Models.Enums;

namespace CampSingle.Service.DTOs.ListingCases;

public sealed class ListingCaseMediaDto
{
    public int Id { get; init; }
    public MediaType MediaType { get; init; }
    public string MediaUrl { get; init; } = string.Empty;
    public DateTime UploadedAt { get; init; }
    public bool IsSelect { get; init; }
    public bool IsHero { get; init; }
}

