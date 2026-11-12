using CampSingle.DataAccess.Data;
using CampSingle.Models.Entities;
using CampSingle.Repository.Interfaces;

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
}