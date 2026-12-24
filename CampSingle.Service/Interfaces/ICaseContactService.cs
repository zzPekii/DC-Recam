using CampSingle.Service.DTOs.ListingCases;

namespace CampSingle.Service.Interfaces;

public interface ICaseContactService
{
    Task<IReadOnlyList<CaseContactResponseDto>?> GetByListingCaseIdAsync(
        int listingCaseId,
        string userId,
        bool isPhotographyCompany,
        CancellationToken cancellationToken = default);

    Task<CaseContactResponseDto?> AddAsync(
        int listingCaseId,
        string agentId,
        AddCaseContactRequestDto request,
        CancellationToken cancellationToken = default);
}