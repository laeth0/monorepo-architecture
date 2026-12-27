using System.Data.Common;
using Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Infrastructure.Persistence;

internal sealed class DatabaseMigrationHostedService : IHostedService
{
    // Keep this database-local lock key stable across application versions ("MIGRATE1").
    private const long MigrationLockKey = 0x4D49475241544531;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly DatabaseMigrationOptions _options;
    private readonly ILogger<DatabaseMigrationHostedService> _logger;

    public DatabaseMigrationHostedService(
        IServiceScopeFactory scopeFactory,
        IOptions<DatabaseMigrationOptions> options,
        ILogger<DatabaseMigrationHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;
        if (!database.GetMigrations().Any())
        {
            _logger.LogInformation("No EF Core migrations are available to apply.");
            return;
        }

        // A dedicated physical session releases the advisory lock when the scope disposes it.
        // Provider connection strings can redact the password, so use the original configuration.
        var connectionString = new NpgsqlConnectionStringBuilder(_options.ConnectionString)
        {
            Multiplexing = false,
            Pooling = false
        };
        await using var lockConnection = new NpgsqlConnection(connectionString.ConnectionString);
        await OpenConnectionAsync(lockConnection, cancellationToken);

        // EF may reopen its own connections during migration. Hold the lock on a separate session.
        await using var command = new NpgsqlCommand("SELECT pg_advisory_lock(@key)", lockConnection);
        command.Parameters.AddWithValue("key", MigrationLockKey);
        await command.ExecuteNonQueryAsync(cancellationToken);

        _logger.LogInformation("Checking for pending database migrations.");
        await database.MigrateAsync(cancellationToken);
        _logger.LogInformation("Database migration check completed.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task OpenConnectionAsync(
        DbConnection connection,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await connection.OpenAsync(cancellationToken);
                return;
            }
            catch (NpgsqlException exception) when (
                exception.IsTransient && attempt < _options.MaxConnectionAttempts &&
                !cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(
                    "Transient PostgreSQL connection failure on attempt {Attempt} of {MaxAttempts}. Retrying in {RetryDelay}.",
                    attempt, _options.MaxConnectionAttempts, _options.ConnectionRetryDelay);
                await Task.Delay(_options.ConnectionRetryDelay, cancellationToken);
            }
        }
    }
}
