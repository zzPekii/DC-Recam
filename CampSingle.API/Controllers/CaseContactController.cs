using System.Security.Claims;
using CampSingle.Service.DTOs.ListingCases;
using CampSingle.Service.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampSingle.API.Controllers;

[ApiController]
[Route("api/listingcases/{listingCaseId:int}/contacts")]
[Authorize(Roles = "Photography Company,Agent")]
public sealed class CaseContactController : ControllerBase
{
    private readonly ICaseContactService _caseContactService;

    public CaseContactController(ICaseContactService caseContactService)
    {
        _caseContactService = caseContactService;
    }

    [HttpGet]
    public async Task<IActionResult> GetByListingCaseId(int listingCaseId, CancellationToken cancellationToken)
    {
        if (listingCaseId <= 0)
        {
            return BadRequest(new
            {
                Message = "Invalid listing case ID."
            });
        }

        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new
            {
                Message = "User identity is missing."
            });
        }

        var response = await _caseContactService.GetByListingCaseIdAsync(
            listingCaseId,
            userId,
            User.IsInRole("Photography Company"),
            cancellationToken);

        if (response is null)
        {
            return NotFound(new
            {
                Message = "Listing case not found."
            });
        }

        return Ok(response);
    }

    [HttpPost]
    [Authorize(Roles = "Agent")]
    public async Task<IActionResult> Add(
        int listingCaseId,
        [FromBody] AddCaseContactRequestDto request,
        CancellationToken cancellationToken)
    {
        if (listingCaseId <= 0)
        {
            return BadRequest(new { Message = "Invalid listing case ID." });
        }

        var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(agentId))
        {
            return Unauthorized(new { Message = "User identity is missing." });
        }

        var contact = await _caseContactService.AddAsync(
            listingCaseId, agentId, request, cancellationToken);

        if (contact is null)
        {
            return NotFound(new { Message = "Listing case not found." });
        }

        return StatusCode(StatusCodes.Status201Created, contact);
    }
}