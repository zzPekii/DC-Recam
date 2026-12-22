using System.ComponentModel.DataAnnotations;

namespace CampSingle.Service.DTOs.Auth;

public sealed class ChangePasswordRequestDto
{
    [Required]
    public string CurrentPassword { get; init; } = string.Empty;

    [Required]
    public string NewPassword { get; init; } = string.Empty;
}