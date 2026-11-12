using CampSingle.Service.DTOs.ListingCases;

namespace CampSingle.Service.Interfaces;

public interface IListingCaseService
{
    Task<ListingCaseResponseDto> CreateAsync(CreateListingCaseRequestDto request, string userId, CancellationToken cancellationToken = default);
}