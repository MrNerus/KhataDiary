using Dapper;
using KhataDiary.Applications.Auth;
using KhataDiary.Domains.Entities;
using KhataDiary.Factories;
using Microsoft.Data.Sqlite;

namespace KhataDiary.Infrastructure.Persistence.Repositories;

public sealed class RoleRepository(
    IDbConnectionFactory connectionFactory) : IRoleRepository
{
    public async Task<List<Role>> GetAllByCompanyAsync(
        string companyId,
        bool includeInactive = false,
        CancellationToken ct = default)
    {
        var sql = includeInactive
            ? """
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
              FROM roles r
              JOIN companies c ON c.id = r.company_id
              WHERE r.company_id = @CompanyId
                AND r.deleted_at IS NULL
              ORDER BY r.name;
              """
            : """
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
              FROM roles r
              JOIN companies c ON c.id = r.company_id
              WHERE r.company_id = @CompanyId
                AND r.is_active = 1
                AND r.deleted_at IS NULL
              ORDER BY r.name;
              """;

        await using var conn = await connectionFactory.OpenAsync(ct);

        var rows = await conn.QueryAsync<Role>(
            new CommandDefinition(sql, new { CompanyId = companyId }, cancellationToken: ct));

        return rows.ToList();
    }

    public async Task<Role?> GetByIdAsync(
        string companyId,
        long id,
        bool includeDeleted = false,
        CancellationToken ct = default)
    {
        var sql = includeDeleted
            ? """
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
              FROM roles r
              JOIN companies c ON c.id = r.company_id
              WHERE r.company_id = @CompanyId
                AND r.id = @Id;
              """
            : """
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
              FROM roles r
              JOIN companies c ON c.id = r.company_id
              WHERE r.company_id = @CompanyId
                AND r.id = @Id
                AND r.deleted_at IS NULL;
              """;

        await using var conn = await connectionFactory.OpenAsync(ct);

        return await conn.QuerySingleOrDefaultAsync<Role>(
            new CommandDefinition(sql, new { CompanyId = companyId, Id = id }, cancellationToken: ct));
    }

    public async Task<long> CreateAsync(
        Role role,
        long[] permissionIds,
        CancellationToken ct = default)
    {
        const string insertSql = """
            INSERT INTO roles (
                name,
                description,
                company_id,
                is_system,
                is_active,
                created_at,
                updated_at
            )
            VALUES (
                @Name,
                @Description,
                @CompanyId,
                @IsSystem,
                @IsActive,
                @Now,
                @Now
            );
            SELECT last_insert_rowid();
            """;

        await using var conn = await connectionFactory.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct);

        try
        {
            var distinctPermissionIds = permissionIds.Distinct().ToArray();

            if (distinctPermissionIds.Length > 0)
                await EnsurePermissionsExistAsync(conn, tx, distinctPermissionIds, ct);

            var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

            var roleId = await conn.ExecuteScalarAsync<long>(
                new CommandDefinition(
                    insertSql,
                    new
                    {
                        role.Name,
                        role.Description,
                        role.CompanyId,
                        IsSystem = role.IsSystem ? 1 : 0,
                        IsActive = role.IsActive ? 1 : 0,
                        Now = now
                    },
                    tx,
                    cancellationToken: ct));

            if (distinctPermissionIds.Length > 0)
            {
                await conn.ExecuteAsync(
                    new CommandDefinition(
                        """
                        INSERT OR IGNORE INTO role_permissions (role_id, permission_id)
                        VALUES (@RoleId, @PermissionId);
                        """,
                        distinctPermissionIds.Select(pid => new { RoleId = roleId, PermissionId = pid }),
                        tx,
                        cancellationToken: ct));
            }

            await tx.CommitAsync(ct);
            return roleId;
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task UpdateAsync(
        Role role,
        bool bumpAuthzVersion,
        CancellationToken ct = default)
    {
        const string sql = """
            UPDATE roles
            SET
                name = @Name,
                description = @Description,
                is_active = @IsActive,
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
                        role.Id,
                        role.CompanyId,
                        role.Name,
                        role.Description,
                        IsActive = role.IsActive ? 1 : 0,
                        Now = now
                    },
                    tx,
                    cancellationToken: ct));

            if (affected == 0)
                throw new KeyNotFoundException("Role not found.");

            if (bumpAuthzVersion)
                await BumpUsersAuthzVersionForRoleAsync(conn, tx, role.CompanyId, role.Id, now, ct);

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
        const string sql = """
            UPDATE roles
            SET
                is_active = 0,
                deleted_at = @Now,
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
                    new { CompanyId = companyId, Id = id, Now = now },
                    tx,
                    cancellationToken: ct));

            if (affected == 0)
                throw new KeyNotFoundException("Role not found.");

            await BumpUsersAuthzVersionForRoleAsync(conn, tx, companyId, id, now, ct);

            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<List<Permission>> GetRolePermissionsAsync(
        string companyId,
        long roleId,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT
                p.id AS Id,
                p.code AS Code,
                p.name AS Name,
                p.description AS Description,
                p.is_active AS IsActive,
                p.created_at AS CreatedAt,
                p.updated_at AS UpdatedAt,
                p.deleted_at AS DeletedAt
            FROM role_permissions rp
            JOIN roles r ON r.id = rp.role_id
            JOIN permissions p ON p.id = rp.permission_id
            WHERE r.company_id = @CompanyId
              AND rp.role_id = @RoleId
              AND r.deleted_at IS NULL
              AND p.is_active = 1
              AND p.deleted_at IS NULL
            ORDER BY p.code;
            """;

        await using var conn = await connectionFactory.OpenAsync(ct);

        var rows = await conn.QueryAsync<Permission>(
            new CommandDefinition(sql, new { CompanyId = companyId, RoleId = roleId }, cancellationToken: ct));

        return rows.ToList();
    }

    public async Task ReplaceRolePermissionsAsync(
        string companyId,
        long roleId,
        long[] permissionIds,
        CancellationToken ct = default)
    {
        await using var conn = await connectionFactory.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct);

        try
        {
            await EnsureRoleBelongsToCompanyAsync(conn, tx, companyId, roleId, ct);

            var distinctPermissionIds = permissionIds.Distinct().ToArray();

            if (distinctPermissionIds.Length > 0)
                await EnsurePermissionsExistAsync(conn, tx, distinctPermissionIds, ct);

            await conn.ExecuteAsync(
                new CommandDefinition(
                    "DELETE FROM role_permissions WHERE role_id = @RoleId;",
                    new { RoleId = roleId },
                    tx,
                    cancellationToken: ct));

            if (distinctPermissionIds.Length > 0)
            {
                await conn.ExecuteAsync(
                    new CommandDefinition(
                        """
                        INSERT INTO role_permissions (role_id, permission_id)
                        VALUES (@RoleId, @PermissionId);
                        """,
                        distinctPermissionIds.Select(pid => new { RoleId = roleId, PermissionId = pid }),
                        tx,
                        cancellationToken: ct));
            }

            var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            await BumpUsersAuthzVersionForRoleAsync(conn, tx, companyId, roleId, now, ct);

            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task AssignPermissionAsync(
        string companyId,
        long roleId,
        long permissionId,
        CancellationToken ct = default)
    {
        await using var conn = await connectionFactory.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct);

        try
        {
            await EnsureRoleBelongsToCompanyAsync(conn, tx, companyId, roleId, ct);
            await EnsurePermissionsExistAsync(conn, tx, [permissionId], ct);

            await conn.ExecuteAsync(
                new CommandDefinition(
                    """
                    INSERT OR IGNORE INTO role_permissions (role_id, permission_id)
                    VALUES (@RoleId, @PermissionId);
                    """,
                    new { RoleId = roleId, PermissionId = permissionId },
                    tx,
                    cancellationToken: ct));

            var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            await BumpUsersAuthzVersionForRoleAsync(conn, tx, companyId, roleId, now, ct);

            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task RemovePermissionAsync(
        string companyId,
        long roleId,
        long permissionId,
        CancellationToken ct = default)
    {
        await using var conn = await connectionFactory.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct);

        try
        {
            await EnsureRoleBelongsToCompanyAsync(conn, tx, companyId, roleId, ct);

            await conn.ExecuteAsync(
                new CommandDefinition(
                    """
                    DELETE FROM role_permissions
                    WHERE role_id = @RoleId
                      AND permission_id = @PermissionId;
                    """,
                    new { RoleId = roleId, PermissionId = permissionId },
                    tx,
                    cancellationToken: ct));

            var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            await BumpUsersAuthzVersionForRoleAsync(conn, tx, companyId, roleId, now, ct);

            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task SetAllPermissionsAsync(
        string companyId,
        long roleId,
        CancellationToken ct = default)
    {
        await using var conn = await connectionFactory.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct);

        try
        {
            await EnsureRoleBelongsToCompanyAsync(conn, tx, companyId, roleId, ct);

            await conn.ExecuteAsync(
                new CommandDefinition(
                    """
                    INSERT OR IGNORE INTO role_permissions (role_id, permission_id)
                    SELECT @RoleId, p.id
                    FROM permissions p
                    WHERE p.is_active = 1
                      AND p.deleted_at IS NULL;
                    """,
                    new { RoleId = roleId },
                    tx,
                    cancellationToken: ct));

            var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            await BumpUsersAuthzVersionForRoleAsync(conn, tx, companyId, roleId, now, ct);

            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task RemoveAllPermissionsAsync(
        string companyId,
        long roleId,
        CancellationToken ct = default)
    {
        await using var conn = await connectionFactory.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct);

        try
        {
            await EnsureRoleBelongsToCompanyAsync(conn, tx, companyId, roleId, ct);

            await conn.ExecuteAsync(
                new CommandDefinition(
                    "DELETE FROM role_permissions WHERE role_id = @RoleId;",
                    new { RoleId = roleId },
                    tx,
                    cancellationToken: ct));

            var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            await BumpUsersAuthzVersionForRoleAsync(conn, tx, companyId, roleId, now, ct);

            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<List<Permission>> GetAllPermissionsAsync(
        bool includeInactive = false,
        CancellationToken ct = default)
    {
        var sql = includeInactive
            ? """
              SELECT
                  id AS Id,
                  code AS Code,
                  name AS Name,
                  description AS Description,
                  is_active AS IsActive,
                  created_at AS CreatedAt,
                  updated_at AS UpdatedAt,
                  deleted_at AS DeletedAt
              FROM permissions
              WHERE deleted_at IS NULL
              ORDER BY code;
              """
            : """
              SELECT
                  id AS Id,
                  code AS Code,
                  name AS Name,
                  description AS Description,
                  is_active AS IsActive,
                  created_at AS CreatedAt,
                  updated_at AS UpdatedAt,
                  deleted_at AS DeletedAt
              FROM permissions
              WHERE is_active = 1
                AND deleted_at IS NULL
              ORDER BY code;
              """;

        await using var conn = await connectionFactory.OpenAsync(ct);

        var rows = await conn.QueryAsync<Permission>(
            new CommandDefinition(sql, cancellationToken: ct));

        return rows.ToList();
    }

    public async Task<Permission?> GetPermissionByIdAsync(
        long id,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT
                id AS Id,
                code AS Code,
                name AS Name,
                description AS Description,
                is_active AS IsActive,
                created_at AS CreatedAt,
                updated_at AS UpdatedAt,
                deleted_at AS DeletedAt
            FROM permissions
            WHERE id = @Id
              AND deleted_at IS NULL;
            """;

        await using var conn = await connectionFactory.OpenAsync(ct);

        return await conn.QuerySingleOrDefaultAsync<Permission>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: ct));
    }

    private static async Task EnsureRoleBelongsToCompanyAsync(
        SqliteConnection conn,
        SqliteTransaction tx,
        string companyId,
        long roleId,
        CancellationToken ct)
    {
        var exists = await conn.ExecuteScalarAsync<bool>(
            new CommandDefinition(
                """
                SELECT EXISTS(
                    SELECT 1 FROM roles
                    WHERE company_id = @CompanyId
                      AND id = @RoleId
                      AND deleted_at IS NULL
                );
                """,
                new { CompanyId = companyId, RoleId = roleId },
                tx,
                cancellationToken: ct));

        if (!exists)
            throw new KeyNotFoundException("Role not found.");
    }

    private static async Task EnsurePermissionsExistAsync(
        SqliteConnection conn,
        SqliteTransaction tx,
        long[] permissionIds,
        CancellationToken ct)
    {
        var validCount = await conn.ExecuteScalarAsync<int>(
            new CommandDefinition(
                """
                SELECT COUNT(1)
                FROM permissions
                WHERE id IN @PermissionIds
                  AND is_active = 1
                  AND deleted_at IS NULL;
                """,
                new { PermissionIds = permissionIds },
                tx,
                cancellationToken: ct));

        if (validCount != permissionIds.Length)
            throw new ArgumentException("One or more permissions are invalid or inactive.");
    }

    private static async Task BumpUsersAuthzVersionForRoleAsync(
        SqliteConnection conn,
        SqliteTransaction tx,
        string companyId,
        long roleId,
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
                  AND id IN (
                      SELECT user_id
                      FROM user_roles
                      WHERE role_id = @RoleId
                  );
                """,
                new { CompanyId = companyId, RoleId = roleId, Now = now },
                tx,
                cancellationToken: ct));
    }
}
