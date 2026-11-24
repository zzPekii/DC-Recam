using CampSingle.Models.Entities;

namespace CampSingle.Service.Interfaces;

public interface IMediaAuditService
{
    Task RecordDeletionAsync(MediaDeletionHistory history, CancellationToken cancellationToken = default);
}
