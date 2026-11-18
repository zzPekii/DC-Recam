using CampSingle.Service.DTOs.ListingCases;
using CampSingle.Service.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CampSingle.API.Controllers;

[ApiController]
[Route("api/listingcases")]
[Authorize]
public class ListingCaseController : ControllerBase
{
    private readonly IListingCaseService _listingCaseService;

    public ListingCaseController(IListingCaseService listingCaseService)
    {
        _listingCaseService = listingCaseService;
    }

    [HttpPost]
    [Authorize(Roles = "Photography Company")]
    public async Task<IActionResult> Create(CreateListingCaseRequestDto request, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new{Message = "User identity is missing."});
        }
        var response = await _listingCaseService.CreateAsync(request, userId, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpGet("company")]
    [Authorize(Roles = "Photography Company")]
    public async Task<IActionResult> GetByCompany(int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var companyId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(companyId))
        {
            return Unauthorized(new {Message = "User identity is missing."});
        }

        var result = await _listingCaseService.GetPagedByCompanyAsync(companyId, page, pageSize, cancellationToken);
        return Ok(new
        {
            items = result.Items,
            totalCount = result.TotalCount
        });
    }

    [HttpGet("agent")]
    [Authorize(Roles = "Agent")]
    public async Task<IActionResult> GetByAgent(int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(agentId))
        {
            return Unauthorized(new {Message = "User identity is missing."});
        }

        var result = await _listingCaseService.GetPagedByAgentAsync(agentId, page, pageSize, cancellationToken);
        return Ok(new
        {
            items = result.Items,
            totalCount = result.TotalCount
        });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, UpdateListingCaseRequestDto request, CancellationToken cancellationToken)
    {
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(adminUserId))
        {
            return Unauthorized(new {Message = "Admin user identity is missing."});
        }

        var response = await _listingCaseService.UpdateAsync(id, request, adminUserId, cancellationToken);
        return Ok(response);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Photography Company")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(adminUserId))
        {
            return Unauthorized(new {Message = "Admin user identity is missing."});
        }

        await _listingCaseService.DeleteAsync(adminUserId, id, cancellationToken);
        return Ok(new {Message = "Listing case deleted successfully."});
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Photography Company,Agent")]
    public async Task<IActionResult> GetDetails(int id, CancellationToken cancellationToken)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return Unauthorized(new
            {
                Message = "User identity is missing."
            });
        }

        var response = await _listingCaseService.GetDetailAsync(id, currentUserId, cancellationToken);

        return Ok(response);
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Photography Company,Agent")]
    public async Task<IActionResult> ChangeStatus(int id, ChangeListingCaseStatusRequestDto request, CancellationToken cancellationToken)
    {
        var operatorUserId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        var operatorRole = User.FindFirstValue(
            ClaimTypes.Role);

        if (string.IsNullOrWhiteSpace(operatorUserId))
        {
            return Unauthorized(new
            {
                Message = "User identity is missing."
            });
        }

        if (string.IsNullOrWhiteSpace(operatorRole))
        {
            return Unauthorized(new
            {
                Message = "User role is missing."
            });
        }

        var response = await _listingCaseService.ChangeStatusAsync(
            id,
            request.Status,
            operatorUserId,
            operatorRole,
            cancellationToken);

        return Ok(response);
    }
}
