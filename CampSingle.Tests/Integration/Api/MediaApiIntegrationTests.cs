using System.Net;
using System.Net.Http.Json;
using CampSingle.DataAccess.Data;
using CampSingle.Models.Entities;
using CampSingle.Models.Enums;
using CampSingle.Service.Interfaces;
using CampSingle.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace CampSingle.Tests.Integration.Api;

public sealed class MediaApiIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public MediaApiIntegrationTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task DeleteMedia_Owner_ReturnsOkAndRecordsAudit()
    {
        var ownerId = $"company-{Guid.NewGuid():N}";
        var mediaId = await SeedMediaAsync(ownerId);
        using var client = CreateAuthenticatedClient(ownerId);

        var response = await client.DeleteAsync($"/api/media/{mediaId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.Equal(mediaId, ((System.Text.Json.JsonElement)body!["mediaId"]).GetInt32());
        var audit = _factory.Services.GetRequiredService<IMediaAuditService>();
        var recording = Assert.IsType<RecordingMediaAuditService>(audit);
        Assert.Contains(recording.Events, x => x.MediaAssetId == mediaId && x.DeletedByUserId == ownerId);
    }

    [Fact]
    public async Task DeleteMedia_Missing_ReturnsNotFound()
    {
        using var client = CreateAuthenticatedClient($"company-{Guid.NewGuid():N}");
        var response = await client.DeleteAsync("/api/media/999999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteMedia_UnrelatedCompany_ReturnsForbidden()
    {
        var ownerId = $"company-{Guid.NewGuid():N}";
        var mediaId = await SeedMediaAsync(ownerId);
        using var client = CreateAuthenticatedClient($"other-{Guid.NewGuid():N}");
        var response = await client.DeleteAsync($"/api/media/{mediaId}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeleteMedia_Agent_ReturnsForbidden()
    {
        var mediaId = await SeedMediaAsync($"company-{Guid.NewGuid():N}");
        using var client = CreateAuthenticatedClient($"agent-{Guid.NewGuid():N}", "Agent");
        var response = await client.DeleteAsync($"/api/media/{mediaId}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeleteMedia_Unauthenticated_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();
        var response = await client.DeleteAsync("/api/media/1");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DeleteMedia_InvalidId_ReturnsBadRequest()
    {
        using var client = CreateAuthenticatedClient($"company-{Guid.NewGuid():N}");
        var response = await client.DeleteAsync("/api/media/0");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private HttpClient CreateAuthenticatedClient(string userId, string role = "Photography Company")
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Auth", "true");
        client.DefaultRequestHeaders.Add("X-Test-User", userId);
        client.DefaultRequestHeaders.Add("X-Test-Role", role);
        return client;
    }

    private async Task<int> SeedMediaAsync(string ownerId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var listing = new ListingCase
        {
            Title = "Delete Media Listing", Street = "1 Test Street", City = "Sydney",
            State = "NSW", Postcode = "2000", UserId = ownerId
        };
        db.ListingCases.Add(listing);
        await db.SaveChangesAsync();
        var media = new MediaAsset
        {
            ListingCaseId = listing.Id, UserId = ownerId, MediaType = MediaType.Unspecified,
            MediaUrl = "/media/delete-me.jpg"
        };
        db.MediaAssets.Add(media);
        await db.SaveChangesAsync();
        return media.Id;
    }
}
