using System.Net;
using System.Net.Http.Json;
using CampSingle.Models.Enums;
using CampSingle.Service.DTOs.ListingCases;

namespace CampSingle.Tests;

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
