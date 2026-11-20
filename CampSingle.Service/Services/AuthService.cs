
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CampSingle.Models.Entities;
using CampSingle.DataAccess.Data;
using CampSingle.Service.Auditing;
using CampSingle.Service.DTOs.Auth;
using CampSingle.Service.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using CampSingle.Service.DTOs.Common;

namespace CampSingle.Service.Services;

// Handles user authentication and JWT token generation.
public class AuthService : IAuthService
{
    // manage user create, query, password, role
    private readonly UserManager<ApplicationUser> _userManager;

    // manage create, query, role
    private readonly RoleManager<IdentityRole> _roleManager;

    // EF core db context, do query operation
    private readonly ApplicationDbContext _dbContext;

    // record regiester log into MongoDB
    private readonly IRegistrationAuditService _auditService;

    // process login, password verify, login status
    private readonly SignInManager<ApplicationUser> _signInManager;

    // read application, eg. JWT
    private readonly IConfiguration _configuration;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        ApplicationDbContext dbContext,
        IRegistrationAuditService auditService,
        SignInManager<ApplicationUser> signInManager,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _dbContext = dbContext;
        _auditService = auditService;
        _signInManager = signInManager;
        _configuration = configuration;
    }

    // register a new agent account asynchronously
    // return a empty list if registration succeed
    // return a list of error msg if register fail
    public async Task<IReadOnlyList<string>> RegisterAsync(
        RegisterRequestDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        // filte user input
        var email = request.Email.Trim();
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName))
        {
            return new[] { "Email, first name, and last name are required." };
        }

        // create a new application user object for identity
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            return createResult.Errors.Select(error => error.Description).ToList();
        }

        const string agentRole = "Agent";
        if (!await _roleManager.RoleExistsAsync(agentRole))
        {
            return new[] { $"Required role '{agentRole}' does not exist." };
        }

        var roleResult = await _userManager.AddToRoleAsync(user, agentRole);
        if (!roleResult.Succeeded)
        {
            return roleResult.Errors.Select(error => error.Description).ToList();
        }

        _dbContext.Agents.Add(new Agent
        {
            Id = user.Id,
            AgentFirstName = firstName,
            AgentLastName = lastName
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.RecordRegistrationAsync(
            new RegistrationAuditEvent
            {
                UserId = user.Id,
                Email = user.Email ?? email,
                AgentFirstName = firstName,
                AgentLastName = lastName,
                IpAddress = ipAddress,
                UserAgent = userAgent
            },
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Array.Empty<string>();
    }

    // Validates user credentials and returns a JWT token
    // when authentication succeeds.
    public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);

        // reject unknown or deleted accounts.
        if (user == null || user.IsDeleted)
        {
            return null;
        }

        // validate password and account status.
        var result = await _signInManager
            .CheckPasswordSignInAsync(
                user,
                request.Password,
                lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            return null;
        }

        // retrieve user roles.
        var roles = await _userManager.GetRolesAsync(user);

        // generate JWT token.
        var jwtKey = _configuration["Jwt:Key"]
            ?? throw new InvalidOperationException(
                "JWT signing key is not configured.");

        if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
        {
            throw new InvalidOperationException("JWT signing key must be at least 32 bytes.");
        }

        var issuer = _configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("JWT issuer is not configured.");

        var audience = _configuration["Jwt:Audience"] ?? throw new InvalidOperationException("JWT audience is not configured.");

        var expiresAt = DateTime.UtcNow.AddHours(1);

        // define the claims stored in the token.
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),

            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),

            new Claim(ClaimTypes.NameIdentifier, user.Id)
        };

        // Add roles to JWT claims.
        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        // Create JWT signing credentials.
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        // Create JWT.
        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        // return login response.
        return new LoginResponseDto
        {
            Token = tokenString,
            ExpiresAt = expiresAt,
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            Roles = roles.ToList()
        };
    }

    // get users method
    public async Task<PaginatedResponseDto<UserResponseDto>> GetUsersAsync(GetUsersQueryDto query, CancellationToken cancellationToken = default)
    {
        // build the query and exclude soft-deleted users
        var userQuery = _userManager.Users.AsNoTracking().Where(u => !u.IsDeleted);

        // count all users which is matching
        var totalCount = await userQuery.CountAsync(cancellationToken);

        var skip = (query.PageNumber - 1) * query.PageSize;

        // ordering and pagination
        var users = await userQuery.OrderBy(u => u.Id).Skip(skip).Take(query.PageSize).Select(u => new UserResponseDto
        {
            Id = u.Id,
            UserName = u.UserName,
            Email = u.Email,
            PhoneNumber = u.PhoneNumber,
            CreatedAt = u.CreatedAt
        }).ToListAsync(cancellationToken);

        return new PaginatedResponseDto<UserResponseDto>
        {
            Items = users,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling((double)totalCount / query.PageSize)
        };
    }

    public async Task<CurrentUserResponseDto?> GetCurrentUserAsync(string userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        var user = await _userManager.Users
            .AsNoTracking()
            .Where(user =>
                user.Id == userId &&
                !user.IsDeleted)
            .Select(user => new
            {
                user.Id,
                user.UserName,
                user.Email,
                user.CreatedAt
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            return null;
        }

        // 1. photography company create listing case
        // 2. agent listing case distribute to agent's listing case
        var listingCaseIds = await _dbContext.ListingCases
            .AsNoTracking()
            .Where(listingCase =>
                !listingCase.IsDeleted &&
                (
                    listingCase.UserId == userId ||
                    listingCase.AgentListingCases.Any(
                        relation => relation.AgentId == userId)
                ))
            .OrderBy(listingCase => listingCase.Id)
            .Select(listingCase => listingCase.Id)
            .ToListAsync(cancellationToken);

        return new CurrentUserResponseDto
        {
            Id = user.Id,
            UserName = user.UserName,
            Email = user.Email,
            CreatedAt = user.CreatedAt,
            Roles = roles
                .Where(role => !string.IsNullOrWhiteSpace(role))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            ListingCaseIds = listingCaseIds
        };
    }
}
