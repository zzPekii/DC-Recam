using System.ComponentModel.DataAnnotations;
using CampSingle.Models.Enums;

namespace CampSingle.Service.DTOs.ListingCases;

public class CreateListingCaseRequestDto
{
    [Required]
    [StringLength(255)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Required]
    [StringLength(200)]
    public string Street { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string State { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string Postcode { get; set; } = string.Empty;

    [Range(-180, 180)]
    public decimal Longitude { get; set; }

    [Range(-90, 90)]
    public decimal Latitude { get; set; }

    [Range(0, double.MaxValue)]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int Bedrooms { get; set; }

    [Range(0, int.MaxValue)]
    public int Bathrooms { get; set; }

    [Range(0, int.MaxValue)]
    public int Garages { get; set; }

    [Range(0, double.MaxValue)]
    public double FloorArea { get; set; }

    public PropertyType PropertyType { get; set; }

    public SaleCategory SaleCategory { get; set; }
}