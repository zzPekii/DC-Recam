using System.Security.Claims;
using CampSingle.Models.Enums;
using CampSingle.Service.Services;
using CampSingle.Service.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampSingle.API.Controllers;

[ApiController]
[Route("listings/{id:int}/media")]
[Route("api/listings/{id:int}/media")]
[Route("api/listingcases/{id:int}/media")]
[Authorize(Roles = "Photography Company,Agent")]
public sealed class ListingMediaController : ControllerBase
{
    private readonly IListingMediaService _service;

    public ListingMediaController(IListingMediaService service)
    {
        _service = service;
    }

    [HttpPost]
    [Authorize(Roles = "Photography Company")]
    [Consumes("multipart/form-data")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [RequestSizeLimit(MediaFileService.MaxFileBytes + 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = MediaFileService.MaxFileBytes)]
    public async Task<IActionResult> Upload(int id, [FromForm] IFormFile? file,
        [FromServices] MediaFileService files, CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { Message = "Invalid listing case ID." });
        if (file is null || file.Length == 0)
            return BadRequest(new { Message = "A non-empty file is required." });
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        try
        {
            await using var input = file.OpenReadStream();
            var media = await files.UploadAsync(id, userId, input, file.Length, file.FileName, cancellationToken);
            return media is null ? NotFound() : Created(media.ContentUrl, media);
        }
        catch (ArgumentException ex) when (ex.GetType() == typeof(ArgumentException))
        {
            return BadRequest(new { Message = ex.Message });
        }
    }

    [HttpPost("assets")]
    [Authorize(Roles = "Photography Company")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MediaFileService.MaxFileBytes + 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = MediaFileService.MaxFileBytes)]
    public async Task<IActionResult> UploadMediaAssets(
        int id,
        [FromForm] List<IFormFile> files,
        [FromForm] MediaType type,
        [FromServices] MediaFileService mediaFiles,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
            return BadRequest(new { Message = "Invalid listing case ID." });

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized(new { Message = "User identity is missing." });

        try
        {
            var result = await mediaFiles.UploadMediaAssetsAsync(
                id, userId, files, type, cancellationToken);

            return result is null
                ? NotFound(new { Message = "Listing case not found." })
                : StatusCode(StatusCodes.Status201Created, result);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { Message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new { Message = exception.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Get(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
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

        try
        {
            var response = await _service.GetByListingCaseIdAsync(
                id,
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
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
}
