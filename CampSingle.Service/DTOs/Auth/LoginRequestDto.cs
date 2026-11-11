using System.ComponentModel.DataAnnotations;

namespace CampSingle.Service.DTOs.Auth;

public class LoginRequestDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Passward { get; set; } = string.Empty;
}