using CampSingle.Service.DTOs.PhotographyCompanies;

namespace CampSingle.Service.Interfaces;

public interface IAgentPhotographyCompanyService
{
    Task<SearchAgentResponseDto?> SearchAgentByEmailAsync(
        string photographyCompanyId,
        string email,
        CancellationToken cancellationToken = default);

    Task<CreateAgentResponseDto> CreateAgentAsync(
        string photographyCompanyId,
        CreateAgentRequestDto request,
        CancellationToken cancellationToken = default);

    Task AddAgentAsync(
        string photographyCompanyId,
        string agentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PhotographyCompanyAgentResponseDto>> GetAgentsAsync(
        string photographyCompanyId,
        CancellationToken cancellationToken = default);
}
