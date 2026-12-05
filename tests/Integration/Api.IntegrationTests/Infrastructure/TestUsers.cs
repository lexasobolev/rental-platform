using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using RentalPlatform.Identity.Contracts;
using RentalPlatform.Identity.Infrastructure.Persistence;

namespace RentalPlatform.Api.IntegrationTests.Infrastructure;

public sealed record TestUser(HttpClient Client, Guid Id, string Email, string Password, string AccessToken);

public sealed record LoginResponse(string TokenType, string AccessToken, long ExpiresIn, string RefreshToken);

internal sealed record MeResponse(Guid Id, string Email, string DisplayName, bool IsModerator);

/// <summary>Creates confirmed, signed-in users through the public API, the same way a real client does.</summary>
public static class TestUsers
{
    public const string Password = "correct-horse-42";

    public static string NewEmail(string prefix = "user") => $"{prefix}-{Guid.NewGuid():N}@example.com";

    public static async Task RegisterAndConfirmAsync(ApiFactory factory, string email, string password = Password)
    {
        using var client = factory.CreateClient();
        var register = await client.PostAsJsonAsync("/api/auth/register", new { email, password });
        register.EnsureSuccessStatusCode();
        var confirm = await client.GetAsync(factory.Emails.LatestLinkTo(email));
        confirm.EnsureSuccessStatusCode();
    }

    public static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
        await client.PostAsJsonAsync("/api/auth/login", new { email, password });

    /// <summary>A user with the Moderator role (granted directly, as configuration would on startup).</summary>
    public static async Task<TestUser> CreateModeratorAsync(ApiFactory factory)
    {
        var email = NewEmail("moderator");
        await RegisterAndConfirmAsync(factory, email);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = await users.FindByEmailAsync(email);
            (await users.AddToRoleAsync(user!, Roles.Moderator)).Succeeded.ShouldBeTrue();
        }

        return await SignInAsync(factory, email);
    }

    public static async Task<TestUser> CreateAsync(ApiFactory factory, string prefix = "user")
    {
        var email = NewEmail(prefix);
        await RegisterAndConfirmAsync(factory, email);
        return await SignInAsync(factory, email);
    }

    private static async Task<TestUser> SignInAsync(ApiFactory factory, string email)
    {
        var client = factory.CreateClient();
        var login = await LoginAsync(client, email, Password);
        login.EnsureSuccessStatusCode();
        var tokens = await login.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);

        var me = await client.GetFromJsonAsync<MeResponse>("/api/me");
        return new TestUser(client, me!.Id, email, Password, tokens.AccessToken);
    }
}
