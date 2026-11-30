using System.Security.Claims;
using CampSingle.DataAccess.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using CampSingle.Models.Entities;
using CampSingle.Service.Interfaces;
using CampSingle.Service.Auditing;

namespace CampSingle.Tests.Infrastructure;

public sealed class CustomWebApplicationFactory
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase("CampSingle.IntegrationTests"));
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ICaseHistoryService>();
            services.AddSingleton<ICaseHistoryService, RecordingCaseHistoryService>();
            services.RemoveAll<IMediaAuditService>();
            services.AddSingleton<IMediaAuditService, RecordingMediaAuditService>();
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender, RecordingEmailSender>();
            services.RemoveAll<IRegistrationAuditService>();
            services.AddSingleton<IRegistrationAuditService, RecordingRegistrationAuditService>();
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.TestScheme;
                options.DefaultChallengeScheme = TestAuthHandler.TestScheme;
            }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                TestAuthHandler.TestScheme,
                _ => { });
        });
    }
}

internal sealed class TestAuthHandler
    : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string TestScheme = "IntegrationTest";

    public TestAuthHandler(
        Microsoft.Extensions.Options.IOptionsMonitor<AuthenticationSchemeOptions> options,
        Microsoft.Extensions.Logging.ILoggerFactory logger,
        System.Text.Encodings.Web.UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.ContainsKey("X-Test-Auth"))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var userId = Request.Headers.TryGetValue("X-Test-User", out var userHeader)
            ? userHeader.ToString()
            : "integration-test-user";
        var role = Request.Headers.TryGetValue("X-Test-Role", out var roleHeader)
            ? roleHeader.ToString()
            : "Photography Company";

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Role, role)
        };

        var identity = new ClaimsIdentity(claims, TestScheme);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, TestScheme);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

internal sealed class RecordingCaseHistoryService : ICaseHistoryService
{
    public List<CaseHistoryEvent> Events { get; } = [];

    public Task RecordAsync(
        CaseHistoryEvent historyEvent,
        CancellationToken cancellationToken = default)
    {
        Events.Add(historyEvent);
        return Task.CompletedTask;
    }
}

internal sealed class RecordingMediaAuditService : IMediaAuditService
{
    public List<MediaDeletionHistory> Events { get; } = [];

    public Task RecordDeletionAsync(
        MediaDeletionHistory history,
        CancellationToken cancellationToken = default)
    {
        Events.Add(history);
        return Task.CompletedTask;
    }
}

internal sealed class RecordingEmailSender : IEmailSender
{
    public List<(string Email, string FirstName, string Password)> Messages { get; } = [];
    public bool ShouldFail { get; set; }

    public Task SendAgentWelcomeEmailAsync(
        string recipientEmail,
        string firstName,
        string initialPassword,
        CancellationToken cancellationToken = default)
    {
        if (ShouldFail)
        {
            throw new InvalidOperationException("Email delivery failed.");
        }

        Messages.Add((recipientEmail, firstName, initialPassword));
        return Task.CompletedTask;
    }
}

internal sealed class RecordingRegistrationAuditService : IRegistrationAuditService
{
    public List<RegistrationAuditEvent> Events { get; } = [];

    public Task RecordRegistrationAsync(
        RegistrationAuditEvent auditEvent,
        CancellationToken cancellationToken = default)
    {
        Events.Add(auditEvent);
        return Task.CompletedTask;
    }
}
