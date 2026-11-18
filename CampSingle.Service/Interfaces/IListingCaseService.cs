using CampSingle.Service.DTOs.ListingCases;
using CampSingle.Models.Enums;

namespace CampSingle.Service.Interfaces;

public interface IListingCaseService
{
    Task<ListingCaseResponseDto> CreateAsync(CreateListingCaseRequestDto request, string userId, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<ListingCaseResponseDto> Items, int TotalCount)> GetPagedByCompanyAsync(
        string companyId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<ListingCaseResponseDto> Items, int TotalCount)> GetPagedByAgentAsync(
        string agentId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ListingCaseResponseDto> UpdateAsync(
        int id,
        UpdateListingCaseRequestDto request,
        string adminUserId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(string currentUserId, int listingCaseId, CancellationToken cancellationToken = default);

    Task<ListingCaseDetailsResponseDto> GetDetailAsync(int id, string currentUserId, CancellationToken cancellationToken = default);

    Task<ChangeListingCaseStatusResponseDto> ChangeStatusAsync(
    int listingCaseId,
    ListingCaseStatus newStatus,
    string operatorUserId,
    string operatorRole,
    CancellationToken cancellationToken = default);
}