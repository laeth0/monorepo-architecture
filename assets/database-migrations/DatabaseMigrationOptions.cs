namespace Infrastructure.Options;

internal sealed class DatabaseMigrationOptions
{
    internal const string SectionName = "DatabaseMigrations";

    public bool Enabled { get; set; }
    internal string? ConnectionString { get; set; }
    public int MaxConnectionAttempts { get; set; } = 5;
    public TimeSpan ConnectionRetryDelay { get; set; } = TimeSpan.FromSeconds(2);
}
