namespace CampSingle.Service.DTOs.ListingCases;

public sealed class ListingCaseAddressDto
{
    public string Street { get; init; } = string.Empty;
    public string City { get; init; } = string.Empty;
    public string State { get; init; } = string.Empty;
    public string Postcode { get; init; } = string.Empty;
    public decimal Longitude { get; init; }
    public decimal Latitude { get; init; }
}