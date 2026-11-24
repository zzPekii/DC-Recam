using CampSingle.Models.Entities;

namespace CampSingle.Repository.Interfaces;

public interface IMediaRepository
{
    Task<MediaAsset?> GetByIdAsync(int mediaId, CancellationToken cancellationToken = default);

    Task<string?> GetListingOwnerIdAsync(int listingCaseId, CancellationToken cancellationToken = default);

    Task DeleteAsync(MediaAsset mediaAsset, CancellationToken cancellationToken = default);
}
