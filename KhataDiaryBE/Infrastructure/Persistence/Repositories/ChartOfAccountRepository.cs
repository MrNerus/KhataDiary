using Dapper;
using KhataDiary.Applications.ChartOfAccounts;
using KhataDiary.Domains.Entities;
using KhataDiary.Domains.Enums;
using KhataDiary.Factories;
using Microsoft.Data.Sqlite;
using System.Text;

namespace KhataDiary.Infrastructure.Persistence.Repositories;

public sealed class ChartOfAccountRepository(
    IDbConnectionFactory connectionFactory) : IChartOfAccountRepository
{
    private const string BaseSelectColumns = """
        coa.id AS Id,
        coa.company_id AS CompanyId,
        c.company_code AS CompanyCode,
        coa.name AS Name,
        coa.code AS Code,
        coa.level_type AS LevelType,
        coa.description AS Description,
        coa.is_active AS IsActive,
        coa.is_system AS IsSystem,
        coa.default_opening_on AS DefaultOpeningOn,
        coa.parent_id AS ParentId,
        coa.path_by_id AS PathById,
        coa.path_by_name AS PathByName,
        coa.created_at AS CreatedAt,
        coa.updated_at AS UpdatedAt,
        coa.deleted_at AS DeletedAt
        """;

    public async Task<List<ChartOfAccount>> GetAllByCompanyAsync(
        string companyId,
        bool includeInactive = false,
        AccountLevelType? levelType = null,
        string? search = null,
        CancellationToken ct = default)
    {
        var sql = new StringBuilder(
            $"""
             SELECT
                 {BaseSelectColumns}
             FROM chart_of_accounts coa
             JOIN companies c ON c.id = coa.company_id
             WHERE coa.company_id = @CompanyId
               AND coa.deleted_at IS NULL
             """);

        var parameters = new DynamicParameters();
        parameters.Add("CompanyId", companyId);

        if (!includeInactive)
            sql.AppendLine("  AND coa.is_active = 1");

        if (levelType.HasValue)
        {
            sql.AppendLine("  AND coa.level_type = @LevelType");
            parameters.Add("LevelType", levelType.Value.ToString());
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            sql.AppendLine(
                "  AND (coa.name LIKE @Search OR coa.code LIKE @Search OR coa.path_by_name LIKE @Search)");
            parameters.Add("Search", $"%{search.Trim()}%");
        }

        sql.AppendLine("ORDER BY coa.path_by_name, coa.id;");

        await using var conn = await connectionFactory.OpenAsync(ct);

        var rows = await conn.QueryAsync<ChartOfAccount>(
            new CommandDefinition(sql.ToString(), parameters, cancellationToken: ct));

        return rows.ToList();
    }

    public async Task<ChartOfAccount?> GetByIdAsync(
        string companyId,
        int id,
        bool includeDeleted = false,
        CancellationToken ct = default)
    {
        var sql = includeDeleted
            ? $"""
               SELECT
                   {BaseSelectColumns}
               FROM chart_of_accounts coa
               JOIN companies c ON c.id = coa.company_id
               WHERE coa.company_id = @CompanyId
                 AND coa.id = @Id;
               """
            : $"""
               SELECT
                   {BaseSelectColumns}
               FROM chart_of_accounts coa
               JOIN companies c ON c.id = coa.company_id
               WHERE coa.company_id = @CompanyId
                 AND coa.id = @Id
                 AND coa.deleted_at IS NULL;
               """;

        await using var conn = await connectionFactory.OpenAsync(ct);

        return await conn.QuerySingleOrDefaultAsync<ChartOfAccount>(
            new CommandDefinition(sql, new { CompanyId = companyId, Id = id }, cancellationToken: ct));
    }

    public async Task<List<ChartOfAccount>> GetByParentIdAsync(
        string companyId,
        int parentId,
        bool includeInactive = false,
        CancellationToken ct = default)
    {
        var sql = includeInactive
            ? $"""
               SELECT
                   {BaseSelectColumns}
               FROM chart_of_accounts coa
               JOIN companies c ON c.id = coa.company_id
               WHERE coa.company_id = @CompanyId
                 AND coa.parent_id = @ParentId
                 AND coa.deleted_at IS NULL
               ORDER BY coa.name, coa.id;
               """
            : $"""
               SELECT
                   {BaseSelectColumns}
               FROM chart_of_accounts coa
               JOIN companies c ON c.id = coa.company_id
               WHERE coa.company_id = @CompanyId
                 AND coa.parent_id = @ParentId
                 AND coa.is_active = 1
                 AND coa.deleted_at IS NULL
               ORDER BY coa.name, coa.id;
               """;

        await using var conn = await connectionFactory.OpenAsync(ct);

        var rows = await conn.QueryAsync<ChartOfAccount>(
            new CommandDefinition(
                sql,
                new { CompanyId = companyId, ParentId = parentId },
                cancellationToken: ct));

        return rows.ToList();
    }

    public async Task<int> CreateAsync(
        ChartOfAccount account,
        ChartOfAccount parent,
        CancellationToken ct = default)
    {
        const string insertSql = """
            INSERT INTO chart_of_accounts (
                company_id,
                name,
                code,
                level_type,
                description,
                is_active,
                is_system,
                default_opening_on,
                parent_id,
                path_by_id,
                path_by_name,
                created_at,
                updated_at
            )
            VALUES (
                @CompanyId,
                @Name,
                @Code,
                @LevelType,
                @Description,
                @IsActive,
                @IsSystem,
                @DefaultOpeningOn,
                @ParentId,
                '',
                '',
                @Now,
                @Now
            );
            SELECT last_insert_rowid();
            """;

        const string updatePathSql = """
            UPDATE chart_of_accounts
            SET path_by_id = @PathById,
                path_by_name = @PathByName
            WHERE id = @Id;
            """;

        await using var conn = await connectionFactory.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct);

        try
        {
            var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

            var id = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition(
                    insertSql,
                    new
                    {
                        account.CompanyId,
                        account.Name,
                        account.Code,
                        LevelType = account.LevelType.ToString(),
                        account.Description,
                        IsActive = account.IsActive ? 1 : 0,
                        IsSystem = account.IsSystem ? 1 : 0,
                        DefaultOpeningOn = account.DefaultOpeningOn?.ToString(),
                        ParentId = parent.Id,
                        Now = now
                    },
                    tx,
                    cancellationToken: ct));

            var pathById = $"{parent.PathById}{ChartOfAccountConstants.PathSeparator}{id}";
            var pathByName = $"{parent.PathByName}{ChartOfAccountConstants.PathSeparator}{account.Name}";

            await conn.ExecuteAsync(
                new CommandDefinition(
                    updatePathSql,
                    new { Id = id, PathById = pathById, PathByName = pathByName },
                    tx,
                    cancellationToken: ct));

            await tx.CommitAsync(ct);
            return id;
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task UpdateAsync(
        ChartOfAccount account,
        string oldPathById,
        string oldPathByName,
        string newPathById,
        string newPathByName,
        CancellationToken ct = default)
    {
        const string updateSelfSql = """
            UPDATE chart_of_accounts
            SET
                name = @Name,
                code = @Code,
                description = @Description,
                is_active = @IsActive,
                default_opening_on = @DefaultOpeningOn,
                parent_id = @ParentId,
                path_by_id = @PathById,
                path_by_name = @PathByName,
                updated_at = @Now
            WHERE company_id = @CompanyId
              AND id = @Id
              AND deleted_at IS NULL;
            """;

        const string updateDescendantsSql = """
            UPDATE chart_of_accounts
            SET
                path_by_id = @NewPathById || substr(path_by_id, @OldIdPathPrefixLen),
                path_by_name = @NewPathByName || substr(path_by_name, @OldNamePathPrefixLen),
                updated_at = @Now
            WHERE company_id = @CompanyId
              AND substr(path_by_id, 1, @OldIdMatchLen) = @OldIdMatch;
            """;

        await using var conn = await connectionFactory.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct);

        try
        {
            var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

            var affected = await conn.ExecuteAsync(
                new CommandDefinition(
                    updateSelfSql,
                    new
                    {
                        account.Id,
                        account.CompanyId,
                        account.Name,
                        account.Code,
                        account.Description,
                        IsActive = account.IsActive ? 1 : 0,
                        DefaultOpeningOn = account.DefaultOpeningOn?.ToString(),
                        account.ParentId,
                        PathById = newPathById,
                        PathByName = newPathByName,
                        Now = now
                    },
                    tx,
                    cancellationToken: ct));

            if (affected == 0)
                throw new KeyNotFoundException("Account not found.");

            var pathChanged =
                !string.Equals(oldPathById, newPathById, StringComparison.Ordinal) ||
                !string.Equals(oldPathByName, newPathByName, StringComparison.Ordinal);

            if (pathChanged)
            {
                var oldIdMatch = $"{oldPathById}{ChartOfAccountConstants.PathSeparator}";

                await conn.ExecuteAsync(
                    new CommandDefinition(
                        updateDescendantsSql,
                        new
                        {
                            account.CompanyId,
                            NewPathById = newPathById,
                            NewPathByName = newPathByName,
                            OldIdPathPrefixLen = oldPathById.Length + 1,
                            OldNamePathPrefixLen = oldPathByName.Length + 1,
                            OldIdMatchLen = oldIdMatch.Length,
                            OldIdMatch = oldIdMatch,
                            Now = now
                        },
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

    public async Task<bool> HasActiveChildrenAsync(
        string companyId,
        int id,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT EXISTS(
                SELECT 1
                FROM chart_of_accounts
                WHERE company_id = @CompanyId
                  AND parent_id = @Id
                  AND is_active = 1
                  AND deleted_at IS NULL
            );
            """;

        await using var conn = await connectionFactory.OpenAsync(ct);

        return await conn.ExecuteScalarAsync<bool>(
            new CommandDefinition(
                sql,
                new { CompanyId = companyId, Id = id },
                cancellationToken: ct));
    }

    public async Task<bool> HasNonDeletedChildrenAsync(
        string companyId,
        int id,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT EXISTS(
                SELECT 1
                FROM chart_of_accounts
                WHERE company_id = @CompanyId
                  AND parent_id = @Id
                  AND deleted_at IS NULL
            );
            """;

        await using var conn = await connectionFactory.OpenAsync(ct);

        return await conn.ExecuteScalarAsync<bool>(
            new CommandDefinition(
                sql,
                new { CompanyId = companyId, Id = id },
                cancellationToken: ct));
    }

    public async Task SoftDeleteAsync(
        string companyId,
        int id,
        CancellationToken ct = default)
    {
        const string sql = """
            UPDATE chart_of_accounts
            SET
                is_active = 0,
                deleted_at = @Now,
                updated_at = @Now
            WHERE company_id = @CompanyId
              AND id = @Id
              AND deleted_at IS NULL;
            """;

        await using var conn = await connectionFactory.OpenAsync(ct);

        var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        var affected = await conn.ExecuteAsync(
            new CommandDefinition(
                sql,
                new { CompanyId = companyId, Id = id, Now = now },
                cancellationToken: ct));

        if (affected == 0)
            throw new KeyNotFoundException("Account not found.");
    }
}
