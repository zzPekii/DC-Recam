using System.ComponentModel.DataAnnotations;
using CampSingle.Models.Entities;
using CampSingle.Models.Enums;
using CampSingle.Repository.Interfaces;
using CampSingle.Service.Auditing;
using CampSingle.Service.DTOs.ListingCases;
using CampSingle.Service.Services;

namespace CampSingle.Tests.Unit.Services;

public class ListingCaseServiceTests
{
    [Fact]
    public async Task CreateAsync_ValidRequest_CreatesListingCase()
    {
        var repository = new FakeListingCaseRepository();
        var service = CreateService(repository);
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
        var service = CreateService(repository);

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
        var service = CreateService(repository);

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
        var service = CreateService(repository);

        var result = await service.GetPagedByCompanyAsync("company-1", 2, 10);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("Company Listing", Assert.Single(result.Items).Title);
        Assert.Equal("company-1", repository.LastCompanyId);
        Assert.Null(repository.LastAgentId);
    }

    [Fact]
    public async Task GetPagedByAgentAsync_InvalidPage_ThrowsArgumentException()
    {
        var service = CreateService(new FakeListingCaseRepository());

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetPagedByAgentAsync("agent-1", 0, 20));
    }

    [Fact]
    public async Task UpdateAsync_ValidRequest_UpdatesListingCaseAndRecordsHistory()
    {
        var repository = new FakeListingCaseRepository
        {
            ListingCaseToReturn = new ListingCase
            {
                Id = 11,
                Title = "Old title",
                Description = "Old description",
                Street = "1 Old Street",
                City = "Sydney",
                State = "NSW",
                Postcode = "2000",
                Price = 500000,
                Bedrooms = 2,
                Bathrooms = 1,
                Garages = 1,
                FloorArea = 100,
                PropertyType = PropertyType.House,
                SaleCategory = SaleCategory.ForSale,
                ListCaseStatus = ListingCaseStatus.Created,
                UserId = "company-1"
            }
        };
        var history = new FakeCaseHistoryService();
        var service = new ListingCaseService(repository, history);

        var result = await service.UpdateAsync(
            11,
            new UpdateListingCaseRequestDto
            {
                Title = "Updated title",
                Description = "Updated description",
                Street = "2 New Street",
                City = "Melbourne",
                State = "VIC",
                Postcode = "3000",
                Price = 650000,
                Bedrooms = 3,
                Bathrooms = 2,
                Garages = 2,
                FloorArea = 140,
                PropertyType = PropertyType.Apartment,
                SaleCategory = SaleCategory.ForSale
            },
            "admin-1");

        Assert.Equal("Updated title", result.Title);
        Assert.Equal("Melbourne", result.City);
        Assert.Equal(650000, result.Price);
        Assert.Same(repository.ListingCaseToReturn, repository.UpdatedListingCase);
        Assert.NotNull(history.RecordedEvent);
        Assert.Equal(11, history.RecordedEvent!.ListingCaseId);
        Assert.Equal("admin-1", history.RecordedEvent.AdminUserId);
        Assert.Contains(history.RecordedEvent.Changes, change =>
            change.Field == "Title" &&
            change.OldValue == "Old title" &&
            change.NewValue == "Updated title");
    }

    [Fact]
    public async Task UpdateAsync_MissingListingCase_ThrowsKeyNotFoundException()
    {
        var service = CreateService(new FakeListingCaseRepository());

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.UpdateAsync(
                999,
                new UpdateListingCaseRequestDto
                {
                    Title = "Updated title",
                    Street = "1 Test Street",
                    City = "Sydney",
                    State = "NSW",
                    Postcode = "2000",
                    PropertyType = PropertyType.House,
                    SaleCategory = SaleCategory.ForSale
                },
                "admin-1"));
    }

    [Fact]
    public async Task GetDetailAsync_Owner_ReturnsListingDetails()
    {
        var listingCase = CreateDetailsListingCase();
        var repository = new FakeListingCaseRepository
        {
            ListingCaseToReturn = listingCase
        };
        var service = CreateService(repository);

        var result = await service.GetDetailAsync(10, "company-1");

        Assert.Equal(10, result.Id);
        Assert.Equal("Sydney House", result.Title);
        Assert.Equal("1 Test Street", result.Address.Street);
        Assert.Equal(PropertyType.House, result.PropertyAttributes.PropertyType);
        Assert.Equal(ListingCaseStatus.Created, result.Status);
        Assert.Single(result.Media);
        Assert.Single(result.Agents);
        Assert.Equal("agent-1", result.Agents[0].Id);
    }

    [Fact]
    public async Task GetDetailAsync_AssignedAgent_ReturnsListingDetails()
    {
        var repository = new FakeListingCaseRepository
        {
            ListingCaseToReturn = CreateDetailsListingCase()
        };
        var service = CreateService(repository);

        var result = await service.GetDetailAsync(10, "agent-1");

        Assert.Equal(10, result.Id);
        Assert.Equal("Sydney House", result.Title);
    }

    [Fact]
    public async Task GetDetailAsync_UnrelatedUser_ThrowsForbidden()
    {
        var repository = new FakeListingCaseRepository
        {
            ListingCaseToReturn = CreateDetailsListingCase()
        };
        var service = CreateService(repository);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.GetDetailAsync(10, "other-user"));
    }

    [Fact]
    public async Task GetDetailAsync_MissingListing_ThrowsNotFound()
    {
        var service = CreateService(new FakeListingCaseRepository());

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.GetDetailAsync(999, "company-1"));
    }

    [Theory]
    [InlineData(ListingCaseStatus.Created, ListingCaseStatus.Pending)]
    [InlineData(ListingCaseStatus.Pending, ListingCaseStatus.InReview)]
    [InlineData(ListingCaseStatus.InReview, ListingCaseStatus.Delivered)]
    public async Task ChangeStatusAsync_ValidTransition_UpdatesAndAudits(
        ListingCaseStatus currentStatus,
        ListingCaseStatus newStatus)
    {
        var listingCase = new ListingCase
        {
            Id = 20,
            UserId = "company-1",
            ListCaseStatus = currentStatus
        };
        var repository = new FakeListingCaseRepository
        {
            ListingCaseToReturn = listingCase
        };
        var history = new FakeCaseHistoryService();
        var service = CreateService(repository, history);

        var result = await service.ChangeStatusAsync(
            20,
            newStatus,
            "company-1",
            "Photography Company");

        Assert.Equal(20, result.ListingCaseId);
        Assert.Equal(currentStatus, result.PreviousStatus);
        Assert.Equal(newStatus, result.Status);
        Assert.Equal(newStatus, listingCase.ListCaseStatus);
        Assert.Same(listingCase, repository.UpdatedListingCase);

        Assert.NotNull(history.RecordedEvent);
        Assert.Equal("StatusChanged", history.RecordedEvent!.Action);
        Assert.Equal("company-1", history.RecordedEvent.OperatorUserId);
        Assert.Equal("Photography Company", history.RecordedEvent.OperatorRole);
        var change = Assert.Single(history.RecordedEvent.Changes);
        Assert.Equal("ListCaseStatus", change.Field);
        Assert.Equal(currentStatus.ToString(), change.OldValue);
        Assert.Equal(newStatus.ToString(), change.NewValue);
    }

    [Theory]
    [InlineData(ListingCaseStatus.Created, ListingCaseStatus.Created)]
    [InlineData(ListingCaseStatus.Created, ListingCaseStatus.InReview)]
    [InlineData(ListingCaseStatus.Pending, ListingCaseStatus.Created)]
    [InlineData(ListingCaseStatus.Delivered, ListingCaseStatus.Pending)]
    public async Task ChangeStatusAsync_InvalidTransition_ThrowsValidationException(
        ListingCaseStatus currentStatus,
        ListingCaseStatus newStatus)
    {
        var repository = new FakeListingCaseRepository
        {
            ListingCaseToReturn = new ListingCase
            {
                Id = 20,
                UserId = "company-1",
                ListCaseStatus = currentStatus
            }
        };
        var history = new FakeCaseHistoryService();
        var service = CreateService(repository, history);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.ChangeStatusAsync(
                20,
                newStatus,
                "company-1",
                "Photography Company"));

        Assert.Null(repository.UpdatedListingCase);
        Assert.Null(history.RecordedEvent);
    }

    [Fact]
    public async Task ChangeStatusAsync_AssignedAgent_CanChangeStatus()
    {
        var listingCase = new ListingCase
        {
            Id = 21,
            UserId = "company-1",
            ListCaseStatus = ListingCaseStatus.Created,
            AgentListingCases =
            [
                new AgentListingCase
                {
                    AgentId = "agent-1",
                    ListingCaseId = 21
                }
            ]
        };
        var repository = new FakeListingCaseRepository
        {
            ListingCaseToReturn = listingCase
        };
        var service = CreateService(repository);

        var result = await service.ChangeStatusAsync(
            21,
            ListingCaseStatus.Pending,
            "agent-1",
            "Agent");

        Assert.Equal(ListingCaseStatus.Pending, result.Status);
    }

    [Fact]
    public async Task ChangeStatusAsync_UnrelatedUser_ThrowsForbidden()
    {
        var repository = new FakeListingCaseRepository
        {
            ListingCaseToReturn = new ListingCase
            {
                Id = 22,
                UserId = "company-1",
                ListCaseStatus = ListingCaseStatus.Created
            }
        };
        var service = CreateService(repository);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.ChangeStatusAsync(
                22,
                ListingCaseStatus.Pending,
                "other-user",
                "Photography Company"));
    }

    private static ListingCase CreateDetailsListingCase()
    {
        return new ListingCase
        {
            Id = 10,
            Title = "Sydney House",
            Street = "1 Test Street",
            City = "Sydney",
            State = "NSW",
            Postcode = "2000",
            PropertyType = PropertyType.House,
            SaleCategory = SaleCategory.ForSale,
            ListCaseStatus = ListingCaseStatus.Created,
            UserId = "company-1",
            MediaAssets =
            [
                new MediaAsset
                {
                    Id = 20,
                    MediaUrl = "https://example.com/front.jpg",
                    MediaType = MediaType.Unspecified,
                    IsHero = true
                }
            ],
            AgentListingCases =
            [
                new AgentListingCase
                {
                    AgentId = "agent-1",
                    ListingCaseId = 10,
                    Agent = new Agent
                    {
                        Id = "agent-1",
                        AgentFirstName = "Alex",
                        AgentLastName = "Lee"
                    }
                }
            ]
        };
    }

    private static ListingCaseService CreateService(
        FakeListingCaseRepository repository,
        FakeCaseHistoryService? history = null)
    {
        return new ListingCaseService(
            repository,
            history ?? new FakeCaseHistoryService());
    }

    private sealed class FakeListingCaseRepository : IListingCaseRepository
    {
        public ListingCase? SavedListingCase { get; private set; }
        public ListingCase? ListingCaseToReturn { get; init; }
        public ListingCase? UpdatedListingCase { get; private set; }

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

        public Task DeleteAsync(ListingCase listingCase, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<ListingCase?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(ListingCaseToReturn);
        }

        public Task<ListingCase?> GetDetailsByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(ListingCaseToReturn);
        }

        public Task<ListingCase?> GetByIdWithAssignmentsAsync(int id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(ListingCaseToReturn);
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

        public Task UpdateAsync(ListingCase listingCase, CancellationToken cancellationToken = default)
        {
            UpdatedListingCase = listingCase;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeCaseHistoryService : ICaseHistoryService
    {
        public CaseHistoryEvent? RecordedEvent { get; private set; }

        public Task RecordAsync(
            CaseHistoryEvent historyEvent,
            CancellationToken cancellationToken = default)
        {
            RecordedEvent = historyEvent;
            return Task.CompletedTask;
        }
    }
}
