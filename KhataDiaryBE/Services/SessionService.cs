using Dapper;
using KhataDiary.Domains.Dtos;
using KhataDiary.Factories;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;
using System.Text;

namespace KhataDiary.Services;

public sealed class SessionService(
    IDbConnectionFactory connectionFactory,
    IMemoryCache cache)
{
    private const int SessionDays = 7;

    private static string HashToken(string token)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));

        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string CacheKey(long userId, int version) => $"permissions:{userId}:{version}";

    public async Task<(string Token, LoginResponse Response)?> LoginAsync(
        string companyCode,
        string username,
        string password)
    {
        await using var connection = await connectionFactory.OpenAsync();

        const string loginSql = """
            SELECT
                u.id AS UserId,
                u.username AS Username,
                u.company_id AS CompanyId,
                c.company_code AS CompanyCode,
                u.password_hash AS PasswordHash,
                u.authz_version AS AuthzVersion
            FROM users u
            JOIN companies c ON c.id = u.company_id
            WHERE c.company_code = @CompanyCode
              AND c.is_active = 1
              AND u.username = @Username
              AND u.is_active = 1
              AND u.deleted_at IS NULL;
            """;

        var user = await connection.QuerySingleOrDefaultAsync<UserRow>(
            loginSql,
            new { CompanyCode = companyCode.Trim(), Username = username.Trim() });

        if (user is null || !VerifyPassword(password, user.PasswordHash))
            return null;

        var roles = (await connection.QueryAsync<string>(
            """
            SELECT r.name
            FROM user_roles ur
            JOIN roles r ON r.id = ur.role_id
            WHERE ur.user_id = @UserId
              AND r.company_id = @CompanyId
              AND r.is_active = 1
              AND r.deleted_at IS NULL
            ORDER BY r.name;
            """,
            new { user.UserId, user.CompanyId })).ToArray();

        var permissions = (await connection.QueryAsync<string>(
            """
            SELECT DISTINCT p.code
            FROM user_roles ur
            JOIN roles r ON r.id = ur.role_id
            JOIN role_permissions rp ON rp.role_id = ur.role_id
            JOIN permissions p ON p.id = rp.permission_id
            WHERE ur.user_id = @UserId
              AND r.company_id = @CompanyId
              AND r.is_active = 1
              AND r.deleted_at IS NULL
              AND p.is_active = 1
              AND p.deleted_at IS NULL
            ORDER BY p.code;
            """,
            new { user.UserId, user.CompanyId })).ToArray();

        var expiresAt = DateTime.UtcNow.AddDays(SessionDays);

        var token = WebEncoders.Base64UrlEncode(
            RandomNumberGenerator.GetBytes(32));

        var tokenHash = HashToken(token);

        await using var transaction =
            await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(
            """
            INSERT INTO user_sessions (
                user_id,
                token_hash,
                authz_version,
                expires_at
            )
            VALUES (
                @UserId,
                @TokenHash,
                @AuthzVersion,
                @ExpiresAt
            );
            """,
            new
            {
                user.UserId,
                TokenHash = tokenHash,
                user.AuthzVersion,
                ExpiresAt = expiresAt.ToString("yyyy-MM-dd HH:mm:ss")
            },
            transaction);

        await transaction.CommitAsync();

        var response = new LoginResponse(
            user.UserId,
            user.Username,
            user.CompanyCode,
            roles,
            permissions,
            expiresAt
        );

        return (token, response);
    }

    public async Task<CurrentUser?> ValidateAsync(string token)
    {
        var tokenHash = HashToken(token);

        await using var connection = await connectionFactory.OpenAsync();

        const string sql = """
            SELECT
                s.user_id AS UserId,
                u.username AS Username,
                u.company_id AS CompanyId,
                c.company_code AS CompanyCode,
                u.authz_version AS AuthzVersion
            FROM user_sessions s
            JOIN users u ON u.id = s.user_id
            JOIN companies c ON c.id = u.company_id
            WHERE s.token_hash = @TokenHash
              AND s.expires_at > @Now
              AND u.is_active = 1
              AND u.deleted_at IS NULL
              AND c.is_active = 1
              AND s.authz_version = u.authz_version;
            """;

        var user = await connection.QuerySingleOrDefaultAsync<UserRow>(
            sql,
            new
            {
                TokenHash = tokenHash,
                Now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
            });

        if (user is null)
            return null;

        var key = CacheKey(user.UserId, user.AuthzVersion);

        var permissions = await cache.GetOrCreateAsync(
            key,
            async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow =
                    TimeSpan.FromMinutes(10);

                var result = await connection.QueryAsync<string>(
                    """
                    SELECT DISTINCT p.code
                    FROM user_roles ur
                    JOIN roles r ON r.id = ur.role_id
                    JOIN role_permissions rp ON rp.role_id = ur.role_id
                    JOIN permissions p ON p.id = rp.permission_id
                    WHERE ur.user_id = @UserId
                      AND r.company_id = @CompanyId
                      AND r.is_active = 1
                      AND r.deleted_at IS NULL
                      AND p.is_active = 1
                      AND p.deleted_at IS NULL
                    ORDER BY p.code;
                    """,
                    new { user.UserId, user.CompanyId });

                return result.ToArray();
            });

        var roles = await connection.QueryAsync<string>(
            """
            SELECT r.name
            FROM user_roles ur
            JOIN roles r ON r.id = ur.role_id
            WHERE ur.user_id = @UserId
              AND r.company_id = @CompanyId
              AND r.is_active = 1
              AND r.deleted_at IS NULL
            ORDER BY r.name;
            """,
            new { user.UserId, user.CompanyId });

        return new CurrentUser(
            user.UserId,
            user.Username,
            user.CompanyCode,
            user.AuthzVersion,
            roles.ToArray(),
            permissions ?? []
        );
    }

    public async Task LogoutAsync(string token)
    {
        var tokenHash = HashToken(token);

        await using var connection = await connectionFactory.OpenAsync();

        await connection.ExecuteAsync(
            """
            DELETE FROM user_sessions
            WHERE token_hash = @TokenHash;
            """,
            new { TokenHash = tokenHash });
    }

    public async Task<bool> HasAnyCompanyAsync(CancellationToken ct = default)
    {
        await using var connection = await connectionFactory.OpenAsync(ct);

        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(
                "SELECT EXISTS(SELECT 1 FROM companies);",
                cancellationToken: ct));
    }

    private static bool VerifyPassword(
        string password,
        string passwordHash)
    {
        var result = new PasswordHasher<object>()
            .VerifyHashedPassword(
                new object(),
                passwordHash,
                password);

        return result != PasswordVerificationResult.Failed;
    }

    private sealed class UserRow
    {
        public long UserId { get; set; }
        public string Username { get; set; } = "";
        public string CompanyId { get; set; } = "";
        public string CompanyCode { get; set; } = "";
        public int AuthzVersion { get; set; }
        public string PasswordHash { get; set; } = "";
    }
}
