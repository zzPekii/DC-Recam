using System.Security.Claims;
using CampSingle.Service.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampSingle.API.Controllers;

[ApiController]
[Authorize(Roles = "Photography Company,Agent")]
[Route("api/media")]
public sealed class MediaContentController : ControllerBase
{
    [HttpGet("{id:int}/content")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Get(int id, [FromServices] MediaFileService files, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        var access = await files.GetAccessAsync(id, userId, User.IsInRole("Photography Company"), ct);
        return access is null ? NotFound() : Ok(access);
    }

    [HttpGet("{id:int}/download")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Download(
        int id,
        [FromServices] MediaFileService files,
        CancellationToken ct)
    {
        if (id <= 0)
            return BadRequest(new { Message = "Invalid media asset ID." });

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        try
        {
            var download = await files.DownloadMediaAssetAsync(
                id,
                userId,
                User.IsInRole("Photography Company"),
                ct);

            if (download is null)
                return NotFound();

            return File(download.Value.Content, download.Value.ContentType, download.Value.FileName);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
}
