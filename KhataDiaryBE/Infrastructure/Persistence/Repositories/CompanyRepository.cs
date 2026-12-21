using Dapper;
using KhataDiary.Applications.Company;
using KhataDiary.Domains.Entities;
using KhataDiary.Factories;
using Microsoft.AspNetCore.Connections;

namespace KhataDiary.Infrastructure.Persistence.Repositories;

public class CompanyRepository(
    IDbConnectionFactory connectionFactory) : ICompanyRepository
{
    public async Task CreateAsync(
        Company company,
        CancellationToken ct = default)
    {
        const string companySql = """
            INSERT INTO companies (
                id,
                name,
                legal_name,
                address,
                phone,
                email,
                pan_number,
                is_active,
                created_at,
                updated_at
            )
            VALUES (
                @Id,
                @Name,
                @LegalName,
                @Address,
                @Phone,
                @Email,
                @PanNumber,
                @IsActive,
                @CreatedAt,
                @UpdatedAt
            );
            """;

        const string settingsSql = """
            INSERT INTO company_settings (
                id,
                company_id,
                account_code_mode,
                currency_code,
                fiscal_year_start_month,
                created_at,
                updated_at
            )
            VALUES (
                @Id,
                @CompanyId,
                'Auto',
                'NPR',
                4,
                @CreatedAt,
                NULL
            );
            """;

        await using var conn =
            await connectionFactory.OpenAsync(ct);

        await using var transaction =
            await conn.BeginTransactionAsync(ct);

        try
        {
            await conn.ExecuteAsync(
                new CommandDefinition(
                    companySql,
                    company,
                    transaction,
                    cancellationToken: ct));

            await conn.ExecuteAsync(
                new CommandDefinition(
                    settingsSql,
                    new
                    {
                        Id = Guid.NewGuid().ToString(),
                        CompanyId = company.Id,
                        CreatedAt = company.CreatedAt
                    },
                    transaction,
                    cancellationToken: ct));

            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<List<Company>> GetAllAsync(
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT
                id AS Id,
                name AS Name,
                legal_name AS LegalName,
                address AS Address,
                phone AS Phone,
                email AS Email,
                pan_number AS PanNumber,
                is_active AS IsActive,
                created_at AS CreatedAt,
                updated_at AS UpdatedAt
            FROM companies
            ORDER BY name;
            """;

        await using var conn =
            await connectionFactory.OpenAsync(ct);

        var result = await conn.QueryAsync<Company>(
            new CommandDefinition(
                sql,
                cancellationToken: ct));

        return result.ToList();
    }

    public async Task<Company?> GetByIdAsync(
        string id,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT
                id AS Id,
                name AS Name,
                legal_name AS LegalName,
                address AS Address,
                phone AS Phone,
                email AS Email,
                pan_number AS PanNumber,
                is_active AS IsActive,
                created_at AS CreatedAt,
                updated_at AS UpdatedAt
            FROM companies
            WHERE id = @Id;
            """;

        await using var conn =
            await connectionFactory.OpenAsync(ct);

        return await conn.QuerySingleOrDefaultAsync<Company>(
            new CommandDefinition(
                sql,
                new { Id = id },
                cancellationToken: ct));
    }

    public async Task UpdateAsync(
        Company company,
        CancellationToken ct = default)
    {
        const string sql = """
            UPDATE companies
            SET
                name = @Name,
                legal_name = @LegalName,
                address = @Address,
                phone = @Phone,
                email = @Email,
                pan_number = @PanNumber,
                is_active = @IsActive,
                updated_at = @UpdatedAt
            WHERE id = @Id;
            """;

        await using var conn =
            await connectionFactory.OpenAsync(ct);

        var affected = await conn.ExecuteAsync(
            new CommandDefinition(
                sql,
                company,
                cancellationToken: ct));

        if (affected == 0)
            throw new KeyNotFoundException("Company not found.");
    }

    public async Task<CompanySetting?> GetSettingByCompanyIdAsync(
        string companyId,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT
                id AS Id,
                company_id AS CompanyId,
                account_code_mode AS AccountCodeMode,
                currency_code AS CurrencyCode,
                fiscal_year_start_month AS FiscalYearStartMonth,
                created_at AS CreatedAt,
                updated_at AS UpdatedAt
            FROM company_settings
            WHERE company_id = @CompanyId;
            """;

        await using var conn =
            await connectionFactory.OpenAsync(ct);

        return await conn.QuerySingleOrDefaultAsync<CompanySetting>(
            new CommandDefinition(
                sql,
                new { CompanyId = companyId },
                cancellationToken: ct));
    }

    public async Task UpdateSettingAsync(
        CompanySetting setting,
        CancellationToken ct = default)
    {
        const string sql = """
            UPDATE company_settings
            SET
                account_code_mode = @AccountCodeMode,
                currency_code = @CurrencyCode,
                fiscal_year_start_month = @FiscalYearStartMonth,
                updated_at = @UpdatedAt
            WHERE company_id = @CompanyId;
            """;

        await using var conn =
            await connectionFactory.OpenAsync(ct);

        await conn.ExecuteAsync(
            new CommandDefinition(
                sql,
                setting,
                cancellationToken: ct));
    }
}