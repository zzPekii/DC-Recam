namespace CampSingle.Service.Interfaces;

public interface IAgentPhotographyCompanyService
{
    Task AddAgentAsync(
        string photographyCompanyId,
        string agentId,
        CancellationToken cancellationToken = default);
}
