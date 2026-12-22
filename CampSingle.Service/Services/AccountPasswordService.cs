using CampSingle.Models.Entities;
using CampSingle.Service.Auditing;
using CampSingle.Service.DTOs.Auth;
using CampSingle.Service.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace CampSingle.Service.Services;

public sealed class AccountPasswordService : IAccountPasswordService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IPasswordChangeAuditService _auditService;

    public AccountPasswordService(
        UserManager<ApplicationUser> userManager,
        IPasswordChangeAuditService auditService)
    {
        _userManager = userManager;
        _auditService = auditService;
    }

    public async Task<IdentityResult?> ChangePasswordAsync(string userId, ChangePasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null || user.IsDeleted)
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);

        if (result.Succeeded)
        {
            await _auditService.RecordPasswordChangedAsync(user.Id);
        }

        return result;
    }
}