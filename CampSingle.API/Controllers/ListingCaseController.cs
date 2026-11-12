using CampSingle.Service.DTOs.ListingCases;
using CampSingle.Service.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CampSingle.API.Controllers;

[ApiController]
[Route("api/listingCase")]
[Authorize(Roles = "Photography Company")]
public class ListingCaseController : ControllerBase
{
    private readonly IListingCaseService _listingCaseService;

    public ListingCaseController(IListingCaseService listingCaseService)
    {
        _listingCaseService = listingCaseService;
    }

    [HttpPost("listingcases")]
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
}