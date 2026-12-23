using Main.Common;
using Main.Common.Models;
using Main.Infrastructure;
using Main.Infrastructure.DatabaseContext;
using Main.Infrastructure.ICrosscuttingServices;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Collections.Concurrent;
using AppIdentityDb = Main.Infrastructure.DatabaseContext.IdentityAppDbContext;

namespace SaaSStore.IntegrationTests;

public class CustomWebApplicationFactory: WebApplicationFactory<Program>
{
    private readonly string _dbSuffix = Guid.NewGuid().ToString("N");

    public FakeEmailSenderService EmailStub { get; } = new ();

    protected override void ConfigureWebHost (IWebHostBuilder builder)
    {
        _ = builder.UseEnvironment ("Testing");

        _ = builder.ConfigureServices (services =>
        {
            // 1. Remove existing SQL Server DbContext & DbContextOptions registrations
            var dbDescriptors = services
                .Where(d => d.ServiceType == typeof(AppIdentityDb) ||
                            d.ServiceType == typeof(TenantDbContext) ||
                            d.ServiceType == typeof(LogDbContext) ||
                            d.ServiceType == typeof(DbContextOptions) ||
                            (d.ServiceType.IsGenericType &&
                             d.ServiceType.GetGenericTypeDefinition() == typeof(DbContextOptions<>)))
                .ToList();

            foreach ( var descriptor in dbDescriptors )
            {
                _ = services.Remove (descriptor);
            }

            // 2. Register isolated In-Memory DbContexts explicitly via factories
            _ = services.AddScoped (sp =>
            {
                var options = new DbContextOptionsBuilder()
                    .UseInMemoryDatabase($"IdentityTestDb_{_dbSuffix}")
                    .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                    .Options;
                return new AppIdentityDb (options,sp.GetRequiredService<ITenantSetter> ());
            });

            _ = services.AddScoped (sp =>
            {
                var options = new DbContextOptionsBuilder<TenantDbContext>()
                    .UseInMemoryDatabase($"TenantTestDb_{_dbSuffix}")
                    .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                    .Options;
                return new TenantDbContext (options,sp.GetRequiredService<ITenantSetter> ());
            });

            _ = services.AddScoped (sp =>
            {
                var options = new DbContextOptionsBuilder<LogDbContext>()
                    .UseInMemoryDatabase($"LogTestDb_{_dbSuffix}")
                    .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                    .Options;
                return new LogDbContext (options,sp.GetRequiredService<ITenantSetter> ());
            });

            // 3. Register singleton email stub so tests can inspect generated verification links
            _ = services.RemoveAll (typeof (IEmailSenderService));
            _ = services.AddSingleton<IEmailSenderService> (EmailStub);

            // 4. Bypass Antiforgery validation in automated HTTP tests
            _ = services.RemoveAll (typeof (IAntiforgery));
            _ = services.AddSingleton<IAntiforgery,NoOpAntiforgery> ();
        });
    }

    public async Task EnsureSeededAsync ()
    {
        using var scope = Services.CreateScope();
        var identityDb = (AppIdentityDb)scope.ServiceProvider.GetRequiredService(typeof(AppIdentityDb));
        var tenantDb = (TenantDbContext)scope.ServiceProvider.GetRequiredService(typeof(TenantDbContext));
        var logDb = (LogDbContext)scope.ServiceProvider.GetRequiredService(typeof(LogDbContext));

        _ = await identityDb.Database.EnsureCreatedAsync ();
        _ = await tenantDb.Database.EnsureCreatedAsync ();
        _ = await logDb.Database.EnsureCreatedAsync ();
    }
}

public sealed class FakeEmailSenderService: IEmailSenderService
{
    public ConcurrentBag<VerifyDataModel> SentVerifications { get; } = new ();

    public Task<string> SendEmailAsync (string userId) => Task.FromResult ("mock-sent");

    public Task SendEmailAsync (string email,string subject,string htmlMessage) => Task.CompletedTask;

    public Task SendEmailVerificationAsync (VerifyDataModel verifyEmailDataModel)
    {
        SentVerifications.Add (verifyEmailDataModel);
        return Task.CompletedTask;
    }

    public Task SendResetPasswordEmailAsync (ResetDataModel resetEmailDataModel) => Task.CompletedTask;

    public Task SendEmailAsync (string to,string subject,string body,CancellationToken ct = default) => Task.CompletedTask;
}

internal sealed class NoOpAntiforgery: IAntiforgery
{
    public AntiforgeryTokenSet GetAndStoreTokens (HttpContext httpContext) =>
        new ("test-token","test-cookie","__RequestVerificationToken","X-CSRF-TOKEN");

    public AntiforgeryTokenSet GetTokens (HttpContext httpContext) =>
        new ("test-token","test-cookie","__RequestVerificationToken","X-CSRF-TOKEN");

    public Task<bool> IsRequestValidAsync (HttpContext httpContext) => Task.FromResult (true);
    public Task ValidateRequestAsync (HttpContext httpContext) => Task.CompletedTask;
    public void SetCookieTokenAndHeader (HttpContext httpContext)
    {
    }
}
