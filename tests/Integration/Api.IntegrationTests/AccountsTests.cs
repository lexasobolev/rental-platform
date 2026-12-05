using System.Net;
using System.Net.Http.Json;
using RentalPlatform.Api.IntegrationTests.Infrastructure;

namespace RentalPlatform.Api.IntegrationTests;

/// <summary>E2-1: registration, email confirmation, sign-in and lockout.</summary>
[Collection(ApiCollection.Name)]
public class AccountsTests(ApiFactory factory)
{
    [Fact]
    public async Task Register_SendsConfirmationEmail_AndSignInIsRefusedUntilConfirmed()
    {
        using var client = factory.CreateClient();
        var email = TestUsers.NewEmail();

        var register = await client.PostAsJsonAsync("/api/auth/register", new { email, password = TestUsers.Password });
        register.StatusCode.ShouldBe(HttpStatusCode.OK);
        factory.Emails.To(email).ShouldHaveSingleItem().Subject.ShouldContain("Confirm");

        var beforeConfirmation = await TestUsers.LoginAsync(client, email, TestUsers.Password);
        beforeConfirmation.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        (await client.GetAsync(factory.Emails.LatestLinkTo(email))).EnsureSuccessStatusCode();

        var afterConfirmation = await TestUsers.LoginAsync(client, email, TestUsers.Password);
        afterConfirmation.StatusCode.ShouldBe(HttpStatusCode.OK);
        var tokens = await afterConfirmation.Content.ReadFromJsonAsync<LoginResponse>();
        tokens!.AccessToken.ShouldNotBeNullOrWhiteSpace();
        tokens.RefreshToken.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Register_WithExistingEmail_IsRejected()
    {
        using var client = factory.CreateClient();
        var email = TestUsers.NewEmail();
        await TestUsers.RegisterAndConfirmAsync(factory, email);

        var again = await client.PostAsJsonAsync("/api/auth/register", new { email, password = TestUsers.Password });

        again.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_WithShortPassword_IsRejected()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new { email = TestUsers.NewEmail(), password = "short1" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task FiveFailedSignIns_LockTheAccount_EvenForTheCorrectPassword()
    {
        using var client = factory.CreateClient();
        var email = TestUsers.NewEmail();
        await TestUsers.RegisterAndConfirmAsync(factory, email);

        for (var i = 0; i < 5; i++)
        {
            (await TestUsers.LoginAsync(client, email, "wrong-password")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        var correct = await TestUsers.LoginAsync(client, email, TestUsers.Password);

        correct.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await correct.Content.ReadAsStringAsync()).ShouldContain("Locked", Case.Insensitive);
    }

    [Fact]
    public async Task PasswordIsNotStoredInPlainText()
    {
        var user = await TestUsers.CreateAsync(factory);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RentalPlatform.Identity.Infrastructure.Persistence.IdentityDbContext>();
        var stored = await db.Users.SingleAsync(u => u.Id == user.Id);

        stored.PasswordHash.ShouldNotBeNull();
        stored.PasswordHash.ShouldNotContain(TestUsers.Password);
    }
}
