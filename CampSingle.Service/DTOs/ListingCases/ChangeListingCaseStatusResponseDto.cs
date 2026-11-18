using CampSingle.Models.Enums;

namespace CampSingle.Service.DTOs.ListingCases;

public sealed class ChangeListingCaseStatusResponseDto
{
    public int ListingCaseId { get; init; }

    public ListingCaseStatus PreviousStatus { get; init; }

    public ListingCaseStatus Status { get; init; }

    public string OperatorUserId { get; init; } = string.Empty;

    public string OperatorRole { get; init; } = string.Empty;

    public DateTime ChangedAtUtc { get; init; }
}