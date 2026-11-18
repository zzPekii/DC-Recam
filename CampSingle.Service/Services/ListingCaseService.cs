using System.ComponentModel.DataAnnotations;
using CampSingle.Models.Entities;
using CampSingle.Models.Enums;
using CampSingle.Repository.Interfaces;
using CampSingle.Service.DTOs.ListingCases;
using CampSingle.Service.Interfaces;
using CampSingle.Service.Auditing;

namespace CampSingle.Service.Services;

public class ListingCaseService : IListingCaseService
{
    private readonly IListingCaseRepository _listingCaseRepository;
    private readonly ICaseHistoryService _caseHistoryService;

    public ListingCaseService(
        IListingCaseRepository listingCaseRepository,
        ICaseHistoryService caseHistoryService)
    {
        _listingCaseRepository = listingCaseRepository;
        _caseHistoryService = caseHistoryService;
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

    public async Task<ListingCaseResponseDto> UpdateAsync(int id, UpdateListingCaseRequestDto request, string adminUserId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(adminUserId))
        {
            throw new ValidationException(
                "Authenticated admin user is required.");
        }

        if (request.PropertyType == PropertyType.Unspecified)
        {
            throw new ValidationException(
                "PropertyType must be specified.");
        }

        if (request.SaleCategory == SaleCategory.Unspecified)
        {
            throw new ValidationException(
                "SaleCategory must be specified.");
        }

        var listingCase = await _listingCaseRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (listingCase is null)
        {
            throw new KeyNotFoundException(
                $"ListingCase with id '{id}' was not found.");
        }

        var changes = new List<CaseHistoryChange>();

        AddChange(changes, "Title", listingCase.Title, request.Title);
        AddChange(changes, "Description", listingCase.Description, request.Description);
        AddChange(changes, "Street", listingCase.Street, request.Street);
        AddChange(changes, "City", listingCase.City, request.City);
        AddChange(changes, "State", listingCase.State, request.State);
        AddChange(changes, "Postcode", listingCase.Postcode, request.Postcode);
        AddChange(changes, "Longitude", listingCase.Longitude, request.Longitude.ToString());
        AddChange(changes, "Latitude", listingCase.Latitude, request.Latitude.ToString());
        AddChange(changes, "Price", listingCase.Price, request.Price.ToString());
        AddChange(changes, "Bedrooms", listingCase.Bedrooms, request.Bedrooms.ToString());
        AddChange(changes, "Bathrooms", listingCase.Bathrooms, request.Bathrooms.ToString());
        AddChange(changes, "Garages", listingCase.Garages, request.Garages.ToString());
        AddChange(changes, "FloorArea", listingCase.FloorArea, request.FloorArea.ToString());
        AddChange(changes, "PropertyType", listingCase.PropertyType, request.PropertyType);
        AddChange(changes, "SaleCategory", listingCase.SaleCategory, request.SaleCategory);

        listingCase.Title = request.Title.Trim();
        listingCase.Description = request.Description?.Trim();
        listingCase.Street = request.Street.Trim();
        listingCase.City = request.City.Trim();
        listingCase.State = request.State.Trim();
        listingCase.Postcode = request.Postcode.Trim();
        listingCase.Longitude = request.Longitude;
        listingCase.Latitude = request.Latitude;
        listingCase.Price = request.Price;
        listingCase.Bedrooms = request.Bedrooms;
        listingCase.Bathrooms = request.Bathrooms;
        listingCase.Garages = request.Garages;
        listingCase.FloorArea = request.FloorArea;
        listingCase.PropertyType = request.PropertyType;
        listingCase.SaleCategory = request.SaleCategory;

        await _listingCaseRepository.UpdateAsync(listingCase, cancellationToken);

        await _caseHistoryService.RecordAsync(
            new CaseHistoryEvent
            {
                ListingCaseId = listingCase.Id,
                AdminUserId = adminUserId,
                Action = "Updated",
                Changes = changes
            },
            cancellationToken);

        return MapToResponseDto(listingCase);
    }

    private static void AddChange(
        ICollection<CaseHistoryChange> changes,
        string field,
        object? oldValue,
        object? newValue)
    {
        var oldText = oldValue?.ToString();
        var newText = newValue?.ToString();

        if (oldText == newText)
        {
            return;
        }

        changes.Add(new CaseHistoryChange
        {
            Field = field,
            OldValue = oldText,
            NewValue = newText
        });
    }

    public async Task DeleteAsync(string currentUserId, int listingCaseId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            throw new ValidationException(
                "Authenticated user is required.");
        }

        var toBeDeleted = await _listingCaseRepository.GetByIdAsync(listingCaseId, cancellationToken);
        if (toBeDeleted is null)
        {
            throw new KeyNotFoundException($"ListingCase with id '{listingCaseId}' was not found.");
        }

        if (toBeDeleted.UserId != currentUserId)
        {
            throw new UnauthorizedAccessException(
                "You do not have permission to delete this listing.");
        }

        // delete in db
        var changes = new List<CaseHistoryChange>
        {
            new CaseHistoryChange
            {
                Field = "Title",
                OldValue = toBeDeleted.Title,
                NewValue = null
            }
        };
        await _listingCaseRepository.DeleteAsync(toBeDeleted, cancellationToken);
        await _caseHistoryService.RecordAsync(
            new CaseHistoryEvent
            {
                ListingCaseId = toBeDeleted.Id,
                AdminUserId = currentUserId,
                Action = "Deleted",
                Changes = changes
            },
            cancellationToken);
    }

    public async Task<ListingCaseDetailsResponseDto> GetDetailAsync(int id, string currentUserId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            throw new ValidationException("Authenticated user is required.");
        }

        var listingCase = await _listingCaseRepository.GetDetailsByIdAsync(id, cancellationToken);

        if (listingCase is null)
        {
            throw new KeyNotFoundException($"ListingCase with id '{id}' was not found");
        }

        var isPhotographyCompanyOwner = listingCase.UserId == currentUserId;

        var isAssignedAgent = listingCase.AgentListingCases.Any(relation => relation.AgentId == currentUserId);

        if (!isPhotographyCompanyOwner && !isAssignedAgent)
        {
            throw new UnauthorizedAccessException("You do not have permission to view this listing.");
        }

        return new ListingCaseDetailsResponseDto
        {
            Id = listingCase.Id,
            Title = listingCase.Title,
            Description = listingCase.Description,
            CreatedAt = listingCase.CreatedAt,
            Status = listingCase.ListCaseStatus,

            Address = new ListingCaseAddressDto
            {
                Street = listingCase.Street,
                City = listingCase.City,
                State = listingCase.State,
                Postcode = listingCase.Postcode,
                Longitude = listingCase.Longitude,
                Latitude = listingCase.Latitude
            },

            PropertyAttributes = new ListingCasePropertyAttributesDto
            {
                PropertyType = listingCase.PropertyType,
                SaleCategory = listingCase.SaleCategory,
                Price = listingCase.Price,
                Bedrooms = listingCase.Bedrooms,
                Bathrooms = listingCase.Bathrooms,
                Garages = listingCase.Garages,
                FloorArea = listingCase.FloorArea
            },

            Media = listingCase.MediaAssets
                .OrderByDescending(media => media.IsHero)
                .ThenByDescending(media => media.UploadedAt)
                .Select(media => new ListingCaseMediaDto
                {
                    Id = media.Id,
                    MediaType = media.MediaType,
                    MediaUrl = media.MediaUrl,
                    UploadedAt = media.UploadedAt,
                    IsSelect = media.IsSelect,
                    IsHero = media.IsHero
                })
                .ToList(),

            Agents = listingCase.AgentListingCases
                .Where(relation => relation.Agent != null)
                .Select(relation => new ListingCaseAgentDto
                {
                    Id = relation.Agent.Id,
                    FirstName = relation.Agent.AgentFirstName,
                    LastName = relation.Agent.AgentLastName,
                    AvatarUrl = relation.Agent.AvatarUrl,
                    CompanyName = relation.Agent.CompanyName
                })
                .ToList()
        };
    }

    public async Task<ChangeListingCaseStatusResponseDto> ChangeStatusAsync(
        int listingCaseId,
        ListingCaseStatus newStatus,
        string operatorUserId,
        string operatorRole,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(operatorUserId))
        {
            throw new ValidationException("Authenticated user is required.");
        }

        if (string.IsNullOrWhiteSpace(operatorRole))
        {
            throw new ValidationException("Operator role is required.");
        }

        if (newStatus == ListingCaseStatus.Unspecified)
        {
            throw new ValidationException("A valid listing case status is required.");
        }

        var listingCase = await _listingCaseRepository.GetByIdWithAssignmentsAsync(listingCaseId, cancellationToken);

        if (listingCase is null)
        {
            throw new KeyNotFoundException($"ListingCase with id '{listingCaseId}' was not found.");
        }

        var isCompanyOwner = listingCase.UserId == operatorUserId;

        var isAssignedAgent = listingCase.AgentListingCases.Any(relation => relation.AgentId == operatorUserId);

        if (!isCompanyOwner && !isAssignedAgent)
        {
            throw new UnauthorizedAccessException("You do not have permission to change this listing status.");
        }

        if (!CanTransition(listingCase.ListCaseStatus, newStatus))
        {
            throw new ValidationException($"Invalid status transition from " + $"'{listingCase.ListCaseStatus}' to '{newStatus}'.");
        }

        var previousStatus = listingCase.ListCaseStatus;
        var changedAtUtc = DateTime.UtcNow;

        listingCase.ListCaseStatus = newStatus;

        await _listingCaseRepository.UpdateAsync(listingCase, cancellationToken);

        await _caseHistoryService.RecordAsync(
            new CaseHistoryEvent
            {
                ListingCaseId = listingCase.Id,
                AdminUserId = operatorUserId,
                OperatorUserId = operatorUserId,
                OperatorRole = operatorRole,
                Action = "StatusChanged",
                OccurredAtUtc = changedAtUtc,
                Changes =
                [
                    new CaseHistoryChange
                    {
                        Field = "ListCaseStatus",
                        OldValue = previousStatus.ToString(),
                        NewValue = newStatus.ToString()
                    }
                ]
            },
            cancellationToken);

        return new ChangeListingCaseStatusResponseDto
        {
            ListingCaseId = listingCase.Id,
            PreviousStatus = previousStatus,
            Status = newStatus,
            OperatorUserId = operatorUserId,
            OperatorRole = operatorRole,
            ChangedAtUtc = changedAtUtc
        };
    }

    private static bool CanTransition(ListingCaseStatus currentStatus, ListingCaseStatus newStatus)
    {
        return currentStatus switch
        {
            ListingCaseStatus.Created => newStatus == ListingCaseStatus.Pending,

            ListingCaseStatus.Pending => newStatus == ListingCaseStatus.InReview,

            ListingCaseStatus.InReview => newStatus == ListingCaseStatus.Delivered,

            ListingCaseStatus.Delivered => false,

            _ => false
        };
    }
}
