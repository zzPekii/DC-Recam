using System.Net;
using System.Net.Mail;
using CampSingle.Service.Interfaces;
using Microsoft.Extensions.Options;

namespace CampSingle.Service.Email;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly SmtpEmailOptions _options;

    public SmtpEmailSender(IOptions<SmtpEmailOptions> options)
    {
        _options = options.Value;
    }

    public async Task SendAgentWelcomeEmailAsync(
        string recipientEmail,
        string firstName,
        string initialPassword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.Host) ||
            string.IsNullOrWhiteSpace(_options.FromAddress))
        {
            throw new InvalidOperationException("SMTP email settings are not configured.");
        }

        using var message = new MailMessage(
            new MailAddress(_options.FromAddress),
            new MailAddress(recipientEmail))
        {
            Subject = "Your CampSingle agent account",
            Body = $"Hello {firstName},\n\nYour CampSingle agent account has been created.\nEmail: {recipientEmail}\nInitial password: {initialPassword}\n\nPlease sign in and change your password after your first login.",
            IsBodyHtml = false
        };

        using var client = new SmtpClient(_options.Host, _options.Port)
        {
            EnableSsl = _options.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(_options.Username, _options.Password)
        };

        cancellationToken.ThrowIfCancellationRequested();
        await client.SendMailAsync(message, cancellationToken);
    }
}
