using System.ComponentModel.DataAnnotations;

namespace CampSingle.Service.DTOs.Auth;

public class GetUsersQueryDto
{
    [Range(1, int.MaxValue)]
    public int PageNumber { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}