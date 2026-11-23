using System.Net;
using System.Net.Http.Json;
using CampSingle.DataAccess.Data;
using CampSingle.Models.Entities;
using CampSingle.Service.DTOs.ListingCases;
using CampSingle.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace CampSingle.Tests.Integration.Api;

public sealed class CaseContactApiIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public CaseContactApiIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetContacts_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(
            "/api/listingcases/1/contacts");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetContacts_InvalidListingId_ReturnsBadRequest()
    {
        using var client = CreateAuthenticatedClient("company-invalid");

        var response = await client.GetAsync(
            "/api/listingcases/0/contacts");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetContacts_OwnerCompany_ReturnsContacts()
    {
        var ownerId = $"company-{Guid.NewGuid():N}";
        var listingCaseId = await SeedListingWithContactsAsync(ownerId);

        using var client = CreateAuthenticatedClient(ownerId);
        var response = await client.GetAsync(
            $"/api/listingcases/{listingCaseId}/contacts");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<List<CaseContactResponseDto>>();

        var contact = Assert.Single(result!);
        Assert.Equal(listingCaseId, contact.ListingCaseId);
        Assert.Equal("John", contact.FirstName);
        Assert.Equal("Smith", contact.LastName);
        Assert.Equal("john@example.com", contact.Email);
    }

    [Fact]
    public async Task GetContacts_AssignedAgent_ReturnsContacts()
    {
        var ownerId = $"company-{Guid.NewGuid():N}";
        var agentId = $"agent-{Guid.NewGuid():N}";
        var listingCaseId = await SeedListingWithContactsAsync(
            ownerId,
            agentId);

        using var client = CreateAuthenticatedClient(agentId, "Agent");
        var response = await client.GetAsync(
            $"/api/listingcases/{listingCaseId}/contacts");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(await response.Content
            .ReadFromJsonAsync<List<CaseContactResponseDto>>() ?? []);
    }

    [Fact]
    public async Task GetContacts_UnrelatedCompany_ReturnsForbidden()
    {
        var ownerId = $"company-{Guid.NewGuid():N}";
        var listingCaseId = await SeedListingWithContactsAsync(ownerId);

        using var client = CreateAuthenticatedClient(
            $"other-company-{Guid.NewGuid():N}");
        var response = await client.GetAsync(
            $"/api/listingcases/{listingCaseId}/contacts");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetContacts_UnassignedAgent_ReturnsForbidden()
    {
        var ownerId = $"company-{Guid.NewGuid():N}";
        var listingCaseId = await SeedListingWithContactsAsync(ownerId);

        using var client = CreateAuthenticatedClient(
            $"agent-{Guid.NewGuid():N}",
            "Agent");
        var response = await client.GetAsync(
            $"/api/listingcases/{listingCaseId}/contacts");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetContacts_MissingListing_ReturnsNotFound()
    {
        using var client = CreateAuthenticatedClient(
            $"company-{Guid.NewGuid():N}");

        var response = await client.GetAsync(
            "/api/listingcases/999999/contacts");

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

    private async Task<int> SeedListingWithContactsAsync(
        string ownerId,
        string? agentId = null)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var listingCase = new ListingCase
        {
            Title = "Contact Integration Test Listing",
            Street = "1 Contact Street",
            City = "Sydney",
            State = "NSW",
            Postcode = "2000",
            UserId = ownerId
        };

        db.ListingCases.Add(listingCase);
        await db.SaveChangesAsync();

        db.CaseContacts.Add(new CaseContact
        {
            ListingCaseId = listingCase.Id,
            FirstName = "John",
            LastName = "Smith",
            CompanyName = "ABC Company",
            Email = "john@example.com",
            PhoneNumber = "0400000000"
        });

        if (agentId is not null)
        {
            db.Agents.Add(new Agent
            {
                Id = agentId,
                AgentFirstName = "Test",
                AgentLastName = "Agent"
            });

            db.AgentListingCases.Add(new AgentListingCase
            {
                AgentId = agentId,
                ListingCaseId = listingCase.Id
            });
        }

        await db.SaveChangesAsync();
        return listingCase.Id;
    }
}
