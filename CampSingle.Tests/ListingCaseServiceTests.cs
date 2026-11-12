using System.ComponentModel.DataAnnotations;
using CampSingle.Models.Entities;
using CampSingle.Models.Enums;
using CampSingle.Repository.Interfaces;
using CampSingle.Service.DTOs.ListingCases;
using CampSingle.Service.Services;

namespace CampSingle.Tests;

public class ListingCaseServiceTests
{
    [Fact]
    public async Task CreateAsync_ValidRequest_CreatesListingCase()
    {
        var repository = new FakeListingCaseRepository();
        var service = new ListingCaseService(repository);

        var request = new CreateListingCaseRequestDto
        {
            Title = "Modern Family House",
            Description = "A modern family property.",
            Street = "123 George Street",
            City = "Sydney",
            State = "NSW",
            Postcode = "2000",
            Longitude = 151.2093m,
            Latitude = -33.8688m,
            Price = 1200000m,
            Bedrooms = 4,
            Bathrooms = 2,
            Garages = 2,
            FloorArea = 180.5,
            PropertyType = PropertyType.House,
            SaleCategory = SaleCategory.ForSale
        };

        var result = await service.CreateAsync(request, "user-1");

        Assert.Equal(42, result.Id);
        Assert.Equal("Modern Family House", result.Title);
        Assert.Equal(ListingCaseStatus.Created, result.ListingCaseStatus);
        Assert.NotNull(repository.SavedListingCase);
        Assert.Equal("user-1", repository.SavedListingCase!.UserId);
    }

    [Fact]
    public async Task CreateAsync_WhitespaceTitle_ThrowsValidationException()
    {
        var repository = new FakeListingCaseRepository();
        var service = new ListingCaseService(repository);

        var request = new CreateListingCaseRequestDto
        {
            Title = "   ",
            PropertyType = PropertyType.House,
            SaleCategory = SaleCategory.ForSale
        };

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(request, "user-1"));

        Assert.Null(repository.SavedListingCase);
    }

    [Fact]
    public async Task GetPagedByAgentAsync_MapsItemsAndPreservesTotalCount()
    {
        var repository = new FakeListingCaseRepository
        {
            AgentItems = new[]
            {
                new ListingCase
                {
                    Id = 7,
                    Title = "Agent Listing",
                    City = "Sydney",
                    PropertyType = PropertyType.House,
                    SaleCategory = SaleCategory.ForSale,
                    ListCaseStatus = ListingCaseStatus.Created
                }
            },
            AgentTotalCount = 3
        };
        var service = new ListingCaseService(repository);

        var result = await service.GetPagedByAgentAsync("agent-1", 1, 20);

        Assert.Equal(3, result.TotalCount);
        var item = Assert.Single(result.Items);
        Assert.Equal(7, item.Id);
        Assert.Equal("Agent Listing", item.Title);
        Assert.Equal(PropertyType.House, item.PropertyType);
        Assert.Equal("agent-1", repository.LastAgentId);
    }

    [Fact]
    public async Task GetPagedByCompanyAsync_UsesCompanyRepositoryQuery()
    {
        var repository = new FakeListingCaseRepository
        {
            CompanyItems = new[]
            {
                new ListingCase
                {
                    Id = 8,
                    Title = "Company Listing",
                    City = "Melbourne",
                    PropertyType = PropertyType.Apartment,
                    SaleCategory = SaleCategory.ForSale,
                    ListCaseStatus = ListingCaseStatus.Created
                }
            },
            CompanyTotalCount = 1
        };
        var service = new ListingCaseService(repository);

        var result = await service.GetPagedByCompanyAsync("company-1", 2, 10);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("Company Listing", Assert.Single(result.Items).Title);
        Assert.Equal("company-1", repository.LastCompanyId);
        Assert.Null(repository.LastAgentId);
    }

    [Fact]
    public async Task GetPagedByAgentAsync_InvalidPage_ThrowsArgumentException()
    {
        var service = new ListingCaseService(new FakeListingCaseRepository());

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetPagedByAgentAsync("agent-1", 0, 20));
    }

    private sealed class FakeListingCaseRepository : IListingCaseRepository
    {
        public ListingCase? SavedListingCase { get; private set; }

        public IReadOnlyList<ListingCase> AgentItems { get; init; } = [];
        public int AgentTotalCount { get; init; }
        public IReadOnlyList<ListingCase> CompanyItems { get; init; } = [];
        public int CompanyTotalCount { get; init; }
        public string? LastAgentId { get; private set; }
        public string? LastCompanyId { get; private set; }

        public Task<ListingCase> CreateAsync(
            ListingCase listingCase,
            CancellationToken cancellationToken = default)
        {
            listingCase.Id = 42;
            SavedListingCase = listingCase;
            return Task.FromResult(listingCase);
        }

        public Task<(IReadOnlyList<ListingCase> Items, int TotalCount)> GetPagedByAgentAsync(string agentId, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            LastAgentId = agentId;
            return Task.FromResult((AgentItems, AgentTotalCount));
        }

        public Task<(IReadOnlyList<ListingCase> Items, int TotalCount)> GetPagedByCompanyAsync(string companyId, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            LastCompanyId = companyId;
            return Task.FromResult((CompanyItems, CompanyTotalCount));
        }
    }
}
