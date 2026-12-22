namespace CampSingle.Service.Auditing;

public interface IPasswordChangeAuditService
{
    Task RecordPasswordChangedAsync(string userId);
}