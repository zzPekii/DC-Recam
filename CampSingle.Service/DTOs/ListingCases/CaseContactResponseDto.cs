namespace CampSingle.Service.DTOs.ListingCases;

public sealed class CaseContactResponseDto
{
    public int ContactId { get; init; }

    public int ListingCaseId { get; init; }

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public string? CompanyName { get; init; }

    public string? ProfileUrl { get; init; }

    public string? Email { get; init; }

    public string? PhoneNumber { get; init; }
}