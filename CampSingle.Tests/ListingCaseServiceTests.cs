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

    private sealed class FakeListingCaseRepository : IListingCaseRepository
    {
        public ListingCase? SavedListingCase { get; private set; }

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
            throw new NotImplementedException();
        }

        public Task<(IReadOnlyList<ListingCase> Items, int TotalCount)> GetPagedByCompanyAsync(string companyId, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }
}
