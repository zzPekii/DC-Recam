namespace CampSingle.Service.Interfaces;

using CampSingle.Service.DTOs.PhotographyCompanies;

public interface IAgentPhotographyCompanyService
{
    Task<CreateAgentResponseDto> CreateAgentAsync(
        string photographyCompanyId,
        CreateAgentRequestDto request,
        CancellationToken cancellationToken = default);

    Task AddAgentAsync(
        string photographyCompanyId,
        string agentId,
        CancellationToken cancellationToken = default);
}
