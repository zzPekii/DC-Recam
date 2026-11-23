using System.Net;
using System.Net.Http.Json;
using CampSingle.DataAccess.Data;
using CampSingle.Models.Entities;
using CampSingle.Models.Enums;
using CampSingle.Service.DTOs.ListingCases;
using CampSingle.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace CampSingle.Tests.Integration.Api;

public class ListingCaseApiIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ListingCaseApiIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreateListingCase_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/listingcases",
            CreateRequest());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateListingCase_WithPhotographyCompany_ReturnsCreated()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Auth", "true");

        var response = await client.PostAsJsonAsync(
            "/api/listingcases",
            CreateRequest());

        var responseBody = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            $"Expected 201 Created but received {(int)response.StatusCode}: {responseBody}");

        var result = await response.Content
            .ReadFromJsonAsync<ListingCaseResponseDto>();

        Assert.NotNull(result);
        Assert.True(result!.Id > 0);
        Assert.Equal("Integration Test House", result.Title);
        Assert.Equal(ListingCaseStatus.Created, result.ListingCaseStatus);
    }

    [Fact]
    public async Task DeleteListingCase_EnforcesOwnershipAndRecordsAudit()
    {
        using var ownerClient = CreateAuthenticatedClient("delete-owner");
        var createResponse = await ownerClient.PostAsJsonAsync(
            "/api/listingcases", CreateRequest());
        var created = await createResponse.Content
            .ReadFromJsonAsync<ListingCaseResponseDto>();

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(created);

        using var otherCompanyClient = CreateAuthenticatedClient("other-company");
        var forbidden = await otherCompanyClient.DeleteAsync(
            $"/api/listingcases/{created!.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var deleted = await ownerClient.DeleteAsync(
            $"/api/listingcases/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);

        var nonexistent = await ownerClient.DeleteAsync(
            $"/api/listingcases/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, nonexistent.StatusCode);

        var history = _factory.Services
            .GetRequiredService<CampSingle.Service.Auditing.ICaseHistoryService>()
            as RecordingCaseHistoryService;
        Assert.NotNull(history);
        var deleteEvent = Assert.Single(history.Events, e =>
            e.ListingCaseId == created.Id && e.Action == "Deleted");
        Assert.Equal("delete-owner", deleteEvent.AdminUserId);
    }

    [Fact]
    public async Task GetListingCaseDetails_Owner_ReturnsDetails()
    {
        using var ownerClient = CreateAuthenticatedClient("details-owner");

        var createResponse = await ownerClient.PostAsJsonAsync(
            "/api/listingcases", CreateRequest());
        var created = await createResponse.Content
            .ReadFromJsonAsync<ListingCaseResponseDto>();

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(created);

        var response = await ownerClient.GetAsync(
            $"/api/listingcases/{created!.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<ListingCaseDetailsResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(created.Id, result!.Id);
        Assert.Equal("Integration Test House", result.Title);
        Assert.Equal("1 Test Street", result.Address.Street);
        Assert.Equal(PropertyType.House, result.PropertyAttributes.PropertyType);
        Assert.Equal(ListingCaseStatus.Created, result.Status);
    }

    [Fact]
    public async Task GetListingCaseDetails_UnrelatedCompany_ReturnsForbidden()
    {
        using var ownerClient = CreateAuthenticatedClient("details-owner-2");

        var createResponse = await ownerClient.PostAsJsonAsync(
            "/api/listingcases", CreateRequest());
        var created = await createResponse.Content
            .ReadFromJsonAsync<ListingCaseResponseDto>();

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(created);

        using var otherClient = CreateAuthenticatedClient("details-other-company");
        var response = await otherClient.GetAsync(
            $"/api/listingcases/{created!.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetListingCaseDetails_AssignedAgent_ReturnsDetails()
    {
        using var ownerClient = CreateAuthenticatedClient("details-agent-owner");

        var createResponse = await ownerClient.PostAsJsonAsync(
            "/api/listingcases", CreateRequest());
        var created = await createResponse.Content
            .ReadFromJsonAsync<ListingCaseResponseDto>();

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(created);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            db.Agents.Add(new Agent
            {
                Id = "details-agent",
                AgentFirstName = "Alex",
                AgentLastName = "Lee"
            });

            db.AgentListingCases.Add(new AgentListingCase
            {
                AgentId = "details-agent",
                ListingCaseId = created!.Id
            });

            await db.SaveChangesAsync();
        }

        using var agentClient = CreateAuthenticatedClient(
            "details-agent", "Agent");
        var response = await agentClient.GetAsync(
            $"/api/listingcases/{created!.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<ListingCaseDetailsResponseDto>();

        Assert.NotNull(result);
        Assert.Contains(result!.Agents, agent => agent.Id == "details-agent");
    }

    [Fact]
    public async Task GetListingCaseDetails_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/listingcases/999999");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ChangeListingCaseStatus_ValidTransition_ReturnsOkAndRecordsAudit()
    {
        using var ownerClient = CreateAuthenticatedClient("status-owner");

        var createResponse = await ownerClient.PostAsJsonAsync(
            "/api/listingcases", CreateRequest());
        var created = await createResponse.Content
            .ReadFromJsonAsync<ListingCaseResponseDto>();

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(created);

        var response = await PatchStatusAsync(
            ownerClient,
            created!.Id,
            ListingCaseStatus.Pending);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<ChangeListingCaseStatusResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(created.Id, result!.ListingCaseId);
        Assert.Equal(ListingCaseStatus.Created, result.PreviousStatus);
        Assert.Equal(ListingCaseStatus.Pending, result.Status);
        Assert.Equal("status-owner", result.OperatorUserId);
        Assert.Equal("Photography Company", result.OperatorRole);

        var history = _factory.Services
            .GetRequiredService<CampSingle.Service.Auditing.ICaseHistoryService>()
            as RecordingCaseHistoryService;
        Assert.NotNull(history);
        var statusEvent = Assert.Single(history!.Events, e =>
            e.ListingCaseId == created.Id &&
            e.Action == "StatusChanged");
        Assert.Equal("status-owner", statusEvent.OperatorUserId);
        Assert.Equal("Photography Company", statusEvent.OperatorRole);
        Assert.Contains(statusEvent.Changes, change =>
            change.OldValue == "Created" &&
            change.NewValue == "Pending");
    }

    [Fact]
    public async Task ChangeListingCaseStatus_SkipsWorkflowStep_ReturnsBadRequest()
    {
        using var ownerClient = CreateAuthenticatedClient("status-invalid");

        var createResponse = await ownerClient.PostAsJsonAsync(
            "/api/listingcases", CreateRequest());
        var created = await createResponse.Content
            .ReadFromJsonAsync<ListingCaseResponseDto>();

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(created);

        var response = await PatchStatusAsync(
            ownerClient,
            created!.Id,
            ListingCaseStatus.InReview);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ChangeListingCaseStatus_UnrelatedCompany_ReturnsForbidden()
    {
        using var ownerClient = CreateAuthenticatedClient("status-owner-2");

        var createResponse = await ownerClient.PostAsJsonAsync(
            "/api/listingcases", CreateRequest());
        var created = await createResponse.Content
            .ReadFromJsonAsync<ListingCaseResponseDto>();

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(created);

        using var otherClient = CreateAuthenticatedClient("status-other");
        var response = await PatchStatusAsync(
            otherClient,
            created!.Id,
            ListingCaseStatus.Pending);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ChangeListingCaseStatus_MissingListing_ReturnsNotFound()
    {
        using var ownerClient = CreateAuthenticatedClient("status-missing");

        var response = await PatchStatusAsync(
            ownerClient,
            999999,
            ListingCaseStatus.Pending);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ChangeListingCaseStatus_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await PatchStatusAsync(
            client,
            999999,
            ListingCaseStatus.Pending);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<HttpResponseMessage> PatchStatusAsync(
        HttpClient client,
        int listingCaseId,
        ListingCaseStatus status)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"/api/listingcases/{listingCaseId}/status")
        {
            Content = JsonContent.Create(new
            {
                status
            })
        };

        return await client.SendAsync(request);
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

    private static CreateListingCaseRequestDto CreateRequest()
    {
        return new CreateListingCaseRequestDto
        {
            Title = "Integration Test House",
            Description = "Created by an integration test.",
            Street = "1 Test Street",
            City = "Sydney",
            State = "NSW",
            Postcode = "2000",
            Longitude = 151.2093m,
            Latitude = -33.8688m,
            Price = 900000m,
            Bedrooms = 3,
            Bathrooms = 2,
            Garages = 1,
            FloorArea = 150,
            PropertyType = PropertyType.House,
            SaleCategory = SaleCategory.ForSale
        };
    }
}
