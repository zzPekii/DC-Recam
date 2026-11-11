
using CampSingle.API.Middlewares;
using CampSingle.DataAccess.Data;
using CampSingle.DataAccess.Data.Seed;
using CampSingle.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ========================================
// 1. Configure Controller and OpenAPI
// ========================================
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// ========================================
// 2. Configure PostgreSQL Database
// ========================================
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

// ========================================
// 3. Configure ASP.NET Core Identity
// ========================================
builder.Services
    .AddIdentityCore<ApplicationUser>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// ========================================
// 4. Configure Authentication
// ========================================
builder.Services
    .AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddIdentityCookies();

// ========================================
// 5. Configure Authorization
// ========================================
builder.Services.AddAuthorization();

// ========================================
// 6. Build Application
// ========================================
var app = builder.Build();

// ========================================
// 7. Initialize Database and Seed Roles
// ========================================
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider
        .GetRequiredService<ApplicationDbContext>();

    await dbContext.Database.EnsureCreatedAsync();

    var roleManager = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole>>();

    await RoleSeeder.SeedAsync(roleManager);
}

// ========================================
// 8. Configure HTTP Pipeline
// ========================================
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

// ========================================
// 9. Map Controllers
// ========================================
app.MapControllers();

// ========================================
// 10. Run Application
// ========================================
app.Run();
