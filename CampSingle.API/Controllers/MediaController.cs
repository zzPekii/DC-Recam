using System.Security.Claims;
using CampSingle.Service.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;

namespace CampSingle.API.Controllers;

[ApiController]
[Route("api/media")]
[Authorize(Roles = "Photography Company")]
public sealed class MediaController : ControllerBase
{
    private readonly IMediaService _mediaService;
    private readonly ILogger<MediaController> _logger;

    public MediaController(IMediaService mediaService, ILogger<MediaController> logger)
    {
        _mediaService = mediaService;
        _logger = logger;
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                Message = "Invalid media ID."
            });
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new {Message = "User identity is missing."});
        }

        try
        {
            var result = await _mediaService.DeleteAsync(id, userId, cancellationToken);

            return result switch
            {
                DeleteMediaResult.Success => Ok(new
                {
                    Message = "Media file deleted successfully.",
                    MediaId = id
                }),

                DeleteMediaResult.NotFound => NotFound(new
                {
                    Message = "Media file not found."
                }),

                DeleteMediaResult.Forbidden => StatusCode(
                    StatusCodes.Status403Forbidden,
                    new
                    {
                        Message = "You do not have permission to delete this media file."
                    }),

                _ => StatusCode(500, new
                {
                    Message = "Unexpected deletion result."
                })
            };
        }
        catch (MongoException ex)
        {
            _logger.LogError(
                ex,
                "Media audit failed after SQL deletion for media {MediaId}",
                id);

            return StatusCode(500, new
            {
                Message = "Media deletion may have completed, but audit logging failed. Please contact support before retrying."
            });
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(
                ex,
                "SQL deletion failed for media {MediaId}",
                id);

            return StatusCode(500, new
            {
                Message = "Unable to delete media due to a database error."
            });
        }
    }
}
