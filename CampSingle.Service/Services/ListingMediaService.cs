using CampSingle.Repository.Interfaces;
using CampSingle.Service.DTOs.ListingCases;
using CampSingle.Service.Interfaces;

namespace CampSingle.Service.Services;

public sealed class ListingMediaService : IListingMediaService
{
    private readonly IListingMediaRepository _repository;

    public ListingMediaService(IListingMediaRepository repository)
    {
        _repository = repository;
    }

    public async Task<ListingMediaResponseDto?> GetByListingCaseIdAsync(int listingCaseId, string userId, bool isPhotographyCompany, CancellationToken cancellationToken = default)
    {

        var exists = await _repository.ExistsAsync(
            listingCaseId,
            cancellationToken);

        if (!exists)
        {
            return null;
        }

        var hasAccess = await _repository.HasAccessAsync(
            listingCaseId,
            userId,
            isPhotographyCompany,
            cancellationToken);

        if (!hasAccess)
        {
            throw new UnauthorizedAccessException(
                "You do not have permission to access this listing case.");
        }

        // Retrieve all media files
        var media = await _repository.GetByListingCaseIdAsync(
            listingCaseId,
            cancellationToken);

        // Group media files by media type
        var groups = media
            .GroupBy(x => x.MediaType.ToString())
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new MediaGroupDto
            {
                MediaType = g.Key,
                Items = g.Select(x => new MediaAssetDto
                {
                    Id = x.Id,
                    MediaType = x.MediaType.ToString(),
                    FileUrl = x.MediaUrl
                }).ToList()
            })
            .ToList();

        return new ListingMediaResponseDto
        {
            ListingCaseId = listingCaseId,
            Groups = groups
        };
    }
}
