using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace IntegrationTests.Support;

/// <summary>
/// Runs one PostgreSQL container for the whole test run. The real EF Core migrations build a template database once,
/// and every test class receives its own database cloned from it.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    // Keep this image in line with the PostgreSQL major version in compose.yaml.
    private const string PostgresImage = "postgres:17";
    private const string TemplateDatabaseName = "app_template";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(PostgresImage).Build();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        await ExecuteAdministrationCommandAsync($"CREATE DATABASE \"{TemplateDatabaseName}\"");

        await using (var factory = new TestApplicationFactory(ConnectionStringFor(TemplateDatabaseName)))
        {
            using var scope = factory.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        }

        // A database can only serve as a template while nothing is connected to it, so close the application's
        // connections, forbid new ones, and end any that are still shutting down.
        NpgsqlConnection.ClearAllPools();
        await ExecuteAdministrationCommandAsync(
            $"ALTER DATABASE \"{TemplateDatabaseName}\" WITH IS_TEMPLATE true ALLOW_CONNECTIONS false");
        await ExecuteAdministrationCommandAsync(
            $"SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = '{TemplateDatabaseName}'");
    }

    public async Task<string> CreateDatabaseAsync()
    {
        var name = $"test_{Guid.NewGuid():N}";
        await ExecuteAdministrationCommandAsync($"CREATE DATABASE \"{name}\" TEMPLATE \"{TemplateDatabaseName}\"");
        return ConnectionStringFor(name);
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    private string ConnectionStringFor(string database) =>
        new NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = database }.ConnectionString;

    private async Task ExecuteAdministrationCommandAsync(string commandText)
    {
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(commandText, connection);
        await command.ExecuteNonQueryAsync();
    }
}
