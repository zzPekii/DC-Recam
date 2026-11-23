using System.Net;
using System.Net.Http.Json;
using CampSingle.DataAccess.Data;
using CampSingle.Models.Entities;
using CampSingle.Service.DTOs.Auth;
using CampSingle.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace CampSingle.Tests.Integration.Api;

public sealed class CurrentUserApiIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public CurrentUserApiIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetCurrentUser_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_UnknownUser_ReturnsUnauthorized()
    {
        using var client = CreateAuthenticatedClient(
            "missing-user",
            "Agent");

        var response = await client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_Company_ReturnsOwnedListingIds()
    {
        var userId = $"company-{Guid.NewGuid():N}";
        var ownedId = await SeedUserAndListingAsync(
            userId,
            isDeletedUser: false,
            isDeletedListing: false);
        var deletedListingId = await SeedListingAsync(
            userId,
            isDeleted: true);

        using var client = CreateAuthenticatedClient(
            userId,
            "Photography Company");

        var response = await client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<CurrentUserResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(userId, result!.Id);
        Assert.Contains("Photography Company", result.Roles);
        Assert.Contains(ownedId, result.ListingCaseIds);
        Assert.DoesNotContain(deletedListingId, result.ListingCaseIds);
    }

    [Fact]
    public async Task GetCurrentUser_Agent_ReturnsAssignedListingIdsOnly()
    {
        var userId = $"agent-{Guid.NewGuid():N}";
        var assignedId = await SeedListingAsync(
            $"company-{Guid.NewGuid():N}",
            isDeleted: false);
        var unassignedId = await SeedListingAsync(
            $"company-{Guid.NewGuid():N}",
            isDeleted: false);
        var deletedAssignedId = await SeedListingAsync(
            $"company-{Guid.NewGuid():N}",
            isDeleted: true);

        await SeedUserAsync(userId, isDeleted: false);
        await SeedAgentAssignmentAsync(userId, assignedId);
        await SeedAgentAssignmentAsync(userId, unassignedId, shouldAssign: false);
        await SeedAgentAssignmentAsync(userId, deletedAssignedId);

        using var client = CreateAuthenticatedClient(userId, "Agent");

        var response = await client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<CurrentUserResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(userId, result!.Id);
        Assert.Contains("Agent", result.Roles);
        Assert.Contains(assignedId, result.ListingCaseIds);
        Assert.DoesNotContain(unassignedId, result.ListingCaseIds);
        Assert.DoesNotContain(deletedAssignedId, result.ListingCaseIds);
    }

    [Fact]
    public async Task GetCurrentUser_DeletedUser_ReturnsUnauthorized()
    {
        var userId = $"deleted-{Guid.NewGuid():N}";
        await SeedUserAsync(userId, isDeleted: true);

        using var client = CreateAuthenticatedClient(userId, "Agent");

        var response = await client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private HttpClient CreateAuthenticatedClient(
        string userId,
        string role)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Auth", "true");
        client.DefaultRequestHeaders.Add("X-Test-User", userId);
        client.DefaultRequestHeaders.Add("X-Test-Role", role);
        return client;
    }

    private async Task<int> SeedUserAndListingAsync(
        string userId,
        bool isDeletedUser,
        bool isDeletedListing)
    {
        await SeedUserAsync(userId, isDeletedUser);
        return await SeedListingAsync(userId, isDeletedListing);
    }

    private async Task SeedUserAsync(string userId, bool isDeleted)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        db.Users.Add(new ApplicationUser
        {
            Id = userId,
            UserName = $"{userId}@test.local",
            Email = $"{userId}@test.local",
            IsDeleted = isDeleted
        });

        await db.SaveChangesAsync();
    }

    private async Task<int> SeedListingAsync(
        string ownerId,
        bool isDeleted)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var listing = new ListingCase
        {
            Title = "Current User Test Listing",
            Street = "1 Test Street",
            City = "Sydney",
            State = "NSW",
            Postcode = "2000",
            UserId = ownerId,
            IsDeleted = isDeleted
        };

        db.ListingCases.Add(listing);
        await db.SaveChangesAsync();

        return listing.Id;
    }

    private async Task SeedAgentAssignmentAsync(
        string agentId,
        int listingCaseId,
        bool shouldAssign = true)
    {
        if (!shouldAssign)
        {
            return;
        }

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        db.AgentListingCases.Add(new AgentListingCase
        {
            AgentId = agentId,
            ListingCaseId = listingCaseId
        });

        await db.SaveChangesAsync();
    }
}
