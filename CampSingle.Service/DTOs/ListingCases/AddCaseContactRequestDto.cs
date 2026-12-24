using System.ComponentModel.DataAnnotations;

namespace CampSingle.Service.DTOs.ListingCases;

public sealed class AddCaseContactRequestDto : IValidatableObject
{
    [Required, StringLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required, StringLength(100)]
    public string LastName { get; init; } = string.Empty;

    [StringLength(200)]
    public string? CompanyName { get; init; }

    [Url, StringLength(2048)]
    public string? ProfileUrl { get; init; }

    [EmailAddress, StringLength(256)]
    public string? Email { get; init; }

    [Phone, StringLength(30)]
    public string? PhoneNumber { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (string.IsNullOrWhiteSpace(Email) && string.IsNullOrWhiteSpace(PhoneNumber))
        {
            yield return new ValidationResult(
                "Provide an email address or phone number.",
                new[] { nameof(Email), nameof(PhoneNumber) });
        }
    }
}