using Dapper;
using KhataDiary.Applications.Auth;
using KhataDiary.Domains.Entities;
using KhataDiary.Factories;
using Microsoft.Data.Sqlite;

namespace KhataDiary.Infrastructure.Persistence.Repositories;

public sealed class UserRepository(
    IDbConnectionFactory connectionFactory) : IUserRepository
{
    public async Task<List<User>> GetAllByCompanyAsync(
        string companyId,
        bool includeInactive = false,
        CancellationToken ct = default)
    {
        var sql = includeInactive
            ? """
              SELECT
                  u.id AS Id,
                  u.username AS Username,
                  u.email AS Email,
                  u.company_id AS CompanyId,
                  c.company_code AS CompanyCode,
                  u.password_hash AS PasswordHash,
                  u.is_active AS IsActive,
                  u.must_change_password AS MustChangePassword,
                  u.authz_version AS AuthzVersion,
                  u.created_at AS CreatedAt,
                  u.updated_at AS UpdatedAt,
                  u.deleted_at AS DeletedAt
              FROM users u
              JOIN companies c ON c.id = u.company_id
              WHERE u.company_id = @CompanyId
                AND u.deleted_at IS NULL
              ORDER BY u.username;
              """
            : """
              SELECT
                  u.id AS Id,
                  u.username AS Username,
                  u.email AS Email,
                  u.company_id AS CompanyId,
                  c.company_code AS CompanyCode,
                  u.password_hash AS PasswordHash,
                  u.is_active AS IsActive,
                  u.must_change_password AS MustChangePassword,
                  u.authz_version AS AuthzVersion,
                  u.created_at AS CreatedAt,
                  u.updated_at AS UpdatedAt,
                  u.deleted_at AS DeletedAt
              FROM users u
              JOIN companies c ON c.id = u.company_id
              WHERE u.company_id = @CompanyId
                AND u.is_active = 1
                AND u.deleted_at IS NULL
              ORDER BY u.username;
              """;

        await using var conn = await connectionFactory.OpenAsync(ct);

        var rows = await conn.QueryAsync<User>(
            new CommandDefinition(sql, new { CompanyId = companyId }, cancellationToken: ct));

        return rows.ToList();
    }

    public async Task<User?> GetByIdAsync(
        string companyId,
        long id,
        bool includeDeleted = false,
        CancellationToken ct = default)
    {
        var sql = includeDeleted
            ? """
              SELECT
                  u.id AS Id,
                  u.username AS Username,
                  u.email AS Email,
                  u.company_id AS CompanyId,
                  c.company_code AS CompanyCode,
                  u.password_hash AS PasswordHash,
                  u.is_active AS IsActive,
                  u.must_change_password AS MustChangePassword,
                  u.authz_version AS AuthzVersion,
                  u.created_at AS CreatedAt,
                  u.updated_at AS UpdatedAt,
                  u.deleted_at AS DeletedAt
              FROM users u
              JOIN companies c ON c.id = u.company_id
              WHERE u.company_id = @CompanyId
                AND u.id = @Id;
              """
            : """
              SELECT
                  u.id AS Id,
                  u.username AS Username,
                  u.email AS Email,
                  u.company_id AS CompanyId,
                  c.company_code AS CompanyCode,
                  u.password_hash AS PasswordHash,
                  u.is_active AS IsActive,
                  u.must_change_password AS MustChangePassword,
                  u.authz_version AS AuthzVersion,
                  u.created_at AS CreatedAt,
                  u.updated_at AS UpdatedAt,
                  u.deleted_at AS DeletedAt
              FROM users u
              JOIN companies c ON c.id = u.company_id
              WHERE u.company_id = @CompanyId
                AND u.id = @Id
                AND u.deleted_at IS NULL;
              """;

        await using var conn = await connectionFactory.OpenAsync(ct);

        return await conn.QuerySingleOrDefaultAsync<User>(
            new CommandDefinition(sql, new { CompanyId = companyId, Id = id }, cancellationToken: ct));
    }

    public async Task<long> CreateAsync(
        User user,
        long[] roleIds,
        CancellationToken ct = default)
    {
        const string insertSql = """
            INSERT INTO users (
                username,
                email,
                company_id,
                password_hash,
                is_active,
                must_change_password,
                authz_version,
                created_at,
                updated_at
            )
            VALUES (
                @Username,
                @Email,
                @CompanyId,
                @PasswordHash,
                @IsActive,
                @MustChangePassword,
                1,
                @Now,
                @Now
            );
            SELECT last_insert_rowid();
            """;

        await using var conn = await connectionFactory.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct);

        try
        {
            var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            var distinctRoleIds = roleIds.Distinct().ToArray();

            if (distinctRoleIds.Length > 0)
                await EnsureRolesBelongToCompanyAsync(conn, tx, user.CompanyId, distinctRoleIds, ct);

            var userId = await conn.ExecuteScalarAsync<long>(
                new CommandDefinition(
                    insertSql,
                    new
                    {
                        user.Username,
                        user.Email,
                        user.CompanyId,
                        user.PasswordHash,
                        IsActive = user.IsActive ? 1 : 0,
                        MustChangePassword = user.MustChangePassword ? 1 : 0,
                        Now = now
                    },
                    tx,
                    cancellationToken: ct));

            if (distinctRoleIds.Length > 0)
            {
                await conn.ExecuteAsync(
                    new CommandDefinition(
                        """
                        INSERT OR IGNORE INTO user_roles (user_id, role_id, assigned_at)
                        VALUES (@UserId, @RoleId, @Now);
                        """,
                        distinctRoleIds.Select(roleId => new { UserId = userId, RoleId = roleId, Now = now }),
                        tx,
                        cancellationToken: ct));
            }

            await tx.CommitAsync(ct);
            return userId;
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task UpdateAsync(
        User user,
        bool revokeAuthz,
        CancellationToken ct = default)
    {
        const string sql = """
            UPDATE users
            SET
                username = @Username,
                email = @Email,
                password_hash = @PasswordHash,
                is_active = @IsActive,
                must_change_password = @MustChangePassword,
                authz_version = CASE WHEN @RevokeAuthz = 1 THEN authz_version + 1 ELSE authz_version END,
                updated_at = @Now
            WHERE company_id = @CompanyId
              AND id = @Id
              AND deleted_at IS NULL;
            """;

        await using var conn = await connectionFactory.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct);

        try
        {
            var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

            var affected = await conn.ExecuteAsync(
                new CommandDefinition(
                    sql,
                    new
                    {
                        user.Id,
                        user.CompanyId,
                        user.Username,
                        user.Email,
                        user.PasswordHash,
                        IsActive = user.IsActive ? 1 : 0,
                        MustChangePassword = user.MustChangePassword ? 1 : 0,
                        RevokeAuthz = revokeAuthz ? 1 : 0,
                        Now = now
                    },
                    tx,
                    cancellationToken: ct));

            if (affected == 0)
                throw new KeyNotFoundException("User not found.");

            if (!user.IsActive)
            {
                await conn.ExecuteAsync(
                    new CommandDefinition(
                        "DELETE FROM user_sessions WHERE user_id = @UserId;",
                        new { UserId = user.Id },
                        tx,
                        cancellationToken: ct));
            }

            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task SoftDeleteAsync(
        string companyId,
        long id,
        CancellationToken ct = default)
    {
        const string deleteUserSql = """
            UPDATE users
            SET
                is_active = 0,
                deleted_at = @Now,
                updated_at = @Now,
                authz_version = authz_version + 1
            WHERE company_id = @CompanyId
              AND id = @Id
              AND deleted_at IS NULL;
            """;

        await using var conn = await connectionFactory.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct);

        try
        {
            var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

            var affected = await conn.ExecuteAsync(
                new CommandDefinition(
                    deleteUserSql,
                    new { CompanyId = companyId, Id = id, Now = now },
                    tx,
                    cancellationToken: ct));

            if (affected == 0)
                throw new KeyNotFoundException("User not found.");

            await conn.ExecuteAsync(
                new CommandDefinition(
                    "DELETE FROM user_sessions WHERE user_id = @UserId;",
                    new { UserId = id },
                    tx,
                    cancellationToken: ct));

            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<List<Role>> GetUserRolesAsync(
        string companyId,
        long userId,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT
                r.id AS Id,
                r.name AS Name,
                r.description AS Description,
                r.company_id AS CompanyId,
                c.company_code AS CompanyCode,
                r.is_system AS IsSystem,
                r.is_active AS IsActive,
                r.created_at AS CreatedAt,
                r.updated_at AS UpdatedAt,
                r.deleted_at AS DeletedAt
            FROM user_roles ur
            JOIN users u ON u.id = ur.user_id
            JOIN roles r ON r.id = ur.role_id
            JOIN companies c ON c.id = r.company_id
            WHERE u.company_id = @CompanyId
              AND ur.user_id = @UserId
              AND r.company_id = @CompanyId
              AND r.is_active = 1
              AND r.deleted_at IS NULL
            ORDER BY r.name;
            """;

        await using var conn = await connectionFactory.OpenAsync(ct);

        var rows = await conn.QueryAsync<Role>(
            new CommandDefinition(sql, new { CompanyId = companyId, UserId = userId }, cancellationToken: ct));

        return rows.ToList();
    }

    public async Task<Dictionary<long, string[]>> GetRoleNamesMapByUserIdsAsync(
        string companyId,
        long[] userIds,
        CancellationToken ct = default)
    {
        if (userIds.Length == 0)
            return [];

        const string sql = """
            SELECT
                ur.user_id AS UserId,
                r.name AS RoleName
            FROM user_roles ur
            JOIN roles r ON r.id = ur.role_id
            WHERE ur.user_id IN @UserIds
              AND r.company_id = @CompanyId
              AND r.is_active = 1
              AND r.deleted_at IS NULL
            ORDER BY r.name;
            """;

        await using var conn = await connectionFactory.OpenAsync(ct);

        var rows = await conn.QueryAsync<UserRoleNameRow>(
            new CommandDefinition(sql, new { CompanyId = companyId, UserIds = userIds }, cancellationToken: ct));

        return rows
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.RoleName).ToArray());
    }

    public async Task<string[]> GetUserPermissionsAsync(
        string companyId,
        long userId,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT DISTINCT p.code
            FROM user_roles ur
            JOIN users u ON u.id = ur.user_id
            JOIN roles r ON r.id = ur.role_id
            JOIN role_permissions rp ON rp.role_id = r.id
            JOIN permissions p ON p.id = rp.permission_id
            WHERE u.company_id = @CompanyId
              AND ur.user_id = @UserId
              AND r.company_id = @CompanyId
              AND r.is_active = 1
              AND r.deleted_at IS NULL
              AND p.is_active = 1
              AND p.deleted_at IS NULL
            ORDER BY p.code;
            """;

        await using var conn = await connectionFactory.OpenAsync(ct);

        var rows = await conn.QueryAsync<string>(
            new CommandDefinition(sql, new { CompanyId = companyId, UserId = userId }, cancellationToken: ct));

        return rows.ToArray();
    }

    public async Task ReplaceUserRolesAsync(
        string companyId,
        long userId,
        long[] roleIds,
        CancellationToken ct = default)
    {
        await using var conn = await connectionFactory.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct);

        try
        {
            await EnsureUserBelongsToCompanyAsync(conn, tx, companyId, userId, ct);

            var distinctRoleIds = roleIds.Distinct().ToArray();

            if (distinctRoleIds.Length > 0)
                await EnsureRolesBelongToCompanyAsync(conn, tx, companyId, distinctRoleIds, ct);

            await conn.ExecuteAsync(
                new CommandDefinition(
                    "DELETE FROM user_roles WHERE user_id = @UserId;",
                    new { UserId = userId },
                    tx,
                    cancellationToken: ct));

            var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

            if (distinctRoleIds.Length > 0)
            {
                await conn.ExecuteAsync(
                    new CommandDefinition(
                        """
                        INSERT INTO user_roles (user_id, role_id, assigned_at)
                        VALUES (@UserId, @RoleId, @Now);
                        """,
                        distinctRoleIds.Select(roleId => new { UserId = userId, RoleId = roleId, Now = now }),
                        tx,
                        cancellationToken: ct));
            }

            await BumpUserAuthzVersionAsync(conn, tx, companyId, userId, now, ct);

            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task AssignRoleAsync(
        string companyId,
        long userId,
        long roleId,
        CancellationToken ct = default)
    {
        await using var conn = await connectionFactory.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct);

        try
        {
            await EnsureUserBelongsToCompanyAsync(conn, tx, companyId, userId, ct);
            await EnsureRolesBelongToCompanyAsync(conn, tx, companyId, [roleId], ct);

            var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

            await conn.ExecuteAsync(
                new CommandDefinition(
                    """
                    INSERT OR IGNORE INTO user_roles (user_id, role_id, assigned_at)
                    VALUES (@UserId, @RoleId, @Now);
                    """,
                    new { UserId = userId, RoleId = roleId, Now = now },
                    tx,
                    cancellationToken: ct));

            await BumpUserAuthzVersionAsync(conn, tx, companyId, userId, now, ct);

            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task RemoveRoleAsync(
        string companyId,
        long userId,
        long roleId,
        CancellationToken ct = default)
    {
        await using var conn = await connectionFactory.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct);

        try
        {
            await EnsureUserBelongsToCompanyAsync(conn, tx, companyId, userId, ct);

            await conn.ExecuteAsync(
                new CommandDefinition(
                    """
                    DELETE FROM user_roles
                    WHERE user_id = @UserId
                      AND role_id = @RoleId;
                    """,
                    new { UserId = userId, RoleId = roleId },
                    tx,
                    cancellationToken: ct));

            var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            await BumpUserAuthzVersionAsync(conn, tx, companyId, userId, now, ct);

            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    private static async Task EnsureUserBelongsToCompanyAsync(
        SqliteConnection conn,
        SqliteTransaction tx,
        string companyId,
        long userId,
        CancellationToken ct)
    {
        var exists = await conn.ExecuteScalarAsync<bool>(
            new CommandDefinition(
                """
                SELECT EXISTS(
                    SELECT 1 FROM users
                    WHERE company_id = @CompanyId
                      AND id = @UserId
                      AND deleted_at IS NULL
                );
                """,
                new { CompanyId = companyId, UserId = userId },
                tx,
                cancellationToken: ct));

        if (!exists)
            throw new KeyNotFoundException("User not found.");
    }

    private static async Task EnsureRolesBelongToCompanyAsync(
        SqliteConnection conn,
        SqliteTransaction tx,
        string companyId,
        long[] roleIds,
        CancellationToken ct)
    {
        var validCount = await conn.ExecuteScalarAsync<int>(
            new CommandDefinition(
                """
                SELECT COUNT(1)
                FROM roles
                WHERE company_id = @CompanyId
                  AND id IN @RoleIds
                  AND is_active = 1
                  AND deleted_at IS NULL;
                """,
                new { CompanyId = companyId, RoleIds = roleIds },
                tx,
                cancellationToken: ct));

        if (validCount != roleIds.Length)
            throw new ArgumentException("One or more roles are invalid, inactive, or do not belong to this company.");
    }

    private static async Task BumpUserAuthzVersionAsync(
        SqliteConnection conn,
        SqliteTransaction tx,
        string companyId,
        long userId,
        string now,
        CancellationToken ct)
    {
        await conn.ExecuteAsync(
            new CommandDefinition(
                """
                UPDATE users
                SET authz_version = authz_version + 1,
                    updated_at = @Now
                WHERE company_id = @CompanyId
                  AND id = @UserId;
                """,
                new { CompanyId = companyId, UserId = userId, Now = now },
                tx,
                cancellationToken: ct));
    }

    private sealed class UserRoleNameRow
    {
        public long UserId { get; set; }
        public string RoleName { get; set; } = "";
    }
}
