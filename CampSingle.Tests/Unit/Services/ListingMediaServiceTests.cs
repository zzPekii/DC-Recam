using CampSingle.Models.Entities;
using CampSingle.Repository.Interfaces;
using CampSingle.Service.Services;
using Moq;
using Xunit;

namespace CampSingle.Tests.Unit.Services;

public sealed class ListingMediaServiceTests
{
    private readonly Mock<IListingMediaRepository> _repositoryMock;
    private readonly ListingMediaService _service;

    public ListingMediaServiceTests()
    {
        _repositoryMock = new Mock<IListingMediaRepository>();

        _service = new ListingMediaService(
            _repositoryMock.Object);
    }

    [Fact]
    public async Task GetByListingCaseIdAsync_ListingNotFound_ReturnsNull()
    {
        // Arrange
        const int listingCaseId = 1;
        const string userId = "company-1";

        _repositoryMock
            .Setup(x => x.ExistsAsync(listingCaseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _service.GetByListingCaseIdAsync(
            listingCaseId,
            userId,
            true);

        // Assert
        Assert.Null(result);

        _repositoryMock.Verify(
            x => x.HasAccessAsync(
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetByListingCaseIdAsync_CompanyHasAccess_ReturnsMedia()
    {
        // Arrange
        const int listingCaseId = 1;
        const string userId = "company-1";

        var media = new List<MediaAsset>
        {
            new MediaAsset
            {
                Id = 10,
                ListingCaseId = listingCaseId,
                MediaUrl = "/media/photo1.jpg"
            }
        };

        _repositoryMock
            .Setup(x => x.ExistsAsync(listingCaseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _repositoryMock
            .Setup(x => x.HasAccessAsync(
                listingCaseId,
                userId,
                true,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _repositoryMock
            .Setup(x => x.GetByListingCaseIdAsync(
                listingCaseId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(media);

        // Act
        var result = await _service.GetByListingCaseIdAsync(
            listingCaseId,
            userId,
            true);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(listingCaseId, result.ListingCaseId);
        Assert.Single(result.Groups);
        Assert.Single(result.Groups[0].Items);
        Assert.Equal("/media/photo1.jpg", result.Groups[0].Items[0].FileUrl);
    }

    [Fact]
    public async Task GetByListingCaseIdAsync_AssignedAgent_ReturnsMedia()
    {
        // Arrange
        const int listingCaseId = 2;
        const string userId = "agent-1";

        _repositoryMock
            .Setup(x => x.ExistsAsync(listingCaseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _repositoryMock
            .Setup(x => x.HasAccessAsync(
                listingCaseId,
                userId,
                false,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _repositoryMock
            .Setup(x => x.GetByListingCaseIdAsync(
                listingCaseId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MediaAsset>());

        // Act
        var result = await _service.GetByListingCaseIdAsync(
            listingCaseId,
            userId,
            false);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(listingCaseId, result.ListingCaseId);

        _repositoryMock.Verify(
            x => x.GetByListingCaseIdAsync(
                listingCaseId,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetByListingCaseIdAsync_NoPermission_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        const int listingCaseId = 3;
        const string userId = "agent-not-assigned";

        _repositoryMock
            .Setup(x => x.ExistsAsync(listingCaseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _repositoryMock
            .Setup(x => x.HasAccessAsync(
                listingCaseId,
                userId,
                false,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _service.GetByListingCaseIdAsync(
                listingCaseId,
                userId,
                false));

        _repositoryMock.Verify(
            x => x.GetByListingCaseIdAsync(
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetByListingCaseIdAsync_NoMedia_ReturnsEmptyGroups()
    {
        // Arrange
        const int listingCaseId = 4;
        const string userId = "company-1";

        _repositoryMock
            .Setup(x => x.ExistsAsync(listingCaseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _repositoryMock
            .Setup(x => x.HasAccessAsync(
                listingCaseId,
                userId,
                true,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _repositoryMock
            .Setup(x => x.GetByListingCaseIdAsync(
                listingCaseId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MediaAsset>());

        // Act
        var result = await _service.GetByListingCaseIdAsync(
            listingCaseId,
            userId,
            true);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result.Groups);
    }

    [Fact]
    public async Task GetByListingCaseIdAsync_SameMediaType_GroupsCorrectly()
    {
        // Arrange
        const int listingCaseId = 5;
        const string userId = "company-1";

        var media = new List<MediaAsset>
        {
            new MediaAsset
            {
                Id = 101,
                ListingCaseId = listingCaseId,
                MediaUrl = "/media/photo1.jpg"
            },
            new MediaAsset
            {
                Id = 102,
                ListingCaseId = listingCaseId,
                MediaUrl = "/media/photo2.jpg"
            }
        };

        _repositoryMock
            .Setup(x => x.ExistsAsync(listingCaseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _repositoryMock
            .Setup(x => x.HasAccessAsync(
                listingCaseId,
                userId,
                true,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _repositoryMock
            .Setup(x => x.GetByListingCaseIdAsync(
                listingCaseId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(media);

        // Act
        var result = await _service.GetByListingCaseIdAsync(
            listingCaseId,
            userId,
            true);

        // Assert
        Assert.NotNull(result);
        Assert.Single(result.Groups);
        Assert.Equal(2, result.Groups[0].Items.Count);

        Assert.Contains(result.Groups[0].Items,
            x => x.Id == 101);

        Assert.Contains(result.Groups[0].Items,
            x => x.Id == 102);
    }
}
