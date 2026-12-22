using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;

namespace CampSingle.Service.Auditing;

public sealed class MongoPasswordChangeAuditService : IPasswordChangeAuditService
{
    private readonly IMongoCollection<BsonDocument> _collection;
    private readonly ILogger<MongoPasswordChangeAuditService> _logger;

    public MongoPasswordChangeAuditService(string connectionString, string databaseName, ILogger<MongoPasswordChangeAuditService> logger)
    {
        var client = new MongoClient(connectionString);
        _collection = client.GetDatabase(databaseName).GetCollection<BsonDocument>("password_change_audit");
        _logger = logger;
    }


    public async Task RecordPasswordChangedAsync(string userId)
    {
        var auditEvent = new BsonDocument
        {
            { "eventType", "PasswordChanged" },
            { "userId", userId },
            { "occurredAtUtc", DateTime.UtcNow }
        };

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        
        try
        {
            await _collection.InsertOneAsync(auditEvent, cancellationToken: timeout.Token);
        }
        catch (Exception exception) when (exception is MongoException or TimeoutException or OperationCanceledException)
        {
            // catch when expection is mongo exception or time out, we append fail log msg
            _logger.LogError(exception, "Password changed but audit write failed for user {UserId}.", userId);
        }
    }
}