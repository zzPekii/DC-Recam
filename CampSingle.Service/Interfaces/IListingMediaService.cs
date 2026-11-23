using CampSingle.Service.DTOs.ListingCases;

namespace CampSingle.Service.Interfaces;

public interface IListingMediaService
{
    Task<ListingMediaResponseDto?> GetByListingCaseIdAsync(
        int listingCaseId,
        string userId,
        bool isPhotographyCompany,
        CancellationToken cancellationToken = default);
}
