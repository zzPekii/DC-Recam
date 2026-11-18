using System.ComponentModel.DataAnnotations;
using CampSingle.Models.Enums;

namespace CampSingle.Service.DTOs.ListingCases;

public sealed class ChangeListingCaseStatusRequestDto
{
    [Required]
    public ListingCaseStatus Status { get; init; }
}