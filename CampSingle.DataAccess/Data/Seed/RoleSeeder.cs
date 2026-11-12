using Microsoft.AspNetCore.Identity;

namespace CampSingle.DataAccess.Data.Seed;

// seeds predefined roles into the ASP.NET Core Identity database
// Ensures that the required application roles exist in the database
public static class RoleSeeder
{
    public static async Task SeedAsync(RoleManager<IdentityRole> roleManager)
    {
        string[] roles =
        {
            "Photography Company",
            "User",
            "Agent",
            "Admin"
        };

        // Check each role and create it only when it does not exist.
        foreach (var role in roles)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            // Create the role using ASP.NET Core Identity.
            var result = await roleManager.CreateAsync(new IdentityRole(role));

            // Throw an exception if role creation fails.
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Failed to seed role: {role}. " + string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }
    }    
}
