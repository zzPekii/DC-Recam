using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using CampSingle.API.Middlewares;
using CampSingle.DataAccess.Data;
using CampSingle.DataAccess.Data.Seed;
using CampSingle.Models.Entities;
using CampSingle.Service.Auditing;
using CampSingle.Service.Interfaces;
using CampSingle.Service.Services;
using CampSingle.Service.Email;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CampSingle.Repository.Interfaces;
using CampSingle.Repository.Repositories;
using Azure.Identity;
using Azure.Storage.Blobs;
using CampSingle.Service.Services.BlobStorage;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IBlobStorageService, BlobStorageService>();

builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var serviceUri = config["MediaStorage:ServiceUri"]
        ?? throw new InvalidOperationException("MediaStorage:ServiceUri is missing.");

    return new BlobServiceClient(new Uri(serviceUri), new DefaultAzureCredential());
});

builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var name = config["MediaStorage:Container"]
        ?? throw new InvalidOperationException("MediaStorage:Container is missing.");

    return sp.GetRequiredService<BlobServiceClient>().GetBlobContainerClient(name);
});

builder.Services.AddScoped<MediaFileService>();

// ========================================
// 1. Configure Controller and OpenAPI
// ========================================
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// ========================================
// 2. Configure SQL Server database and MongoDB audit storage
// ========================================
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

var mongoConnectionString = builder.Configuration["MongoDb:ConnectionString"]
    ?? throw new InvalidOperationException(
        "MongoDB connection string is not configured.");

var mongoDatabase = builder.Configuration["MongoDb:Database"]
    ?? throw new InvalidOperationException(
        "MongoDB database name is not configured.");

var mongoCollection = builder.Configuration["MongoDb:RegistrationAuditCollection"]
    ?? "registration_audit";

builder.Services.AddSingleton<IRegistrationAuditService>(_ =>
    new MongoRegistrationAuditService(
        mongoConnectionString,
        mongoDatabase,
        mongoCollection));

var caseHistoryCollection = builder.Configuration[
    "MongoDb:CaseHistoryCollection"]
    ?? "case_history";

builder.Services.AddSingleton<ICaseHistoryService>(_ =>
    new MongoCaseHistoryService(
        mongoConnectionString,
        mongoDatabase,
        caseHistoryCollection));

// ========================================
// 3. Configure ASP.NET Core Identity
// ========================================
builder.Services
    .AddIdentityCore<ApplicationUser>()
    .AddRoles<IdentityRole>()
    .AddSignInManager()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddScoped<IAccountPasswordService, AccountPasswordService>();
builder.Services.AddSingleton<IPasswordChangeAuditService>(services => new MongoPasswordChangeAuditService(mongoConnectionString, mongoDatabase, services.GetRequiredService<ILogger<MongoPasswordChangeAuditService>>()));

builder.Services.Configure<SmtpEmailOptions>(
    builder.Configuration.GetSection("Smtp"));
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<IListingCaseRepository, ListingCaseRepository>();
builder.Services.AddScoped<IListingCaseService, ListingCaseService>();
builder.Services.AddScoped<
    IAgentPhotographyCompanyRepository,
    AgentPhotographyCompanyRepository>();
builder.Services.AddScoped<
    IAgentPhotographyCompanyService,
    AgentPhotographyCompanyService>();
builder.Services.AddScoped<IListingMediaRepository, ListingMediaRepository>();
builder.Services.AddScoped<IListingMediaService, ListingMediaService>();
builder.Services.AddScoped<ICaseContactRepository, CaseContactRepository>();
builder.Services.AddScoped<ICaseContactService, CaseContactService>();
builder.Services.AddScoped<IMediaRepository, MediaRepository>();
builder.Services.AddScoped<IMediaService, MediaService>();
builder.Services.AddSingleton<MongoDB.Driver.IMongoDatabase>(_ =>
    new MongoDB.Driver.MongoClient(mongoConnectionString).GetDatabase(mongoDatabase));
builder.Services.AddScoped<IMediaAuditService, MediaAuditService>();


// ========================================
// 4. Configure Authentication
// ========================================

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException(
        "JWT signing key is not configured.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException(
        "JWT issuer is not configured.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException(
        "JWT audience is not configured.");

if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "JWT signing key must be at least 32 bytes.");
}

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtIssuer,

                ValidateAudience = true,
                ValidAudience = jwtAudience,

                ValidateLifetime = true,
                RequireExpirationTime = true,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtKey)),

                RoleClaimType = System.Security.Claims.ClaimTypes.Role,

                ClockSkew = TimeSpan.FromSeconds(30)
            };
    });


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
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    if (dbContext.Database.IsRelational())
    {
        await dbContext.Database.MigrateAsync();
    }
    else
    {
        await dbContext.Database.EnsureCreatedAsync();
    }

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    await RoleSeeder.SeedAsync(roleManager);

    if (app.Environment.IsDevelopment())
    {
        var email = builder.Configuration["Seed:PhotographyCompany:Email"];
        var password = builder.Configuration["Seed:PhotographyCompany:Password"];

        if (!string.IsNullOrWhiteSpace(email) &&
            !string.IsNullOrWhiteSpace(password))
        {
            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            await PhotographyCompanySeeder.SeedAsync(
                userManager,
                email,
                password);
        }
    }
}

// ========================================
// 8. Configure HTTP Pipeline
// ========================================
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    // Generate the OpenAPI document.
    app.MapOpenApi();

    // Enable the interactive Swagger UI.
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/openapi/v1.json",
            "CampSingle API v1");
    });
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

public partial class Program
{
}
