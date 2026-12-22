using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CampSingle.Models.Entities;
using CampSingle.Service.Auditing;
using CampSingle.Service.DTOs.Auth;
using CampSingle.Tests.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CampSingle.Tests.Integration.Api;

public sealed class AccountPasswordApiIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>, IDisposable
{
    private const string ChangePasswordUrl = "/api/users/me/password";
    private const string LoginUrl = "/api/auth/login";
    private const string CurrentPassword = "CurrentPassword123!";
    private const string NewPassword = "NextPassword456!";

    private readonly RecordingPasswordChangeAuditService _audit = new();
    private readonly WebApplicationFactory<Program> _factory;

    public AccountPasswordApiIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IPasswordChangeAuditService>();
                services.AddSingleton<IPasswordChangeAuditService>(_audit);
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                });
            }));
    }

    [Fact]
    public async Task ChangePassword_ValidRequest_UpdatesLoginCredentialsAndAuditsOnce()
    {
        var user = await SeedUserAsync();
        using var client = await CreateAuthenticatedClientAsync(user);

        using var response = await client.PutAsJsonAsync(ChangePasswordUrl, new
        {
            CurrentPassword,
            NewPassword
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(user.Id, Assert.Single(_audit.UserIds));

        using var oldLogin = await LoginAsync(client, user.Email!, CurrentPassword);
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);

        using var newLogin = await LoginAsync(client, user.Email!, NewPassword);
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
    }

    [Theory]
    [InlineData("WrongPassword789!", NewPassword)]
    [InlineData(CurrentPassword, "abc")]
    [InlineData(CurrentPassword, "")]
    public async Task ChangePassword_InvalidRequest_PreservesPasswordAndDoesNotAudit(
        string currentPassword,
        string newPassword)
    {
        var user = await SeedUserAsync();
        using var client = await CreateAuthenticatedClientAsync(user);

        using var response = await client.PutAsJsonAsync(ChangePasswordUrl, new
        {
            CurrentPassword = currentPassword,
            NewPassword = newPassword
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_audit.UserIds);

        using var login = await LoginAsync(client, user.Email!, CurrentPassword);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();
        using var response = await client.PutAsJsonAsync(ChangePasswordUrl, new
        {
            CurrentPassword,
            NewPassword
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(_audit.UserIds);
    }

    [Fact]
    public async Task ChangePassword_DeletedAccountWithValidToken_ReturnsUnauthorized()
    {
        var user = await SeedUserAsync();
        using var client = await CreateAuthenticatedClientAsync(user);

        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var storedUser = await userManager.FindByIdAsync(user.Id);
            Assert.NotNull(storedUser);

            storedUser.IsDeleted = true;
            Assert.True((await userManager.UpdateAsync(storedUser)).Succeeded);
        }

        using var response = await client.PutAsJsonAsync(ChangePasswordUrl, new
        {
            CurrentPassword,
            NewPassword
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(_audit.UserIds);
    }

    private async Task<ApplicationUser> SeedUserAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var email = $"change-password-{Guid.NewGuid():N}@test.local";
        var user = new ApplicationUser { UserName = email, Email = email };

        var result = await userManager.CreateAsync(user, CurrentPassword);
        Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(error => error.Description)));
        return user;
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(ApplicationUser user)
    {
        var client = _factory.CreateClient();
        using var response = await LoginAsync(client, user.Email!, CurrentPassword);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var login = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(login);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);

        return client;
    }

    private static Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string email,
        string password)
    {
        return client.PostAsJsonAsync(LoginUrl, new LoginRequestDto
        {
            Email = email,
            Password = password
        });
    }

    public void Dispose()
    {
        _factory.Dispose();
    }

    private sealed class RecordingPasswordChangeAuditService : IPasswordChangeAuditService
    {
        public List<string> UserIds { get; } = [];

        public Task RecordPasswordChangedAsync(string userId)
        {
            UserIds.Add(userId);
            return Task.CompletedTask;
        }
    }
}
