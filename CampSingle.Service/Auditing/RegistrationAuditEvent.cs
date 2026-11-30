namespace CampSingle.Service.Auditing;

public sealed class RegistrationAuditEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public string EventType { get; init; } = "AgentRegistered";
    public string UserId { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string AgentFirstName { get; init; } = string.Empty;
    public string AgentLastName { get; init; } = string.Empty;
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
    public string? IpAddress { get; init; }
    public string? UserAgent { get; init; }
    public string? CreatedByUserId { get; init; }
}
