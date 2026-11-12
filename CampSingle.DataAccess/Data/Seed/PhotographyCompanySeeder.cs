using CampSingle.Models.Entities;
using Microsoft.AspNetCore.Identity;

namespace CampSingle.DataAccess.Data.Seed;

public static class PhotographyCompanySeeder
{
    public static async Task SeedAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password)
    {
        const string role = "Photography Company";

        var user = await userManager.FindByEmailAsync(email);

        if (user is not null)
        {
            if (!await userManager.IsInRoleAsync(user, role))
            {
                throw new InvalidOperationException(
                    "Existing account does not have the Photography Company role.");
            }

            return;
        }

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, password);

        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ",
                    createResult.Errors.Select(e => e.Description)));
        }

        var roleResult = await userManager.AddToRoleAsync(user, role);

        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);

            throw new InvalidOperationException(
                string.Join("; ",
                    roleResult.Errors.Select(e => e.Description)));
        }
    }
}