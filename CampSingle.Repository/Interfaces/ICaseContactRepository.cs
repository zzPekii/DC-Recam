using CampSingle.Models.Entities;

namespace CampSingle.Repository.Interfaces;

public interface ICaseContactRepository
{
    Task<IReadOnlyList<CaseContact>> GetByListingCaseIdAsync(
        int listingCaseId,
        CancellationToken cancellationToken = default);

    Task AddAsync(CaseContact contact, CancellationToken cancellationToken = default);
}