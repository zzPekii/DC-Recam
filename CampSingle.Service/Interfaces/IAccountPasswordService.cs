using CampSingle.Service.DTOs.Auth;
using Microsoft.AspNetCore.Identity;

namespace CampSingle.Service.Interfaces;

public interface IAccountPasswordService
{
    Task<IdentityResult?> ChangePasswordAsync(string userId, ChangePasswordRequestDto request, CancellationToken cancellationToken = default);
}