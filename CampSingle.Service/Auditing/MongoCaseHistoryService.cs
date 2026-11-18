using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace CampSingle.Service.Auditing;

public sealed class MongoCaseHistoryService : ICaseHistoryService
{
    private readonly IMongoCollection<CaseHistoryDocument> _collection;

    public MongoCaseHistoryService(
        string connectionString,
        string databaseName,
        string collectionName)
    {
        var client = new MongoClient(connectionString);
        var database = client.GetDatabase(databaseName);

        _collection = database.GetCollection<CaseHistoryDocument>(collectionName);
    }

    public Task RecordAsync(
        CaseHistoryEvent historyEvent,
        CancellationToken cancellationToken = default)
    {
        var document = new CaseHistoryDocument
        {
            Id = historyEvent.Id,
            ListingCaseId = historyEvent.ListingCaseId,
            AdminUserId = historyEvent.AdminUserId,
            Action = historyEvent.Action,
            OccurredAtUtc = historyEvent.OccurredAtUtc,
            Changes = historyEvent.Changes
                .Select(change => new CaseHistoryChangeDocument
                {
                    Field = change.Field,
                    OldValue = change.OldValue,
                    NewValue = change.NewValue
                })
                .ToList(),
                OperatorUserId = historyEvent.OperatorUserId,
                OperatorRole = historyEvent.OperatorRole
        };

        return _collection.InsertOneAsync(
            document,
            cancellationToken: cancellationToken);
    }

    private sealed class CaseHistoryDocument
    {
        [BsonId]
        [BsonGuidRepresentation(GuidRepresentation.Standard)]
        public Guid Id { get; set; } = Guid.NewGuid();

        [BsonElement("listingCaseId")]
        public int ListingCaseId { get; set; }

        [BsonElement("adminUserId")]
        public string AdminUserId { get; set; } = string.Empty;

        [BsonElement("action")]
        public string Action { get; set; } = string.Empty;

        [BsonElement("occurredAtUtc")]
        public DateTime OccurredAtUtc { get; set; }

        [BsonElement("changes")]
        public List<CaseHistoryChangeDocument> Changes { get; set; } = [];

        [BsonElement("operatorUserId")]
        public string OperatorUserId { get; set; } = string.Empty;

        [BsonElement("operatorRole")]
        public string OperatorRole { get; set; } = string.Empty;
    }

    private sealed class CaseHistoryChangeDocument
    {
        [BsonElement("field")]
        public string Field { get; set; } = string.Empty;

        [BsonElement("oldValue")]
        public string? OldValue { get; set; }

        [BsonElement("newValue")]
        public string? NewValue { get; set; }
    }
}