namespace CampSingle.Service.Interfaces;

public interface IEmailSender
{
    Task SendAgentWelcomeEmailAsync(
        string recipientEmail,
        string firstName,
        string initialPassword,
        CancellationToken cancellationToken = default);
}
