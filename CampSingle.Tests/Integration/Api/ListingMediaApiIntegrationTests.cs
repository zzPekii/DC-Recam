using System.Net;
using System.Net.Http.Json;
using CampSingle.DataAccess.Data;
using CampSingle.Models.Entities;
using CampSingle.Models.Enums;
using CampSingle.Service.DTOs.ListingCases;
using CampSingle.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace CampSingle.Tests.Integration.Api;

public sealed class ListingMediaApiIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ListingMediaApiIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetMedia_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/listingcases/1/media");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetMedia_InvalidListingId_ReturnsBadRequest()
    {
        using var client = CreateAuthenticatedClient("company-invalid-id");

        var response = await client.GetAsync("/api/listingcases/0/media");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetMedia_OwnerCompany_ReturnsActiveMediaGroupedByType()
    {
        var ownerId = $"company-{Guid.NewGuid():N}";
        var listingCaseId = await SeedListingWithMediaAsync(ownerId);

        using var client = CreateAuthenticatedClient(ownerId);
        var response = await client.GetAsync(
            $"/api/listingcases/{listingCaseId}/media");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<ListingMediaResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(listingCaseId, result!.ListingCaseId);
        var group = Assert.Single(result.Groups);
        Assert.Equal(MediaType.Unspecified.ToString(), group.MediaType);
        var media = Assert.Single(group.Items);
        Assert.Equal("/media/active.jpg", media.FileUrl);
        Assert.Equal(MediaType.Unspecified.ToString(), media.MediaType);
    }

    [Fact]
    public async Task GetMedia_AssignedAgent_ReturnsMedia()
    {
        var ownerId = $"company-{Guid.NewGuid():N}";
        var agentId = $"agent-{Guid.NewGuid():N}";
        var listingCaseId = await SeedListingWithMediaAsync(
            ownerId,
            agentId: agentId);

        using var client = CreateAuthenticatedClient(agentId, "Agent");
        var response = await client.GetAsync(
            $"/api/listingcases/{listingCaseId}/media");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content
            .ReadFromJsonAsync<ListingMediaResponseDto>();
        Assert.NotNull(result);
        Assert.Single(result!.Groups);
    }

    [Fact]
    public async Task GetMedia_ListingsRoute_AssignedAgent_ReturnsMedia()
    {
        var ownerId = $"company-{Guid.NewGuid():N}";
        var agentId = $"agent-{Guid.NewGuid():N}";
        var listingCaseId = await SeedListingWithMediaAsync(
            ownerId,
            agentId: agentId);

        using var client = CreateAuthenticatedClient(agentId, "Agent");
        var response = await client.GetAsync(
            $"/api/listings/{listingCaseId}/media");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<ListingMediaResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(listingCaseId, result!.ListingCaseId);
        Assert.Single(result.Groups);
    }

    [Fact]
    public async Task GetMedia_RootListingsRoute_AssignedAgent_ReturnsMedia()
    {
        var ownerId = $"company-{Guid.NewGuid():N}";
        var agentId = $"agent-{Guid.NewGuid():N}";
        var listingCaseId = await SeedListingWithMediaAsync(
            ownerId,
            agentId: agentId);

        using var client = CreateAuthenticatedClient(agentId, "Agent");
        var response = await client.GetAsync(
            $"/listings/{listingCaseId}/media");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetMedia_UnrelatedCompany_ReturnsForbidden()
    {
        var ownerId = $"company-{Guid.NewGuid():N}";
        var listingCaseId = await SeedListingWithMediaAsync(ownerId);

        using var client = CreateAuthenticatedClient(
            $"other-company-{Guid.NewGuid():N}");
        var response = await client.GetAsync(
            $"/api/listingcases/{listingCaseId}/media");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetMedia_UnassignedAgent_ReturnsForbidden()
    {
        var ownerId = $"company-{Guid.NewGuid():N}";
        var listingCaseId = await SeedListingWithMediaAsync(ownerId);

        using var client = CreateAuthenticatedClient(
            $"agent-{Guid.NewGuid():N}", "Agent");
        var response = await client.GetAsync(
            $"/api/listingcases/{listingCaseId}/media");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetMedia_MissingOrDeletedListing_ReturnsNotFound()
    {
        var missingClient = CreateAuthenticatedClient(
            $"company-{Guid.NewGuid():N}");
        var missingResponse = await missingClient.GetAsync(
            "/api/listingcases/999999/media");
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);

        var deletedOwnerId = $"company-{Guid.NewGuid():N}";
        var deletedListingCaseId = await SeedListingWithMediaAsync(
            deletedOwnerId,
            isDeleted: true);
        using var deletedClient = CreateAuthenticatedClient(deletedOwnerId);

        var deletedResponse = await deletedClient.GetAsync(
            $"/api/listingcases/{deletedListingCaseId}/media");

        Assert.Equal(HttpStatusCode.NotFound, deletedResponse.StatusCode);
    }

    private HttpClient CreateAuthenticatedClient(string userId, string role = "Photography Company")
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Auth", "true");
        client.DefaultRequestHeaders.Add("X-Test-User", userId);
        client.DefaultRequestHeaders.Add("X-Test-Role", role);
        return client;
    }

    private async Task<int> SeedListingWithMediaAsync(
        string ownerId,
        string? agentId = null,
        bool isDeleted = false)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var listingCase = new ListingCase
        {
            Title = "Media Integration Test Listing",
            Street = "1 Media Street",
            City = "Sydney",
            State = "NSW",
            Postcode = "2000",
            UserId = ownerId,
            IsDeleted = isDeleted
        };

        db.ListingCases.Add(listingCase);
        await db.SaveChangesAsync();

        db.MediaAssets.AddRange(
            new MediaAsset
            {
                ListingCaseId = listingCase.Id,
                UserId = ownerId,
                MediaType = MediaType.Unspecified,
                MediaUrl = "/media/active.jpg",
                IsDeleted = false
            },
            new MediaAsset
            {
                ListingCaseId = listingCase.Id,
                UserId = ownerId,
                MediaType = MediaType.Unspecified,
                MediaUrl = "/media/deleted.jpg",
                IsDeleted = true
            });

        if (agentId is not null)
        {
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
