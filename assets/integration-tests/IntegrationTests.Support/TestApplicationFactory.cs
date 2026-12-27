using System.Security.Cryptography;
using Application.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace IntegrationTests.Support;

/// <summary>
/// Hosts the real application against a test database. Time is a <see cref="FakeTimeProvider"/>,
/// so lifecycle and expiry behavior is deterministic and background workers only run when a test advances the clock.
/// </summary>
internal sealed class TestApplicationFactory : WebApplicationFactory<Program>
{
    public static readonly DateTimeOffset StartTime = new(2026, 6, 15, 10, 0, 0, TimeSpan.Zero);

    // A throwaway key per host, long enough for the application's signing-key check.
    private const int SigningKeyByteLength = 64;

    private readonly string _connectionString;
    private readonly string _storageRoot = Path.Combine(Path.GetTempPath(), $"app-tests-{Guid.NewGuid():N}");

    public TestApplicationFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    public FakeTimeProvider Time { get; } = new(StartTime);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // Test output shows failures. Per-query and lifetime logs only bury them.
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.UseSetting("Logging:LogLevel:Microsoft.EntityFrameworkCore", "Warning");
        // Settings are read while the application starts, so they are applied before the host is built.
        builder.UseSetting("ConnectionStrings:ProjectName", _connectionString);
        builder.UseSetting("Jwt:SigningKeyBase64", Convert.ToBase64String(RandomNumberGenerator.GetBytes(SigningKeyByteLength)));
        // Only for projects that store files. Remove it, _storageRoot, and Dispose otherwise.
        builder.UseSetting("FileStorage:RootPath", _storageRoot);
        builder.UseSetting("DatabaseMigrations:Enabled", bool.FalseString);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Time);
            UseTestIdentityWhenPresent(services);
            // Tokens are issued by the fake clock, so they must also be validated by it.
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme,
                options => options.TokenValidationParameters.LifetimeValidator = (notBefore, expires, _, _) =>
                    (notBefore is null || notBefore <= Time.GetUtcNow().UtcDateTime) &&
                    (expires is null || expires > Time.GetUtcNow().UtcDateTime));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(_storageRoot))
        {
            Directory.Delete(_storageRoot, recursive: true);
        }
    }

    // A use-case test sets an identity on its scope. Calls that arrive over HTTP keep the real token-based user,
    // which the application registers both as itself and as ICurrentUser.
    private static void UseTestIdentityWhenPresent(IServiceCollection services)
    {
        var httpUserType = services
            .Select(descriptor => descriptor.ServiceType)
            .Single(type => type.IsClass && typeof(ICurrentUser).IsAssignableFrom(type));
        services.RemoveAll<ICurrentUser>();
        services.AddScoped<TestIdentityHolder>();
        services.AddScoped<ICurrentUser>(provider =>
            provider.GetRequiredService<TestIdentityHolder>().Identity is { } identity
                ? new FixedCurrentUser(identity)
                : (ICurrentUser)provider.GetRequiredService(httpUserType));
    }
}
