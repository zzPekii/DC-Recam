using CampSingle.Models.Entities;
using CampSingle.Repository.Interfaces;
using CampSingle.Service.Interfaces;
using CampSingle.Service.Services;
using Moq;

namespace CampSingle.Tests.Unit.Services;

public sealed class MediaServiceTests
{
    private readonly Mock<IMediaRepository> _repositoryMock = new();
    private readonly Mock<IMediaAuditService> _auditMock = new();
    private readonly MediaService _service;

    public MediaServiceTests()
    {
        _service = new MediaService(_repositoryMock.Object, _auditMock.Object);
    }

    [Fact]
    public async Task DeleteAsync_Owner_DeletesMediaAndRecordsMongoAudit()
    {
        var media = new MediaAsset
        {
            Id = 12,
            ListingCaseId = 34,
            MediaUrl = "/media/photo.jpg"
        };
        _repositoryMock.Setup(x => x.GetByIdAsync(12, It.IsAny<CancellationToken>()))
            .ReturnsAsync(media);
        _repositoryMock.Setup(x => x.GetListingOwnerIdAsync(34, It.IsAny<CancellationToken>()))
            .ReturnsAsync("company-1");

        var result = await _service.DeleteAsync(12, "company-1");

        Assert.Equal(DeleteMediaResult.Success, result);
        _repositoryMock.Verify(x => x.DeleteAsync(media, It.IsAny<CancellationToken>()), Times.Once);
        _auditMock.Verify(x => x.RecordDeletionAsync(
            It.Is<MediaDeletionHistory>(h =>
                h.MediaAssetId == 12 &&
                h.ListingCaseId == 34 &&
                h.MediaUrl == "/media/photo.jpg" &&
                h.DeletedByUserId == "company-1" &&
                h.Action == "MediaDeleted"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_MediaDoesNotExist_ReturnsNotFoundAndDoesNotAudit()
    {
        _repositoryMock.Setup(x => x.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((MediaAsset?)null);

        var result = await _service.DeleteAsync(99, "company-1");

        Assert.Equal(DeleteMediaResult.NotFound, result);
        _repositoryMock.Verify(x => x.GetListingOwnerIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        _auditMock.Verify(x => x.RecordDeletionAsync(It.IsAny<MediaDeletionHistory>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_ListingOwnerDoesNotMatch_ReturnsForbiddenWithoutDeleteOrAudit()
    {
        var media = new MediaAsset { Id = 12, ListingCaseId = 34, MediaUrl = "/media/photo.jpg" };
        _repositoryMock.Setup(x => x.GetByIdAsync(12, It.IsAny<CancellationToken>())).ReturnsAsync(media);
        _repositoryMock.Setup(x => x.GetListingOwnerIdAsync(34, It.IsAny<CancellationToken>())).ReturnsAsync("other-company");

        var result = await _service.DeleteAsync(12, "company-1");

        Assert.Equal(DeleteMediaResult.Forbidden, result);
        _repositoryMock.Verify(x => x.DeleteAsync(It.IsAny<MediaAsset>(), It.IsAny<CancellationToken>()), Times.Never);
        _auditMock.Verify(x => x.RecordDeletionAsync(It.IsAny<MediaDeletionHistory>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_RepositoryFailure_PropagatesAndDoesNotAudit()
    {
        _repositoryMock.Setup(x => x.GetByIdAsync(12, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SQL failure"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.DeleteAsync(12, "company-1"));
        _auditMock.Verify(x => x.RecordDeletionAsync(It.IsAny<MediaDeletionHistory>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_AuditFailure_PropagatesAfterDelete()
    {
        var media = new MediaAsset { Id = 12, ListingCaseId = 34, MediaUrl = "/media/photo.jpg" };
        _repositoryMock.Setup(x => x.GetByIdAsync(12, It.IsAny<CancellationToken>())).ReturnsAsync(media);
        _repositoryMock.Setup(x => x.GetListingOwnerIdAsync(34, It.IsAny<CancellationToken>())).ReturnsAsync("company-1");
        _auditMock.Setup(x => x.RecordDeletionAsync(It.IsAny<MediaDeletionHistory>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Mongo failure"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.DeleteAsync(12, "company-1"));
        _repositoryMock.Verify(x => x.DeleteAsync(media, It.IsAny<CancellationToken>()), Times.Once);
    }
}
