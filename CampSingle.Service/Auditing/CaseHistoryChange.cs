namespace CampSingle.Service.Auditing;

public sealed class CaseHistoryChange
{
    public string Field { get; init; } = string.Empty;

    public string? OldValue { get; init; }

    public string? NewValue { get; init; }
}