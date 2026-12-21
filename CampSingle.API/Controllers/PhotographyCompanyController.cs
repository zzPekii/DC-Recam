using System.Security.Claims;
using CampSingle.Service.DTOs.PhotographyCompanies;
using CampSingle.Service.Interfaces;
using CampSingle.Service.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampSingle.API.Controllers;

[ApiController]
[Route("api/photographycompanies")]
[Authorize(Roles = "Photography Company")]
public sealed class PhotographyCompanyController : ControllerBase
{
    private readonly IAgentPhotographyCompanyService _service;

    public PhotographyCompanyController(IAgentPhotographyCompanyService service)
    {
        _service = service;
    }

    [HttpGet("agents/search")]
    public async Task<IActionResult> SearchAgentByEmail(
        [FromQuery] string? email,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(new { Message = "Email is required." });
        }

        var photographyCompanyId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(photographyCompanyId))
        {
            return Unauthorized(new { Message = "User identity is missing." });
        }

        var agent = await _service.SearchAgentByEmailAsync(
            photographyCompanyId,
            email,
            cancellationToken);

        return agent is null
            ? NotFound(new { Message = "Agent not found." })
            : Ok(agent);
    }

    [HttpPost("agents/create")]
    public async Task<IActionResult> CreateAgent(
        CreateAgentRequestDto request,
        CancellationToken cancellationToken)
    {
        var photographyCompanyId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(photographyCompanyId))
        {
            return Unauthorized(new { Message = "User identity is missing." });
        }

        try
        {
            var response = await _service.CreateAgentAsync(
                photographyCompanyId,
                request,
                cancellationToken);
            return StatusCode(StatusCodes.Status201Created, response);
        }
        catch (DuplicateAgentEmailException exception)
        {
            return Conflict(new { Message = exception.Message });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { Message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { Message = exception.Message });
        }
    }

    [HttpPost("agents")]
    public async Task<IActionResult> AddAgent(
        AddAgentToPhotographyCompanyRequestDto request,
        CancellationToken cancellationToken)
    {
        var photographyCompanyId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(photographyCompanyId))
        {
            return Unauthorized(new
            {
                Message = "User identity is missing."
            });
        }

        if (string.IsNullOrWhiteSpace(request.AgentId))
        {
            return BadRequest(new
            {
                Message = "Agent ID is required."
            });
        }

        try
        {
            await _service.AddAgentAsync(
                photographyCompanyId,
                request.AgentId.Trim(),
                cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new
            {
                Message = exception.Message
            });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new
            {
                Message = exception.Message
            });
        }

        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpGet("agents")]
    public async Task<IActionResult> GetAgents(CancellationToken cancellationToken)
    {
        var photographyCompanyId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(photographyCompanyId))
        {
            return Unauthorized(new { Message = "User identity is missing." });
        }

        try
        {
            var agents = await _service.GetAgentsAsync(
                photographyCompanyId,
                cancellationToken);

            return Ok(agents);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { Message = exception.Message });
        }
    }
}
