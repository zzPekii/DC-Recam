namespace CampSingle.Service.Auditing;

public sealed class CaseHistoryEvent
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public int ListingCaseId { get; init; }

    public string AdminUserId { get; init; } = string.Empty;

    public string Action { get; init; } = "Updated";

    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;

    public IReadOnlyList<CaseHistoryChange> Changes { get; init; } = [];

    public string OperatorUserId { get; init; } = string.Empty;

    public string OperatorRole { get; init; } = string.Empty;
}