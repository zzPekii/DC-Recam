namespace CampSingle.Service.DTOs.PhotographyCompanies;

public sealed class PhotographyCompanyAgentResponseDto
{
    public string AgentId { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string? CompanyName { get; init; }
}