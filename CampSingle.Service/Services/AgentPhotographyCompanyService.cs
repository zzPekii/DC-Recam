using CampSingle.Models.Entities;
using CampSingle.Repository.Interfaces;
using CampSingle.Service.Interfaces;

namespace CampSingle.Service.Services;

public sealed class AgentPhotographyCompanyService
    : IAgentPhotographyCompanyService
{
    private readonly IAgentPhotographyCompanyRepository _repository;

    public AgentPhotographyCompanyService(
        IAgentPhotographyCompanyRepository repository)
    {
        _repository = repository;
    }

    public async Task AddAgentAsync(
        string photographyCompanyId,
        string agentId,
        CancellationToken cancellationToken = default)
    {
        if (!await _repository.PhotographyCompanyExistsAsync(
                photographyCompanyId,
                cancellationToken))
        {
            throw new KeyNotFoundException("Photography company was not found.");
        }

        if (!await _repository.AgentExistsAsync(agentId, cancellationToken))
        {
            throw new KeyNotFoundException("Agent was not found.");
        }

        if (await _repository.RelationExistsAsync(
                agentId,
                photographyCompanyId,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "The agent is already associated with this photography company.");
        }

        await _repository.AddAsync(
            new AgentPhotographyCompany
            {
                AgentId = agentId,
                PhotographyCompanyId = photographyCompanyId
            },
            cancellationToken);
    }
}
