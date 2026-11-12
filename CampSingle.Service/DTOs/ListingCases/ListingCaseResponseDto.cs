using CampSingle.Models.Entities;
using CampSingle.Models.Enums;

namespace CampSingle.Service.DTOs.ListingCases;
public class ListingCaseResponseDto
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Street { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string State { get; set; } = string.Empty;

    public string Postcode { get; set; } = string.Empty;

    public decimal Longitude { get; set; }

    public decimal Latitude { get; set; }

    public decimal Price { get; set; }

    public int Bedrooms { get; set; }

    public int Bathrooms { get; set; }

    public int Garages { get; set; }

    public double FloorArea { get; set; }

    public DateTime CreatedAt { get; set; }

    public PropertyType PropertyType { get; set; }

    public SaleCategory SaleCategory { get; set; }

    public ListingCaseStatus ListingCaseStatus { get; set; }
}