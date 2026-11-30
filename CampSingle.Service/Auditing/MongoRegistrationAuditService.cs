using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace CampSingle.Service.Auditing;

public sealed class MongoRegistrationAuditService : IRegistrationAuditService
{
    private readonly IMongoCollection<RegistrationAuditDocument> _collection;

    public MongoRegistrationAuditService(
        string connectionString,
        string databaseName,
        string collectionName)
    {
        var client = new MongoClient(connectionString);
        var database = client.GetDatabase(databaseName);
        _collection = database.GetCollection<RegistrationAuditDocument>(collectionName);
    }

    public Task RecordRegistrationAsync(
        RegistrationAuditEvent auditEvent,
        CancellationToken cancellationToken = default)
    {
        var document = new RegistrationAuditDocument
        {
            Id = auditEvent.EventId,
            EventType = auditEvent.EventType,
            UserId = auditEvent.UserId,
            Email = auditEvent.Email,
            AgentFirstName = auditEvent.AgentFirstName,
            AgentLastName = auditEvent.AgentLastName,
            OccurredAtUtc = auditEvent.OccurredAtUtc,
            IpAddress = auditEvent.IpAddress,
            UserAgent = auditEvent.UserAgent
            ,CreatedByUserId = auditEvent.CreatedByUserId
        };

        return _collection.InsertOneAsync(document, cancellationToken: cancellationToken);
    }

    private sealed class RegistrationAuditDocument
    {
        [BsonId]
        [BsonGuidRepresentation(GuidRepresentation.Standard)]
        public Guid Id { get; set; } = Guid.NewGuid();

        [BsonElement("eventType")]
        public string EventType { get; init; } = string.Empty;

        [BsonElement("userId")]
        public string UserId { get; init; } = string.Empty;

        [BsonElement("email")]
        public string Email { get; init; } = string.Empty;

        [BsonElement("agentFirstName")]
        public string AgentFirstName { get; init; } = string.Empty;

        [BsonElement("agentLastName")]
        public string AgentLastName { get; init; } = string.Empty;

        [BsonElement("occurredAtUtc")]
        public DateTime OccurredAtUtc { get; init; }

        [BsonElement("ipAddress")]
        public string? IpAddress { get; init; }

        [BsonElement("userAgent")]
        public string? UserAgent { get; init; }

        [BsonElement("createdByUserId")]
        public string? CreatedByUserId { get; init; }
    }
}
