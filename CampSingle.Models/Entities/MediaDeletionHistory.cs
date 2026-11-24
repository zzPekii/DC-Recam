using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace CampSingle.Models.Entities;

public sealed class MediaDeletionHistory
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int MediaAssetId { get; set; }

    public int ListingCaseId { get; set; }

    public string MediaUrl { get; set; } = string.Empty;

    public string DeletedByUserId { get; set; } = string.Empty;

    public DateTime DeletedAtUtc { get; set; }

    public string Action { get; set; } = "MediaDeleted";
}
