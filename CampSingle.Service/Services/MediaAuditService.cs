using CampSingle.Models.Entities;
using CampSingle.Service.Interfaces;
using MongoDB.Driver;

namespace CampSingle.Service.Services;

public sealed class MediaAuditService : IMediaAuditService
{
    private readonly IMongoCollection<MediaDeletionHistory> _collection;

    public MediaAuditService(IMongoDatabase database)
    {
        _collection = database.GetCollection<MediaDeletionHistory>("MediaDeletionHistory");
    }

    public async Task RecordDeletionAsync(MediaDeletionHistory history, CancellationToken cancellationToken = default)
    {
        await _collection.InsertOneAsync(history, cancellationToken: cancellationToken);
    }
}
