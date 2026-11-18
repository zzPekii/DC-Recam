using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using CampSingle.DataAccess.Data;
using CampSingle.Models.Entities;
using CampSingle.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CampSingle.Repository.Repositories;

public sealed class ListingCaseRepository : IListingCaseRepository
{
    private readonly ApplicationDbContext _dbContext;

    public ListingCaseRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ListingCase> CreateAsync(ListingCase listingCase, CancellationToken cancellationToken = default)
    {
        await _dbContext.ListingCases.AddAsync(listingCase, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return listingCase;
    }

    public async Task<(IReadOnlyList<ListingCase> Items, int TotalCount)> GetPagedByAgentAsync(string agentId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ListingCases.AsNoTracking().Where(x => !x.IsDeleted && x.AgentListingCases.Any(a => a.AgentId == agentId));
        var items = await query.OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var totalCount = await query.CountAsync(cancellationToken);
        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<ListingCase> Items, int TotalCount)> GetPagedByCompanyAsync(string companyId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ListingCases.AsNoTracking().Where(x => !x.IsDeleted && x.UserId == companyId);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public async Task UpdateAsync(ListingCase listingCase, CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ListingCase?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ListingCases.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
    }

    public async Task DeleteAsync(ListingCase listingCase, CancellationToken cancellationToken = default)
    {
        _dbContext.ListingCases.Remove(listingCase);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ListingCase?> GetDetailsByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ListingCases
        .AsNoTracking()
        .AsSplitQuery()
        .Include(x => x.MediaAssets
            .Where(media => !media.IsDeleted))
        .Include(x => x.AgentListingCases)
            .ThenInclude(x => x.Agent)
        .SingleOrDefaultAsync(
            x => x.Id == id && !x.IsDeleted,
            cancellationToken);
    }

    public async Task<ListingCase?> GetByIdWithAssignmentsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ListingCases
            .Include(x => x.AgentListingCases)
            .SingleOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
    }
}