using CampSingle.Models.Entities;
using CampSingle.Repository.Interfaces;
using CampSingle.Service.Interfaces;

namespace CampSingle.Service.Services;

public sealed class MediaService : IMediaService
{
    private readonly IMediaRepository _mediaRepository;
    private readonly IMediaAuditService _auditService;

    public MediaService(IMediaRepository mediaRepository, IMediaAuditService auditService)
    {
        _mediaRepository = mediaRepository;
        _auditService = auditService;
    }

    public async Task<DeleteMediaResult> DeleteAsync(int mediaId, string companyUserId, CancellationToken cancellationToken = default)
    {
        // 1. Find media asset
        var media = await _mediaRepository.GetByIdAsync(mediaId, cancellationToken);

        if (media is null)
        {
            return DeleteMediaResult.NotFound;
        }

        // 2. Find the owner of the associated listing
        var ownerId = await _mediaRepository.GetListingOwnerIdAsync(media.ListingCaseId, cancellationToken);

        if (ownerId is null)
        {
            return DeleteMediaResult.NotFound;
        }

        // 3. Verify photography company ownership
        if (ownerId != companyUserId)
        {
            return DeleteMediaResult.Forbidden;
        }

        // 4. Prepare audit history before deletion
        var history = new MediaDeletionHistory
        {
            MediaAssetId = media.Id,
            ListingCaseId = media.ListingCaseId,
            MediaUrl = media.MediaUrl,
            DeletedByUserId = companyUserId,
            DeletedAtUtc = DateTime.UtcNow,
            Action = "MediaDeleted"
        };

        // 5. Delete media record from SQL Server
        await _mediaRepository.DeleteAsync(media, cancellationToken);

        // 6. Record deletion history in MongoDB
        await _auditService.RecordDeletionAsync(history, cancellationToken);

        return DeleteMediaResult.Success;
    }
}
