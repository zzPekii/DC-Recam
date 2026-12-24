using CampSingle.DataAccess.Data;
using CampSingle.Models.Entities;
using CampSingle.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CampSingle.Repository.Repositories;

public sealed class CaseContactRepository : ICaseContactRepository
{
    private readonly ApplicationDbContext _dbContext;

    public CaseContactRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(CaseContact contact, CancellationToken cancellationToken = default)
    {
        _dbContext.CaseContacts.Add(contact);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CaseContact>> GetByListingCaseIdAsync(
        int listingCaseId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.CaseContacts
            .AsNoTracking()
            .Where(contact => contact.ListingCaseId == listingCaseId)
            .OrderBy(contact => contact.ContactId)
            .ToListAsync(cancellationToken);
    }
}