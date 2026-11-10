namespace CampSingle.Models.Entities;
public class PhotographyCompany
{
    public string Id { get; set; } = string.Empty;

    public string PhotographyCompanyName { get; set; } = string.Empty;

    // 1-1 with ApplicationUser
    public ApplicationUser User { get; set; } = null!;

    // m-n with Agent
    public ICollection<AgentPhotographyCompany> AgentPhotographyCompanies { get; set; } = new List<AgentPhotographyCompany>();
}
