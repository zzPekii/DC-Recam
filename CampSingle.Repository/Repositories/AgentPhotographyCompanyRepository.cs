using CampSingle.DataAccess.Data;
using CampSingle.Models.Entities;
using CampSingle.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CampSingle.Repository.Repositories;

public sealed class AgentPhotographyCompanyRepository
    : IAgentPhotographyCompanyRepository
{
    private readonly ApplicationDbContext _dbContext;

    public AgentPhotographyCompanyRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> AgentExistsAsync(
        string agentId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Agents
            .AsNoTracking()
            .AnyAsync(agent => agent.Id == agentId, cancellationToken);
    }

    public Task<Agent?> FindAgentByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Agents
            .AsNoTracking()
            .Include(agent => agent.User)
            .SingleOrDefaultAsync(
                agent => agent.User.NormalizedEmail == normalizedEmail,
                cancellationToken);
    }

    public Task<bool> PhotographyCompanyExistsAsync(
        string photographyCompanyId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.PhotographyCompanies
            .AsNoTracking()
            .AnyAsync(company => company.Id == photographyCompanyId, cancellationToken);
    }

    public Task<bool> RelationExistsAsync(
        string agentId,
        string photographyCompanyId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.AgentPhotographyCompanies
            .AsNoTracking()
            .AnyAsync(
                relation => relation.AgentId == agentId &&
                            relation.PhotographyCompanyId == photographyCompanyId,
                cancellationToken);
    }

    public async Task AddAsync(
        AgentPhotographyCompany relation,
        CancellationToken cancellationToken = default)
    {
        _dbContext.AgentPhotographyCompanies.Add(relation);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Agent>> GetAgentsByPhotographyCompanyIdAsync(string photographyCompanyId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Agents
        .AsNoTracking()
        .Include(agent => agent.User)
        .Where(agent => !agent.User.IsDeleted &&
            agent.AgentPhotographyCompanies.Any(
                relation => relation.PhotographyCompanyId == photographyCompanyId))
        .OrderBy(agent => agent.AgentLastName)
        .ThenBy(agent => agent.AgentFirstName)
        .ThenBy(agent => agent.Id)
        .ToListAsync(cancellationToken);
    }
}
