using System.ComponentModel.DataAnnotations;
using CampSingle.Models.Entities;
using CampSingle.Models.Enums;
using CampSingle.Repository.Interfaces;
using CampSingle.Service.DTOs.ListingCases;
using CampSingle.Service.Interfaces;

namespace CampSingle.Service.Services;

public class ListingCaseService : IListingCaseService
{
    private readonly IListingCaseRepository _listingCaseRepository;

    public ListingCaseService(IListingCaseRepository listingCaseRepository)
    {
        _listingCaseRepository = listingCaseRepository;
    }

    private static IReadOnlyList<string> ValidateRequrest(CreateListingCaseRequestDto request, string userId)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            errors.Add("Title is required.");
        }

        if (request.PropertyType == Models.Enums.PropertyType.Unspecified)
        {
            errors.Add("PropertyType must be specified.");
        }

        if (request.SaleCategory == Models.Enums.SaleCategory.Unspecified)
        {
            errors.Add("SaleCategory must be specified.");
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            errors.Add("Authenticated user is required.");
        }

        return errors;
    }

    public async Task<ListingCaseResponseDto> CreateAsync(CreateListingCaseRequestDto request, string userId, CancellationToken cancellationToken = default)
    {
        var validationErrors = ValidateRequrest(request, userId);

        if (validationErrors.Count > 0)
        {
            throw new ValidationException(string.Join(" ", validationErrors));
        }

        var listingCase = new ListingCase
        {
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Street = request.Street.Trim(),
            City = request.City.Trim(),
            State = request.State.Trim(),
            Postcode = request.Postcode.Trim(),
            Longitude = request.Longitude,
            Latitude = request.Latitude,
            Price = request.Price,
            Bedrooms = request.Bedrooms,
            Bathrooms = request.Bathrooms,
            Garages = request.Garages,
            FloorArea = request.FloorArea,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false,
            PropertyType = request.PropertyType,
            SaleCategory = request.SaleCategory,
            ListCaseStatus = ListingCaseStatus.Created,
            UserId = userId
        };
        await _listingCaseRepository.CreateAsync(listingCase, cancellationToken);
        
        return MapToResponseDto(listingCase);
    }

    public async Task<(IReadOnlyList<ListingCaseResponseDto> Items, int TotalCount)> GetPagedByAgentAsync(string agentId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            throw new ArgumentException("Page must be greater than zero.");
        }
        if (pageSize < 1 || pageSize > 100)
        {
            throw new ArgumentException("PageSize must be between 1 and 100.");
        }

        var result = await _listingCaseRepository.GetPagedByAgentAsync(agentId, page, pageSize, cancellationToken);
        var items = result.Items.Select(MapToResponseDto).ToList();
        return (items, result.TotalCount);

    }

    public async Task<(IReadOnlyList<ListingCaseResponseDto> Items, int TotalCount)> GetPagedByCompanyAsync(string companyId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            throw new ArgumentException("Page must be greater than zero.");
        }
        if (pageSize < 1 || pageSize > 100)
        {
            throw new ArgumentException("PageSize must be between 1 and 100.");
        }
        var result = await _listingCaseRepository.GetPagedByCompanyAsync(companyId, page, pageSize, cancellationToken);
        var items = result.Items.Select(MapToResponseDto).ToList();
        return (items, result.TotalCount);
    }

    private static ListingCaseResponseDto MapToResponseDto(ListingCase listingCase)
    {
        return new ListingCaseResponseDto
        {
            Id = listingCase.Id,
            Title = listingCase.Title,
            Description = listingCase.Description,
            Street = listingCase.Street,
            City = listingCase.City,
            State = listingCase.State,
            Postcode = listingCase.Postcode,
            Longitude = listingCase.Longitude,
            Latitude = listingCase.Latitude,
            Price = listingCase.Price,
            Bedrooms = listingCase.Bedrooms,
            Bathrooms = listingCase.Bathrooms,
            Garages = listingCase.Garages,
            FloorArea = listingCase.FloorArea,
            CreatedAt = listingCase.CreatedAt,
            PropertyType = listingCase.PropertyType,
            SaleCategory = listingCase.SaleCategory,
            ListingCaseStatus = listingCase.ListCaseStatus
        };
    }
}
