using CampSingle.Models.Entities;
using CampSingle.Repository.Interfaces;
using CampSingle.Service.Services;
using Moq;

namespace CampSingle.Tests.Unit.Services;

public sealed class CaseContactServiceTests
{
    private readonly Mock<IListingCaseRepository> _listingCaseRepositoryMock;
    private readonly Mock<ICaseContactRepository> _caseContactRepositoryMock;
    private readonly CaseContactService _service;

    public CaseContactServiceTests()
    {
        _listingCaseRepositoryMock = new Mock<IListingCaseRepository>();
        _caseContactRepositoryMock = new Mock<ICaseContactRepository>();

        _service = new CaseContactService(
            _listingCaseRepositoryMock.Object,
            _caseContactRepositoryMock.Object);
    }

    [Fact]
    public async Task GetByListingCaseIdAsync_MissingListing_ReturnsNull()
    {
        _listingCaseRepositoryMock
            .Setup(repository => repository.GetDetailsByIdAsync(
                10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ListingCase?)null);

        var result = await _service.GetByListingCaseIdAsync(
            10,
            "company-1",
            true);

        Assert.Null(result);
        _caseContactRepositoryMock.Verify(
            repository => repository.GetByListingCaseIdAsync(
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetByListingCaseIdAsync_OwnerCompany_ReturnsMappedContacts()
    {
        const int listingCaseId = 10;
        var listingCase = CreateListingCase(listingCaseId, "company-1");
        var contacts = new List<CaseContact>
        {
            new()
            {
                ContactId = 1,
                ListingCaseId = listingCaseId,
                FirstName = "John",
                LastName = "Smith",
                CompanyName = "ABC Company",
                Email = "john@example.com",
                PhoneNumber = "0400000000"
            }
        };

        SetupListing(listingCase);
        SetupContacts(listingCaseId, contacts);

        var result = await _service.GetByListingCaseIdAsync(
            listingCaseId,
            "company-1",
            true);

        var contact = Assert.Single(result!);
        Assert.Equal(1, contact.ContactId);
        Assert.Equal(listingCaseId, contact.ListingCaseId);
        Assert.Equal("John", contact.FirstName);
        Assert.Equal("Smith", contact.LastName);
        Assert.Equal("ABC Company", contact.CompanyName);
        Assert.Equal("john@example.com", contact.Email);
        Assert.Equal("0400000000", contact.PhoneNumber);
    }

    [Fact]
    public async Task GetByListingCaseIdAsync_AssignedAgent_ReturnsContacts()
    {
        const int listingCaseId = 11;
        var listingCase = CreateListingCase(listingCaseId, "company-1");
        listingCase.AgentListingCases.Add(new AgentListingCase
        {
            AgentId = "agent-1",
            ListingCaseId = listingCaseId
        });

        SetupListing(listingCase);
        SetupContacts(listingCaseId, new List<CaseContact>
        {
            new()
            {
                ContactId = 2,
                ListingCaseId = listingCaseId,
                FirstName = "Alex",
                LastName = "Lee"
            }
        });

        var result = await _service.GetByListingCaseIdAsync(
            listingCaseId,
            "agent-1",
            false);

        Assert.Equal(2, Assert.Single(result!).ContactId);
    }

    [Fact]
    public async Task GetByListingCaseIdAsync_UnrelatedUser_ThrowsForbidden()
    {
        const int listingCaseId = 12;
        SetupListing(CreateListingCase(listingCaseId, "company-1"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.GetByListingCaseIdAsync(
                listingCaseId,
                "other-user",
                true));

        _caseContactRepositoryMock.Verify(
            repository => repository.GetByListingCaseIdAsync(
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetByListingCaseIdAsync_OwnerWithNoContacts_ReturnsEmptyList()
    {
        const int listingCaseId = 13;
        SetupListing(CreateListingCase(listingCaseId, "company-1"));
        SetupContacts(listingCaseId, []);

        var result = await _service.GetByListingCaseIdAsync(
            listingCaseId,
            "company-1",
            true);

        Assert.NotNull(result);
        Assert.Empty(result!);
    }

    [Fact]
    public async Task AddAsync_MissingListing_ReturnsNullWithoutSaving()
    {
        _listingCaseRepositoryMock.Setup(r => r.GetDetailsByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ListingCase?)null);

        var result = await _service.AddAsync(10, "agent-1",
            new() { FirstName = "Alex", LastName = "Lee", Email = "alex@example.com" });

        Assert.Null(result);
        _caseContactRepositoryMock.VerifyNoOtherCalls();
    }

    private void SetupListing(ListingCase listingCase)
    {
        _listingCaseRepositoryMock
            .Setup(repository => repository.GetDetailsByIdAsync(
                listingCase.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(listingCase);
    }

    private void SetupContacts(
        int listingCaseId,
        IReadOnlyList<CaseContact> contacts)
    {
        _caseContactRepositoryMock
            .Setup(repository => repository.GetByListingCaseIdAsync(
                listingCaseId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(contacts);
    }

    private static ListingCase CreateListingCase(int id, string ownerId)
    {
        return new ListingCase
        {
            Id = id,
            UserId = ownerId,
            Title = "Contact Test Listing",
            Street = "1 Test Street",
            City = "Sydney",
            State = "NSW",
            Postcode = "2000"
        };
    }
}
