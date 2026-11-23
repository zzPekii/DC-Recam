using CampSingle.Models.Entities;

namespace CampSingle.Repository.Interfaces;

public interface IListingMediaRepository
{
    Task<bool> ExistsAsync(
        int listingCaseId,
        CancellationToken cancellationToken = default);

    Task<bool> HasAccessAsync(
        int listingCaseId,
        string userId,
        bool isPhotographyCompany,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MediaAsset>> GetByListingCaseIdAsync(
        int listingCaseId,
        CancellationToken cancellationToken = default);
}
