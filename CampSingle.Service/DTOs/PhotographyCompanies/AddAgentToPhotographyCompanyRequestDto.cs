using System.ComponentModel.DataAnnotations;

namespace CampSingle.Service.DTOs.PhotographyCompanies;

public sealed class AddAgentToPhotographyCompanyRequestDto
{
    [Required]
    public string AgentId { get; init; } = string.Empty;
}
