using CampSingle.DataAccess.Data;
using CampSingle.Models.Entities;
using CampSingle.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CampSingle.Repository.Repositories;

public sealed class MediaRepository : IMediaRepository
{
    private readonly ApplicationDbContext _dbContext;

    public MediaRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<MediaAsset?> GetByIdAsync(int mediaId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.MediaAssets
            .FirstOrDefaultAsync(
                x => x.Id == mediaId && !x.IsDeleted,
                cancellationToken);
    }

    public async Task<string?> GetListingOwnerIdAsync(int listingCaseId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ListingCases
            .AsNoTracking()
            .Where(x => x.Id == listingCaseId && !x.IsDeleted)
            .Select(x => x.UserId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task DeleteAsync(MediaAsset mediaAsset, CancellationToken cancellationToken = default)
    {
        _dbContext.MediaAssets.Remove(mediaAsset);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
