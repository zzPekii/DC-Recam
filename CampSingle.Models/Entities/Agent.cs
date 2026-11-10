namespace CampSingle.Models.Entities;

public class Agent
{
    public string Id { get; set; } = string.Empty;

    public string AgentFirstName { get; set; } = string.Empty;

    public string AgentLastName { get; set; } = string.Empty;

    public string? AvatarUrl { get; set; }

    public string? CompanyName { get; set; }

    // 1-1 with ApplicationUser
    public ApplicationUser User { get; set; } = null!;

    // m-n relationships
    public ICollection<AgentListingCase> AgentListingCases { get; set; } = new List<AgentListingCase>();

    public ICollection<AgentPhotographyCompany> AgentPhotographyCompanies { get; set; } = new List<AgentPhotographyCompany>();
}
