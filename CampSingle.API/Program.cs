using CampSingle.DataAccess.Data;
using CampSingle.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CampSingle.API.Middlewares;

var builder = WebApplication.CreateBuilder(args);

// ========================================
// 1. Add Controller Services
// ========================================
builder.Services.AddControllers();

// ========================================
// 2. Add OpenAPI
// ========================================
builder.Services.AddOpenApi();

// ========================================
// 3. Configure PostgreSQL Database
// ========================================
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

// ========================================
// 4. Configure ASP.NET Core Identity
// ========================================
builder.Services
    .AddIdentityCore<ApplicationUser>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Configure Authentication
builder.Services.AddAuthentication(
    IdentityConstants.ApplicationScheme
).AddIdentityCookies();

// Configure Authorization
builder.Services.AddAuthorization();

// ========================================
// 5. Build Application
// ========================================
var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

using var scope = app.Services.CreateScope();

var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

dbContext.Database.EnsureCreated();

// ========================================
// 6. Configure HTTP Pipeline
// ========================================
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

// ========================================
// 7. Map Controllers
// ========================================
app.MapControllers();

app.Run();
