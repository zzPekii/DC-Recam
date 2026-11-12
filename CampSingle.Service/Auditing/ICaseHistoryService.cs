namespace CampSingle.Service.Auditing;

public interface ICaseHistoryService
{
    Task RecordAsync(CaseHistoryEvent historyEvent, CancellationToken cancellationToken = default);
}