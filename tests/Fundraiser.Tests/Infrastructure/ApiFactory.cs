using Fundraiser.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
<<<<<<< HEAD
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
=======
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Fundraiser.Tests.Infrastructure;

// One ApiFactory (= one in-memory API + one fresh test database) is shared by every class
// marked [Collection(IntegrationCollection.Name)]. Starting the app and migrating the DB
// once keeps the suite fast.
// Why a COLLECTION fixture and not an assembly-wide one: unit tests are not in this
// collection, so running them never starts the API or touches Postgres.
[CollectionDefinition(Name)]
public class IntegrationCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Integration";
}

// WebApplicationFactory<Program> boots the REAL API (Program.cs, all endpoints, auth,
// validation, EF Core) inside the test process. Requests never touch the network: the
// HttpClient it creates talks straight to the in-memory server.
//
// What we change for tests:
//   - environment "Testing" (not Development: no Scalar/OpenAPI, no user secrets loaded by the app)
//   - the connection string → a separate "<your dev db>_test" database
//   - a fixed JWT secret (tokens only need to be valid inside this test run)
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Only used to sign test tokens. Not a real secret.
    private const string TestJwtSecret = "test-only-secret-that-is-long-enough-for-hmac-sha256!!";

    public string ConnectionString { get; } = BuildTestConnectionString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // Added LAST, so these values win over appsettings.json.
        builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = ConnectionString,
                ["Jwt:Secret"] = TestJwtSecret,
                ["Jwt:Issuer"] = "FundraiserApi",
                ["Jwt:Audience"] = "FundraiserUsers",
            }));
    }

    // Runs once before the first test: start from an EMPTY database and apply every migration.
    // Bonus: if a migration is broken, every test fails here with a clear error, which is
    // exactly the kind of drift that caused "column c.CreatedAt does not exist".
    public async ValueTask InitializeAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }

    // DisposeAsync() comes from WebApplicationFactory and stops the in-memory server.

    // An HttpClient for the API. https:// so UseHttpsRedirection (on outside Development)
    // has nothing to redirect.
    public HttpClient CreateApiClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    // A DbContext for checking or seeding data directly (e.g. a campaign that already ended,
    // which the API itself refuses to create). Dispose the scope when done.
    public AsyncServiceScope CreateDbScope(out AppDbContext db)
    {
        var scope = Services.CreateAsyncScope();
        db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return scope;
    }

    // Where the test DB lives:
    //   1. env var FUNDRAISER_TEST_DB (a full connection string), if set; otherwise
    //   2. your dev connection string from user secrets, with "_test" added to the database name.
    // SAFETY: the tests DELETE the database they use, so we refuse to run unless its name
    // ends with "_test". That guard is what keeps your dev data safe.
    private static string BuildTestConnectionString()
    {
        var fromEnv = Environment.GetEnvironmentVariable("FUNDRAISER_TEST_DB");
        string connectionString;

        if (!string.IsNullOrWhiteSpace(fromEnv))
        {
            connectionString = fromEnv;
        }
        else
        {
            var config = new ConfigurationBuilder()
                .AddUserSecrets<Program>(optional: true)
                .AddEnvironmentVariables()
                .Build();

            var dev = config.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(dev))
            {
                throw new InvalidOperationException(
                    "No connection string found. Set FUNDRAISER_TEST_DB, or set ConnectionStrings:DefaultConnection " +
                    "in the API's user secrets (the tests use the same server with a '_test' database).");
            }

            var builder = new NpgsqlConnectionStringBuilder(dev);
            builder.Database = $"{builder.Database}_test";
            connectionString = builder.ConnectionString;
        }

        var database = new NpgsqlConnectionStringBuilder(connectionString).Database;
        if (database is null || !database.EndsWith("_test", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Refusing to run tests against database '{database}': its name must end with '_test' " +
                "because the tests delete and recreate it.");
        }

        return connectionString;
    }
>>>>>>> e423463 (updates)
}
