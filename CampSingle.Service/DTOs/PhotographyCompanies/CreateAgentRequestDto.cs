using System.ComponentModel.DataAnnotations;

namespace CampSingle.Service.DTOs.PhotographyCompanies;

public sealed class CreateAgentRequestDto
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 1)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 1)]
    public string LastName { get; set; } = string.Empty;
}
