namespace CampSingle.Service.Auditing;

public interface IRegistrationAuditService
{
    Task RecordRegistrationAsync(
        RegistrationAuditEvent auditEvent,
        CancellationToken cancellationToken = default);
}
