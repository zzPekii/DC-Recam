using CampSingle.Models.Entities;
using CampSingle.Service.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace CampSingle.Tests.Unit.Services;

public class AuthServiceTests
{
    [Fact]
    public async Task LoginAsync_UnknownUser_ReturnsNull()
    {
        var userManager = CreateUserManagerMock();
        userManager
            .Setup(manager => manager.FindByEmailAsync("unknown@test.local"))
            .ReturnsAsync((ApplicationUser?)null);

        var service = CreateAuthService(userManager);

        var result = await service.LoginAsync(new()
        {
            Email = "unknown@test.local",
            Password = "Password123!"
        });

        Assert.Null(result);
    }

    [Fact]
    public async Task LoginAsync_DeletedUser_ReturnsNull()
    {
        var user = new ApplicationUser
        {
            Id = "deleted-user",
            Email = "deleted@test.local",
            IsDeleted = true
        };

        var userManager = CreateUserManagerMock();
        userManager
            .Setup(manager => manager.FindByEmailAsync(user.Email!))
            .ReturnsAsync(user);

        var service = CreateAuthService(userManager);

        var result = await service.LoginAsync(new()
        {
            Email = user.Email!,
            Password = "Password123!"
        });

        Assert.Null(result);
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsJwtResponse()
    {
        var user = new ApplicationUser
        {
            Id = "user-1",
            Email = "photo@test.local",
            UserName = "photo@test.local"
        };

        var userManager = CreateUserManagerMock();
        userManager
            .Setup(manager => manager.FindByEmailAsync(user.Email!))
            .ReturnsAsync(user);
        userManager
            .Setup(manager => manager.GetRolesAsync(user))
            .ReturnsAsync(new List<string> { "Photography Company" });

        var signInManager = CreateSignInManagerMock(userManager);
        signInManager
            .Setup(manager => manager.CheckPasswordSignInAsync(
                user,
                "Password123!",
                true))
            .ReturnsAsync(SignInResult.Success);

        var service = CreateAuthService(userManager, signInManager);

        var result = await service.LoginAsync(new()
        {
            Email = user.Email!,
            Password = "Password123!"
        });

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result!.Token));
        Assert.Equal(user.Id, result.UserId);
        Assert.Equal(user.Email, result.Email);
        Assert.Contains("Photography Company", result.Roles);
    }

    private static AuthService CreateAuthService(
        Mock<UserManager<ApplicationUser>> userManager,
        Mock<SignInManager<ApplicationUser>>? signInManager = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "test-key-that-is-at-least-32-bytes-long-12345",
                ["Jwt:Issuer"] = "CampSingle.API",
                ["Jwt:Audience"] = "CampSingle.Client"
            })
            .Build();

        signInManager ??= CreateSignInManagerMock(userManager);

        return new AuthService(
            userManager.Object,
            null!,
            null!,
            null!,
            signInManager.Object,
            configuration);
    }

    private static Mock<UserManager<ApplicationUser>> CreateUserManagerMock()
    {
        return new Mock<UserManager<ApplicationUser>>(
            Mock.Of<IUserStore<ApplicationUser>>(),
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!);
    }

    private static Mock<SignInManager<ApplicationUser>> CreateSignInManagerMock(
        Mock<UserManager<ApplicationUser>> userManager)
    {
        return new Mock<SignInManager<ApplicationUser>>(
            userManager.Object,
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IUserClaimsPrincipalFactory<ApplicationUser>>(),
            null!,
            Mock.Of<ILogger<SignInManager<ApplicationUser>>>(),
            Mock.Of<IAuthenticationSchemeProvider>(),
            Mock.Of<IUserConfirmation<ApplicationUser>>());
    }
}
