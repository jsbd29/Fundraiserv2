using Fundraiser.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace Fundraiser.Tests.Infrastructure;

/// <summary>
/// Starts ONE real PostgreSQL container and ONE in-memory copy of the API for all tests.
///
/// Why a real database instead of EF Core's in-memory provider?
/// The in-memory provider has no transactions, no unique indexes and no SQL, so it
/// would happily pass tests that fail in production (duplicate emails, race conditions
/// on the donation total). Testcontainers costs a few seconds of startup and removes
/// that whole class of false confidence.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder()
        .WithImage("postgres:17-alpine")
        .Build();

    // Test-only signing key. It must be >= 32 chars (JwtOptions validation).
    private const string TestJwtSecret = "test-only-secret-key-at-least-32-characters-long";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // UseSetting overrides configuration before Program.cs reads it,
        // so the API connects to the container and signs tokens with the test key.
        builder.UseSetting("ConnectionStrings:DefaultConnection", _db.GetConnectionString());
        builder.UseSetting("Jwt:Secret", TestJwtSecret);
        builder.UseEnvironment("Development");
    }

    public async Task InitializeAsync()
    {
        await _db.StartAsync();

        // Apply the real migrations (not EnsureCreated), so the tests also prove the
        // migration history builds the schema the code expects.
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await context.Database.MigrateAsync();
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
    }
}

/// <summary>
/// Every test class marked [Collection(ApiCollection.Name)] shares the same ApiFactory,
/// so the container starts once per test run instead of once per class.
/// </summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
