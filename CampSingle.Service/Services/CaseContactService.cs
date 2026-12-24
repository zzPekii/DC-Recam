using CampSingle.Repository.Interfaces;
using CampSingle.Service.DTOs.ListingCases;
using CampSingle.Service.Interfaces;
using CampSingle.Models.Entities;

namespace CampSingle.Service.Services;

public sealed class CaseContactService : ICaseContactService
{
    private readonly IListingCaseRepository _listingCaseRepository;
    private readonly ICaseContactRepository _caseContactRepository;

    public CaseContactService(
        IListingCaseRepository listingCaseRepository,
        ICaseContactRepository caseContactRepository)
    {
        _listingCaseRepository = listingCaseRepository;
        _caseContactRepository = caseContactRepository;
    }

    public async Task<IReadOnlyList<CaseContactResponseDto>?> GetByListingCaseIdAsync(int listingCaseId, string userId, bool isPhotographyCompany, CancellationToken cancellationToken = default)
    {
        var listingCase = await _listingCaseRepository.GetDetailsByIdAsync(
            listingCaseId,
            cancellationToken);

        if (listingCase is null)
        {
            return null;
        }

        var isCompanyOwner =
            isPhotographyCompany &&
            listingCase.UserId == userId;

        var isAssignedAgent =
            !isPhotographyCompany &&
            listingCase.AgentListingCases.Any(
                assignment => assignment.AgentId == userId);

        if (!isCompanyOwner && !isAssignedAgent)
        {
            throw new UnauthorizedAccessException(
                "You do not have permission to view contacts for this listing.");
        }

        var contacts = await _caseContactRepository.GetByListingCaseIdAsync(listingCaseId, cancellationToken);

        return contacts
            .Select(contact => new CaseContactResponseDto
            {
                ContactId = contact.ContactId,
                ListingCaseId = contact.ListingCaseId,
                FirstName = contact.FirstName,
                LastName = contact.LastName,
                CompanyName = contact.CompanyName,
                ProfileUrl = contact.ProfileUrl,
                Email = contact.Email,
                PhoneNumber = contact.PhoneNumber
            })
            .ToList();
    }

    public async Task<CaseContactResponseDto?> AddAsync(
        int listingCaseId,
        string agentId,
        AddCaseContactRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var listingCase = await _listingCaseRepository.GetDetailsByIdAsync(
            listingCaseId, cancellationToken);

        if (listingCase is null)
        {
            return null;
        }

        if (!listingCase.AgentListingCases.Any(a => a.AgentId == agentId))
        {
            throw new UnauthorizedAccessException(
                "Only an assigned agent can add contacts to this listing case.");
        }

        var contact = new CaseContact
        {
            ListingCaseId = listingCaseId,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            CompanyName = request.CompanyName?.Trim(),
            ProfileUrl = request.ProfileUrl?.Trim(),
            Email = request.Email?.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim()
        };

        await _caseContactRepository.AddAsync(contact, cancellationToken);

        return new CaseContactResponseDto
        {
            ContactId = contact.ContactId,
            ListingCaseId = contact.ListingCaseId,
            FirstName = contact.FirstName,
            LastName = contact.LastName,
            CompanyName = contact.CompanyName,
            ProfileUrl = contact.ProfileUrl,
            Email = contact.Email,
            PhoneNumber = contact.PhoneNumber
        };
    }
}