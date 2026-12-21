using CampSingle.Models.Entities;

namespace CampSingle.Repository.Interfaces;

public interface IAgentPhotographyCompanyRepository
{
    Task<bool> AgentExistsAsync(
        string agentId,
        CancellationToken cancellationToken = default);

    Task<Agent?> FindAgentByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default);

    Task<bool> PhotographyCompanyExistsAsync(
        string photographyCompanyId,
        CancellationToken cancellationToken = default);

    Task<bool> RelationExistsAsync(
        string agentId,
        string photographyCompanyId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        AgentPhotographyCompany relation,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Agent>> GetAgentsByPhotographyCompanyIdAsync(
        string photographyCompanyId,
        CancellationToken cancellationToken = default);
}
