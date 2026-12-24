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

    [Theory]
    [InlineData("alex@example.com", null)]
    [InlineData(null, "0400000001")]
    public async Task AddContact_AssignedAgent_CreatesReadableContact(string? email, string? phone)
    {
        var agentId = Guid.NewGuid().ToString();
        var id = await SeedListingWithContactsAsync(Guid.NewGuid().ToString(), agentId);
        using var client = CreateAuthenticatedClient(agentId, "Agent");
        var path = $"/api/listingcases/{id}/contacts";
        var response = await client.PostAsJsonAsync(path, new
        {
            FirstName = " Alex ", LastName = "Lee", Email = email, PhoneNumber = phone
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CaseContactResponseDto>();
        Assert.NotNull(created);
        Assert.True(created.ContactId > 0);
        var contacts = await client.GetFromJsonAsync<List<CaseContactResponseDto>>(path);
        var saved = Assert.Single(contacts!, contact => contact.ContactId == created.ContactId);
        Assert.Equal(id, saved.ListingCaseId);
        Assert.Equal("Alex", saved.FirstName);
        Assert.Equal("Lee", saved.LastName);
        Assert.Equal(email, saved.Email);
        Assert.Equal(phone, saved.PhoneNumber);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("Photography Company", HttpStatusCode.Forbidden)]
    [InlineData("Agent", HttpStatusCode.Forbidden)]
    public async Task AddContact_WithoutAssignmentOrRole_RejectsWrite(string? role, HttpStatusCode status)
    {
        var owner = Guid.NewGuid().ToString();
        var id = await SeedListingWithContactsAsync(owner);
        using var client = role is null ? _factory.CreateClient() : CreateAuthenticatedClient(owner, role);
        var response = await client.PostAsJsonAsync($"/api/listingcases/{id}/contacts",
            new { FirstName = "Alex", LastName = "Lee", Email = "alex@example.com" });

        Assert.Equal(status, response.StatusCode);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal("John", Assert.Single(db.CaseContacts.Where(c => c.ListingCaseId == id)).FirstName);
    }

    [Theory]
    [InlineData("Alex", null)]
    [InlineData("Alex", "invalid")]
    [InlineData("", "alex@example.com")]
    public async Task AddContact_InvalidRequest_ReturnsBadRequest(string firstName, string? email)
    {
        var agentId = Guid.NewGuid().ToString();
        var id = await SeedListingWithContactsAsync(Guid.NewGuid().ToString(), agentId);
        using var client = CreateAuthenticatedClient(agentId, "Agent");
        var response = await client.PostAsJsonAsync($"/api/listingcases/{id}/contacts",
            new { FirstName = firstName, LastName = "Lee", Email = email });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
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
