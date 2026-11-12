using CampSingle.Service.DTOs.Auth;
using CampSingle.Service.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampSingle.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequestDto request)
    {
        var errors = await _authService.RegisterAsync(
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            HttpContext.RequestAborted);

        if (errors.Count > 0)
        {
            return BadRequest(new { Errors = errors });
        }

        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequestDto request)
    {
        var response = await _authService.LoginAsync(request);

        return response is null
            ? Unauthorized(new { Message = "Invalid email or password." })
            : Ok(response);
    }

    [HttpGet("users")]
    [Authorize(Roles = "Photography Company")]
    public async Task<IActionResult> GetUsers([FromQuery] GetUsersQueryDto query, CancellationToken cancellationToken)
    {
        var result = await _authService.GetUsersAsync(query, cancellationToken);
        return Ok(result);
    }
}
