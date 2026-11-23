
using CampSingle.DataAccess.Data;
using CampSingle.Models.Entities;
using CampSingle.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CampSingle.Repository.Repositories;

public sealed class ListingMediaRepository : IListingMediaRepository
{
    private readonly ApplicationDbContext _dbContext;

    public ListingMediaRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExistsAsync(int listingCaseId, CancellationToken cancellationToken = default)
    {
        return _dbContext.ListingCases
            .AsNoTracking()
            .AnyAsync(
                x => x.Id == listingCaseId && !x.IsDeleted,
                cancellationToken);
    }

    public Task<bool> HasAccessAsync(int listingCaseId, string userId, bool isPhotographyCompany, CancellationToken cancellationToken = default)
    {
        return _dbContext.ListingCases
            .AsNoTracking()
            .AnyAsync(
                x => x.Id == listingCaseId &&
                     !x.IsDeleted &&
                     (isPhotographyCompany
                         ? x.UserId == userId
                         : x.AgentListingCases.Any(
                             a => a.AgentId == userId)),
                cancellationToken);
    }

    public async Task<IReadOnlyList<MediaAsset>> GetByListingCaseIdAsync(int listingCaseId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.MediaAssets
            .AsNoTracking()
            .Where(x => x.ListingCaseId == listingCaseId && !x.IsDeleted)
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }
}
