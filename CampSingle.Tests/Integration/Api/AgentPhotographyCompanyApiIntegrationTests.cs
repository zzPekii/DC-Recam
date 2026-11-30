using System.Net;
using System.Net.Http.Json;
using CampSingle.DataAccess.Data;
using CampSingle.Models.Entities;
using CampSingle.Service.DTOs.PhotographyCompanies;
using CampSingle.Service.Interfaces;
using CampSingle.Service.Auditing;
using CampSingle.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace CampSingle.Tests.Integration.Api;

public sealed class AgentPhotographyCompanyApiIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AgentPhotographyCompanyApiIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task AddAgent_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/photographycompanies/agents",
            new AddAgentToPhotographyCompanyRequestDto
            {
                AgentId = "agent-1"
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateAgent_AsAgent_ReturnsForbidden()
    {
        using var client = CreateAuthenticatedClient(
            $"agent-{Guid.NewGuid():N}", "Agent");

        var response = await client.PostAsJsonAsync(
            "/api/photographycompanies/agents/create",
            new CreateAgentRequestDto
            {
                Email = $"agent-{Guid.NewGuid():N}@test.local",
                FirstName = "Test",
                LastName = "Agent"
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateAgent_SendsInitialPasswordAndReturnsNoPassword()
    {
        var companyId = $"company-{Guid.NewGuid():N}";
        await SeedAccountsAsync(companyId, agentId: null);
        var email = $"agent-{Guid.NewGuid():N}@test.local";

        using var client = CreateAuthenticatedClient(companyId);
        var response = await client.PostAsJsonAsync(
            "/api/photographycompanies/agents/create",
            new CreateAgentRequestDto
            {
                Email = email,
                FirstName = "New",
                LastName = "Agent"
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Password", body, StringComparison.OrdinalIgnoreCase);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var user = db.Users.Single(user => user.Email == email);
        Assert.True(db.Agents.Any(agent => agent.Id == user.Id));
        Assert.True(db.AgentPhotographyCompanies.Any(relation =>
            relation.AgentId == user.Id && relation.PhotographyCompanyId == companyId));

        var sender = (RecordingEmailSender)scope.ServiceProvider
            .GetRequiredService<IEmailSender>();
        Assert.Single(sender.Messages);
        Assert.NotEqual(string.Empty, sender.Messages[0].Password);
        Assert.DoesNotContain(sender.Messages[0].Password, body);

        var audit = (RecordingRegistrationAuditService)scope.ServiceProvider
            .GetRequiredService<IRegistrationAuditService>();
        Assert.Contains(audit.Events, entry =>
            entry.EventType == "AgentCreatedByPhotographyCompany" &&
            entry.UserId == user.Id &&
            entry.CreatedByUserId == companyId);
    }

    [Fact]
    public async Task CreateAgent_DuplicateEmail_ReturnsConflict()
    {
        var companyId = $"company-{Guid.NewGuid():N}";
        var email = $"duplicate-{Guid.NewGuid():N}@test.local";
        await SeedAccountsAsync(companyId, agentId: null);
        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<ApplicationUser>>();
            await userManager.CreateAsync(new ApplicationUser { UserName = email, Email = email }, "Password123!");
        }

        using var client = CreateAuthenticatedClient(companyId);
        var response = await client.PostAsJsonAsync(
            "/api/photographycompanies/agents/create",
            new CreateAgentRequestDto { Email = email, FirstName = "A", LastName = "B" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task AddAgent_AsAgent_ReturnsForbidden()
    {
        using var client = CreateAuthenticatedClient(
            $"agent-{Guid.NewGuid():N}",
            "Agent");

        var response = await client.PostAsJsonAsync(
            "/api/photographycompanies/agents",
            new AddAgentToPhotographyCompanyRequestDto
            {
                AgentId = "agent-1"
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AddAgent_NewRelation_ReturnsCreatedAndPersistsRelation()
    {
        var companyId = $"company-{Guid.NewGuid():N}";
        var agentId = $"agent-{Guid.NewGuid():N}";
        await SeedAccountsAsync(companyId, agentId);

        using var client = CreateAuthenticatedClient(companyId);
        var response = await client.PostAsJsonAsync(
            "/api/photographycompanies/agents",
            new AddAgentToPhotographyCompanyRequestDto
            {
                AgentId = agentId
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(db.AgentPhotographyCompanies.Any(
            relation => relation.AgentId == agentId &&
                        relation.PhotographyCompanyId == companyId));
    }

    [Fact]
    public async Task AddAgent_ExistingRelation_ReturnsBadRequest()
    {
        var companyId = $"company-{Guid.NewGuid():N}";
        var agentId = $"agent-{Guid.NewGuid():N}";
        await SeedAccountsAsync(companyId, agentId, relationExists: true);

        using var client = CreateAuthenticatedClient(companyId);
        var response = await client.PostAsJsonAsync(
            "/api/photographycompanies/agents",
            new AddAgentToPhotographyCompanyRequestDto
            {
                AgentId = agentId
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AddAgent_UnknownAgent_ReturnsNotFound()
    {
        var companyId = $"company-{Guid.NewGuid():N}";
        await SeedAccountsAsync(companyId, agentId: null);

        using var client = CreateAuthenticatedClient(companyId);
        var response = await client.PostAsJsonAsync(
            "/api/photographycompanies/agents",
            new AddAgentToPhotographyCompanyRequestDto
            {
                AgentId = $"missing-agent-{Guid.NewGuid():N}"
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private HttpClient CreateAuthenticatedClient(
        string userId,
        string role = "Photography Company")
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Auth", "true");
        client.DefaultRequestHeaders.Add("X-Test-User", userId);
        client.DefaultRequestHeaders.Add("X-Test-Role", role);
        return client;
    }

    private async Task SeedAccountsAsync(
        string companyId,
        string? agentId,
        bool relationExists = false)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        db.PhotographyCompanies.Add(new PhotographyCompany
        {
            Id = companyId,
            PhotographyCompanyName = "Test Photography Company"
        });

        if (agentId is not null)
        {
            db.Agents.Add(new Agent
            {
                Id = agentId,
                AgentFirstName = "Test",
                AgentLastName = "Agent"
            });
        }

        if (relationExists && agentId is not null)
        {
            db.AgentPhotographyCompanies.Add(new AgentPhotographyCompany
            {
                AgentId = agentId,
                PhotographyCompanyId = companyId
            });
        }

        await db.SaveChangesAsync();
    }
}
