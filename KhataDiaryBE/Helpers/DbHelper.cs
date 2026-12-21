using Dapper;
using Microsoft.Data.Sqlite;

namespace KhataDiary.Helpers;


public static class Db
{
    public static async Task<T?> QuerySingleOrDefaultAsync<T>(
        this SqliteConnection c,
        string sql,
        object? p = null,
        SqliteTransaction? tx = null)
        => await c.QuerySingleOrDefaultAsync<T>(sql, p, tx);

    public static async Task<IEnumerable<T>> QueryAsync<T>(
        this SqliteConnection c,
        string sql,
        object? p = null,
        SqliteTransaction? tx = null)
        => await c.QueryAsync<T>(sql, p, tx);
}

