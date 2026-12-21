using Microsoft.Data.Sqlite;

namespace KhataDiary.Factories;

public interface IDbConnectionFactory
{
    Task<SqliteConnection> OpenAsync(
        CancellationToken ct = default);
}

public sealed class DbConnectionFactory : IDbConnectionFactory
{
    private readonly string _cs;

    public DbConnectionFactory(
        IConfiguration config,
        IWebHostEnvironment env)
    {
        var dbPath = Path.Combine(
            env.ContentRootPath,
            "Data",
            "khata.db");

        // Ensure database directory exists.
        Directory.CreateDirectory(
            Path.GetDirectoryName(dbPath)!);

        var builder = new SqliteConnectionStringBuilder(
            config.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "SQLite connection string is missing."))
        {
            DataSource = dbPath
        };

        _cs = builder.ToString();
    }

    public async Task<SqliteConnection> OpenAsync(
        CancellationToken ct = default)
    {
        var conn = new SqliteConnection(_cs);

        try
        {
            await conn.OpenAsync(ct);
            return conn;
        }
        catch
        {
            await conn.DisposeAsync();
            throw;
        }
    }
}