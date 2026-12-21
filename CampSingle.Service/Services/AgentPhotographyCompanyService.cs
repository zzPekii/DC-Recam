using System.Security.Cryptography;
using CampSingle.DataAccess.Data;
using CampSingle.Models.Entities;
using CampSingle.Service.Auditing;
using CampSingle.Service.DTOs.PhotographyCompanies;
using CampSingle.Repository.Interfaces;
using CampSingle.Service.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampSingle.Service.Services;

public sealed class AgentPhotographyCompanyService
    : IAgentPhotographyCompanyService
{
    private readonly IAgentPhotographyCompanyRepository _repository;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ApplicationDbContext _dbContext;
    private readonly IEmailSender _emailSender;
    private readonly IRegistrationAuditService _auditService;

    public AgentPhotographyCompanyService(
        IAgentPhotographyCompanyRepository repository,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        ApplicationDbContext dbContext,
        IEmailSender emailSender,
        IRegistrationAuditService auditService)
    {
        _repository = repository;
        _userManager = userManager;
        _roleManager = roleManager;
        _dbContext = dbContext;
        _emailSender = emailSender;
        _auditService = auditService;
    }

    public async Task<SearchAgentResponseDto?> SearchAgentByEmailAsync(
        string photographyCompanyId,
        string email,
        CancellationToken cancellationToken = default)
    {
        if (!await _repository.PhotographyCompanyExistsAsync(
                photographyCompanyId, cancellationToken))
        {
            throw new KeyNotFoundException("Photography company was not found.");
        }

        var normalizedEmail = email.Trim().ToUpperInvariant();
        var agent = await _repository.FindAgentByEmailAsync(
            normalizedEmail,
            cancellationToken);

        return agent is null
            ? null
            : new SearchAgentResponseDto
            {
                AgentId = agent.Id,
                Email = agent.User.Email ?? email.Trim(),
                FirstName = agent.AgentFirstName,
                LastName = agent.AgentLastName,
                CompanyName = agent.CompanyName
            };
    }

    public async Task<CreateAgentResponseDto> CreateAgentAsync(
        string photographyCompanyId,
        CreateAgentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!await _repository.PhotographyCompanyExistsAsync(
                photographyCompanyId, cancellationToken))
        {
            throw new KeyNotFoundException("Photography company was not found.");
        }

        var email = request.Email.Trim();
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName))
        {
            throw new ArgumentException("Email, first name, and last name are required.");
        }

        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            throw new DuplicateAgentEmailException();
        }

        await using var transaction = _dbContext.Database.IsRelational()
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var initialPassword = GenerateInitialPassword();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, initialPassword);
        if (!createResult.Succeeded)
        {
            if (createResult.Errors.Any(error =>
                    error.Code.Contains("Duplicate", StringComparison.OrdinalIgnoreCase)))
            {
                throw new DuplicateAgentEmailException();
            }

            throw new ArgumentException(string.Join("; ", createResult.Errors.Select(e => e.Description)));
        }

        const string agentRole = "Agent";
        if (!await _roleManager.RoleExistsAsync(agentRole))
        {
            throw new InvalidOperationException($"Required role '{agentRole}' does not exist.");
        }

        var roleResult = await _userManager.AddToRoleAsync(user, agentRole);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException("The agent role could not be assigned.");
        }

        _dbContext.Agents.Add(new Agent
        {
            Id = user.Id,
            AgentFirstName = firstName,
            AgentLastName = lastName
        });
        _dbContext.AgentPhotographyCompanies.Add(new AgentPhotographyCompany
        {
            AgentId = user.Id,
            PhotographyCompanyId = photographyCompanyId
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            await _emailSender.SendAgentWelcomeEmailAsync(
                email, firstName, initialPassword, cancellationToken);

            await _auditService.RecordRegistrationAsync(new RegistrationAuditEvent
            {
                EventType = "AgentCreatedByPhotographyCompany",
                UserId = user.Id,
                Email = email,
                AgentFirstName = firstName,
                AgentLastName = lastName,
                CreatedByUserId = photographyCompanyId
            }, cancellationToken);
        }
        catch
        {
            // Relational providers roll back through the transaction. The in-memory
            // provider used by tests has no transactions, so clean up explicitly.
            if (transaction is null)
            {
                _dbContext.AgentPhotographyCompanies.RemoveRange(
                    _dbContext.AgentPhotographyCompanies.Where(
                        relation => relation.AgentId == user.Id));
                _dbContext.Agents.RemoveRange(
                    _dbContext.Agents.Where(agent => agent.Id == user.Id));
                await _userManager.DeleteAsync(user);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            throw;
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new CreateAgentResponseDto { AgentId = user.Id, Email = email };
    }

    internal static string GenerateInitialPassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string symbols = "!@#$%^&*()-_=+";
        var required = new[]
        {
            upper[RandomNumberGenerator.GetInt32(upper.Length)],
            lower[RandomNumberGenerator.GetInt32(lower.Length)],
            digits[RandomNumberGenerator.GetInt32(digits.Length)],
            symbols[RandomNumberGenerator.GetInt32(symbols.Length)]
        };
        var all = upper + lower + digits + symbols;
        var password = required
            .Concat(Enumerable.Range(0, 20)
                .Select(_ => all[RandomNumberGenerator.GetInt32(all.Length)]))
            .ToArray();

        for (var i = password.Length - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (password[i], password[j]) = (password[j], password[i]);
        }

        return new string(password);
    }

    public async Task AddAgentAsync(
        string photographyCompanyId,
        string agentId,
        CancellationToken cancellationToken = default)
    {
        if (!await _repository.PhotographyCompanyExistsAsync(
                photographyCompanyId,
                cancellationToken))
        {
            throw new KeyNotFoundException("Photography company was not found.");
        }

        if (!await _repository.AgentExistsAsync(agentId, cancellationToken))
        {
            throw new KeyNotFoundException("Agent was not found.");
        }

        if (await _repository.RelationExistsAsync(
                agentId,
                photographyCompanyId,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "The agent is already associated with this photography company.");
        }

        await _repository.AddAsync(
            new AgentPhotographyCompany
            {
                AgentId = agentId,
                PhotographyCompanyId = photographyCompanyId
            },
            cancellationToken);
    }

    public async Task<IReadOnlyList<PhotographyCompanyAgentResponseDto>> GetAgentsAsync(string photographyCompanyId, CancellationToken cancellationToken = default)
    {
        if (!await _repository.PhotographyCompanyExistsAsync(photographyCompanyId, cancellationToken))
        {
            throw new KeyNotFoundException("Photography company was not found.");
        }

        var agents = await _repository.GetAgentsByPhotographyCompanyIdAsync(photographyCompanyId, cancellationToken);

        return agents.Select(agent => new PhotographyCompanyAgentResponseDto
        {
            AgentId = agent.Id,
            Email = agent.User.Email ?? string.Empty,
            FirstName = agent.AgentFirstName,
            LastName = agent.AgentLastName,
            CompanyName = agent.CompanyName
        }).ToList();
    }
}

public sealed class DuplicateAgentEmailException : InvalidOperationException
{
    public DuplicateAgentEmailException() : base("An account with this email already exists.")
    {
    }
}
