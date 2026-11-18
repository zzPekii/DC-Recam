using CampSingle.Models.Entities;

namespace CampSingle.Repository.Interfaces;

public interface IListingCaseRepository
{
    Task<ListingCase> CreateAsync(ListingCase listingCase, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<ListingCase> Items, int TotalCount)> GetPagedByCompanyAsync(
        string companyId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default
    );

    Task<(IReadOnlyList<ListingCase> Items, int TotalCount)> GetPagedByAgentAsync(
        string agentId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default
    );

    Task<ListingCase?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task UpdateAsync(ListingCase listingCase, CancellationToken cancellationToken = default);

    Task DeleteAsync(ListingCase listingCase, CancellationToken cancellationToken = default);

    Task<ListingCase?> GetDetailsByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ListingCase?> GetByIdWithAssignmentsAsync(int id, CancellationToken cancellationToken = default);
}