using System.Security.Claims;
using CampSingle.Service.DTOs.Auth;
using CampSingle.Service.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampSingle.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UserController : ControllerBase
{
    private readonly IAuthService _authService;

    public UserController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser(
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new {Message = "User identity is missing."});
        }

        var roles = User
            .FindAll(ClaimTypes.Role)
            .Select(claim => claim.Value)
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var response = await _authService.GetCurrentUserAsync(
            userId,
            roles,
            cancellationToken);

        if (response is null)
        {
            return Unauthorized(new {Message = "User account is invalid or deleted."});
        }

        return Ok(response);
    }

    [HttpPut("me/password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request, [FromServices] IAccountPasswordService passwordService, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new { Message = "User identity is missing." });
        }

        var result = await passwordService.ChangePasswordAsync(userId, request, cancellationToken);

        if (result is null)
        {
            return Unauthorized(new { Message = "User account is invalid or deleted." });
        }

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                Errors = result.Errors.Select(error => error.Description).ToList()
            });
        }

        return NoContent();
    }
}