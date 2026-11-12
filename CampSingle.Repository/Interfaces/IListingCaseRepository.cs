using CampSingle.Models.Entities;

namespace CampSingle.Repository.Interfaces;

public interface IListingCaseRepository
{
    Task<ListingCase> CreateAsync(ListingCase listingCase, CancellationToken cancellationToken = default);
}