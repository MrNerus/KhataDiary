
using KhataDiary.Domains.Dtos;
using Microsoft.Data.Sqlite;

namespace KhataDiary.Middlewares;

public sealed class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(
        RequestDelegate next,
        ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (SqliteException ex)
        {
            _logger.LogWarning(ex, "SQLite database error");

            var (status, message) = ex.SqliteErrorCode switch
            {
                // SQLITE_CONSTRAINT
                19 when ex.SqliteExtendedErrorCode == 2067
                    => (409, "A record with this value already exists."),

                // SQLITE_CONSTRAINT_UNIQUE
                19 when ex.SqliteExtendedErrorCode == 1555
                    => (409, "A duplicate record was detected."),

                // SQLITE_CONSTRAINT_FOREIGNKEY
                19 when ex.SqliteExtendedErrorCode == 787
                    => (400, "Referenced record does not exist."),

                // SQLITE_CONSTRAINT_CHECK
                19 when ex.SqliteExtendedErrorCode == 275
                    => (400, "Invalid data provided."),

                // SQLITE_CONSTRAINT_NOTNULL
                19 when ex.SqliteExtendedErrorCode == 1299
                    => (400, "A required field is missing."),

                _ => (500, "A database error occurred.")
            };

            ctx.Response.StatusCode = status;

            await ctx.Response.WriteAsJsonAsync(
                ApiResult<object>.Fail(message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled application exception");

            ctx.Response.StatusCode = 500;

            await ctx.Response.WriteAsJsonAsync(
                ApiResult<object>.Fail("An unexpected error occurred."));
        }
    }
}
