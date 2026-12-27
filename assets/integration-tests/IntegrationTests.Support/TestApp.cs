using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace IntegrationTests.Support;

/// <summary>
/// The application under test for one test class: the real host on its own migrated database and a controllable clock.
/// Declare it as an <c>IClassFixture</c>. Tests in the class share this host, so each test creates its own tenants and data.
/// </summary>
public sealed class TestApp : IAsyncLifetime
{
    private static readonly Uri SecureBaseAddress = new("https://localhost");
    private readonly PostgresFixture _postgres;

    public TestApp(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    internal TestApplicationFactory Factory { get; private set; } = null!;
    public FakeTimeProvider Time => Factory.Time;

    /// <summary>The business date at the test clock's current instant.</summary>
    public DateOnly Today => DateOnly.FromDateTime(Time.GetUtcNow().UtcDateTime);

    public async ValueTask InitializeAsync() =>
        Factory = new TestApplicationFactory(await _postgres.CreateDatabaseAsync());

    public async ValueTask DisposeAsync()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }
    }

    /// <summary>
    /// An HTTP client for the test server with no signed-in person. The base address is secure because credential
    /// endpoints require HTTPS. Redirects and cookies are left for the test to assert.
    /// </summary>
    public HttpClient CreateApiClient() => Factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = SecureBaseAddress,
        AllowAutoRedirect = false,
        HandleCookies = false
    });

    /// <summary>Runs an operation, such as a use case, as the given signed-in person.</summary>
    public async Task<T> RunAsAsync<T>(TestIdentity identity, Func<IServiceProvider, Task<T>> operation)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TestIdentityHolder>().Identity = identity;
        return await operation(scope.ServiceProvider);
    }

    /// <summary>Runs an operation with no signed-in person.</summary>
    public async Task<T> RunAnonymouslyAsync<T>(Func<IServiceProvider, Task<T>> operation)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return await operation(scope.ServiceProvider);
    }

    /// <summary>Changes the database directly. Use it to arrange state that the scenario does not exercise.</summary>
    public async Task ArrangeAsync(Func<AppDbContext, Task> change)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await change(database);
        await database.SaveChangesAsync();
    }

    /// <summary>Reads the database directly to assert persisted state.</summary>
    public async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}
