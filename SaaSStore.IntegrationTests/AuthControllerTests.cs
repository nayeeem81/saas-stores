using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using AppIdentityDb = Main.Infrastructure.DatabaseContext.IdentityAppDbContext;

namespace SaaSStore.IntegrationTests;

public class AuthControllerTests: IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AuthControllerTests (CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateTenantClient (string host = "tenetors.com",bool handleCookies = false)
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = handleCookies,
            BaseAddress = new Uri($"https://{host}")
        });
        client.DefaultRequestHeaders.Host = host;
        return client;
    }

    [Fact]
    public async Task GetLogin_OnValidTenantHost_ReturnsSuccess ()
    {
        await _factory.EnsureSeededAsync ();
        var client = CreateTenantClient("tenetors.com");

        var response = await client.GetAsync("/Auth/Login");

        Assert.Equal (HttpStatusCode.OK,response.StatusCode);
    }

    [Fact]
    public async Task PostLogin_WithInvalidPassword_DoesNotIssueAuthCookies ()
    {
        await _factory.EnsureSeededAsync ();
        var client = CreateTenantClient("tenetors.com");

        var formData = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "admin@system.com",
            ["Password"] = "WrongPassword!999"
        });

        var response = await client.PostAsync("/Auth/Login", formData);

        Assert.Equal (HttpStatusCode.OK,response.StatusCode);
        Assert.False (response.Headers.Contains ("Set-Cookie") &&
                     response.Headers.GetValues ("Set-Cookie").Any (c => c.Contains (".App.AccessToken.")));
    }

    [Fact]
    public async Task PostLogin_WithValidSeededRootAdmin_IssuesJwtCookiesAndRedirectsHome ()
    {
        await _factory.EnsureSeededAsync ();
        var client = CreateTenantClient("tenetors.com");

        var formData = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "admin@system.com",
            ["Password"] = "Focus@1nm"
        });

        var response = await client.PostAsync("/Auth/Login", formData);

        Assert.Equal (HttpStatusCode.Redirect,response.StatusCode);
        Assert.True (response.Headers.TryGetValues ("Set-Cookie",out var cookies));
        Assert.Contains (cookies,c => c.Contains ($".App.AccessToken.{AppIdentityDb.RootTenantId}"));
        Assert.Contains (cookies,c => c.Contains ($".App.RefreshToken.{AppIdentityDb.RootTenantId}"));
    }

    [Fact]
    public async Task PostLogin_StoreOwnerOnRootPortal_RedirectsToTenantSubdomain ()
    {
        await _factory.EnsureSeededAsync ();
        var client = CreateTenantClient("tenetors.com");

        var formData = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "tenant1.admin@test.com",
            ["Password"] = "Focus@1nm"
        });

        var response = await client.PostAsync("/Auth/Login", formData);

        Assert.Equal (HttpStatusCode.Redirect,response.StatusCode);
        Assert.Equal ("https://tenant1.tenetors.com/",response.Headers.Location?.ToString ());
        Assert.True (response.Headers.TryGetValues ("Set-Cookie",out var cookies));
        Assert.Contains (cookies,c => c.Contains ($".App.AccessToken.{AppIdentityDb.Tenant1Id}"));
    }

    [Fact]
    public async Task FullRegistrationAndEmailVerificationFlow_CreatesUserVerifiesEmailAndAllowsLogin ()
    {
        await _factory.EnsureSeededAsync ();
        var client = CreateTenantClient("tenetors.com");
        var uniqueEmail = $"newstore_{Guid.NewGuid():N}@example.com";

        // 1. Submit Registration Form
        var registerForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["UserName"] = uniqueEmail,
            ["Email"] = uniqueEmail,
            ["Phone"] = "+8801700000000",
            ["Password"] = "StrongPass@123",
            ["RePassword"] = "StrongPass@123",
            ["ClientName"] = "Integration Test Store"
        });

        var registerResponse = await client.PostAsync("/Auth/Registration", registerForm);
        Assert.Equal (HttpStatusCode.Redirect,registerResponse.StatusCode);
        Assert.Contains ("VerifyEmailSent",registerResponse.Headers.Location?.ToString ());

        // 2. Capture the verification link sent to FakeEmailSenderService
        var sentEmail = _factory.EmailStub.SentVerifications
            .FirstOrDefault(v => v.Email.Equals(uniqueEmail, StringComparison.OrdinalIgnoreCase));

        Assert.NotNull (sentEmail);
        Assert.False (string.IsNullOrWhiteSpace (sentEmail!.VerifyLink));

        // 3. Follow the verification link (GET /Auth/VerifyLink?Email=...&Token=...)
        var verifyUri = new Uri(sentEmail.VerifyLink);
        var verifyResponse = await client.GetAsync(verifyUri.PathAndQuery);
        Assert.Equal (HttpStatusCode.Redirect,verifyResponse.StatusCode);
        Assert.Contains ("VerifyComplete",verifyResponse.Headers.Location?.ToString ());

        // 4. Confirm the newly verified user can now sign in and receive JWT cookies
        var loginForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = uniqueEmail,
            ["Password"] = "StrongPass@123"
        });

        var loginResponse = await client.PostAsync("/Auth/Login", loginForm);
        Assert.Equal (HttpStatusCode.Redirect,loginResponse.StatusCode);
        Assert.True (loginResponse.Headers.TryGetValues ("Set-Cookie",out var cookies));
        Assert.Contains (cookies,c => c.Contains (".App.AccessToken."));
    }

    [Fact]
    public async Task PostLogout_AuthenticatedUser_DeletesAuthCookiesAndRevokesRefreshTokens ()
    {
        await _factory.EnsureSeededAsync ();
        // Enable cookie container so login cookies automatically attach to the subsequent Logout POST
        var client = CreateTenantClient("tenetors.com", handleCookies: true);

        // 1. Sign in as seeded Root Admin
        var loginForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "admin@system.com",
            ["Password"] = "Focus@1nm"
        });
        var loginResponse = await client.PostAsync("/Auth/Login", loginForm);
        Assert.Equal (HttpStatusCode.Redirect,loginResponse.StatusCode);

        // 2. Send POST /Auth/Logout
        var logoutResponse = await client.PostAsync("/Auth/Logout", new FormUrlEncodedContent(Array.Empty<KeyValuePair<string, string>>()));

        Assert.Equal (HttpStatusCode.Redirect,logoutResponse.StatusCode);
        Assert.True (logoutResponse.Headers.Contains ("X-Clear-Cache"));

        // Verify Set-Cookie headers expire/clear the access and refresh tokens
        Assert.True (logoutResponse.Headers.TryGetValues ("Set-Cookie",out var setCookies));
        Assert.Contains (setCookies,c => c.Contains ($".App.AccessToken.{AppIdentityDb.RootTenantId}=;"));
        Assert.Contains (setCookies,c => c.Contains ($".App.RefreshToken.{AppIdentityDb.RootTenantId}=;"));

        // Verify refresh tokens in DB were revoked
        using var scope = _factory.Services.CreateScope();
        var identityDb = (AppIdentityDb)scope.ServiceProvider.GetRequiredService(typeof(AppIdentityDb));
        var activeTokens = await identityDb.ApplicationUserRefreshTokens
            .Where(t => t.UserId == AppIdentityDb.GlobalAdminUserId.ToString() && !t.IsRevoked)
            .ToListAsync();
        Assert.Empty (activeTokens);
    }
}
