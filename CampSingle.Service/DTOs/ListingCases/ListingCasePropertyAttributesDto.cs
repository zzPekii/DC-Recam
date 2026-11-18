using CampSingle.Models.Enums;

namespace CampSingle.Service.DTOs.ListingCases;

public sealed class ListingCasePropertyAttributesDto
{
    public PropertyType PropertyType { get; init; }
    public SaleCategory SaleCategory { get; init; }
    public decimal Price { get; init; }
    public int Bedrooms { get; init; }
    public int Bathrooms { get; init; }
    public int Garages { get; init; }
    public double FloorArea { get; init; }
}