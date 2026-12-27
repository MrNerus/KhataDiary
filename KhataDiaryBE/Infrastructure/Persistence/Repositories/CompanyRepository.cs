using Dapper;
using KhataDiary.Applications.Company;
using KhataDiary.Domains.Entities;
using KhataDiary.Factories;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Globalization;

namespace KhataDiary.Infrastructure.Persistence.Repositories;

public class CompanyRepository(
    IDbConnectionFactory connectionFactory) : ICompanyRepository
{
    public async Task CreateAsync( Company company, CancellationToken ct = default)
    {
        const string companySql = """
            INSERT INTO companies (
                id,
                company_code,
                name,
                legal_name,
                address,
                phone,
                email,
                registration_type,
                pan_number,
                is_active,
                created_at,
                updated_at
            )
            VALUES (
                @Id,
                @CompanyCode,
                @Name,
                @LegalName,
                @Address,
                @Phone,
                @Email,
                @RegistrationType,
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
                created_at,
                updated_at
            )
            VALUES (
                @Id,
                @CompanyId,
                'Auto',
                'NPR',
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
                company_code AS CompanyCode,
                name AS Name,
                legal_name AS LegalName,
                address AS Address,
                phone AS Phone,
                email AS Email,
                registration_type AS RegistrationType,
                pan_number AS PanNumber,
                is_active AS IsActive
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

    public async Task<Company?> GetByCompanyCodeAsync(
        string companyCode,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT
                id AS Id,
                company_code AS CompanyCode,
                name AS Name,
                legal_name AS LegalName,
                address AS Address,
                phone AS Phone,
                email AS Email,
                registration_type AS RegistrationType,
                pan_number AS PanNumber,
                is_active AS IsActive,
                created_at AS CreatedAt,
                updated_at AS UpdatedAt
            FROM companies
            WHERE company_code = @CompanyCode;
            """;

        await using var conn =
            await connectionFactory.OpenAsync(ct);

        return await conn.QuerySingleOrDefaultAsync<Company>(
            new CommandDefinition(
                sql,
                new { CompanyCode = companyCode },
                cancellationToken: ct));
    }

    public async Task<Company?> GetByCompanyIdAsync(
        string companyId,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT
                id AS Id,
                company_code AS CompanyCode,
                name AS Name,
                legal_name AS LegalName,
                address AS Address,
                phone AS Phone,
                email AS Email,
                registration_type AS RegistrationType,
                pan_number AS PanNumber,
                is_active AS IsActive,
                created_at AS CreatedAt,
                updated_at AS UpdatedAt
            FROM companies
            WHERE id = @CompanyId;
            """;

        await using var conn =
            await connectionFactory.OpenAsync(ct);

        return await conn.QuerySingleOrDefaultAsync<Company>(
            new CommandDefinition(
                sql,
                new { CompanyId = companyId },
                cancellationToken: ct));
    }

    public async Task UpdateAsync(
        Company company,
        CancellationToken ct = default)
    {
        const string sql = """
            UPDATE companies
            SET
                company_code = @CompanyCode,
                name = @Name,
                legal_name = @LegalName,
                address = @Address,
                phone = @Phone,
                email = @Email,
                registration_type = @RegistrationType,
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

    public async Task<CompanySetting?> GetSettingByCompanyCodeAsync(
        string companyCode,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT
                s.id AS Id,
                c.company_code AS CompanyCode,
                s.account_code_mode AS AccountCodeMode,
                s.currency_code AS CurrencyCode,
                s.created_at AS CreatedAt,
                s.updated_at AS UpdatedAt
            FROM company_settings s
            JOIN companies c ON s.company_id = c.id
            WHERE c.company_code = @CompanyCode;
            """;

        await using var conn =
            await connectionFactory.OpenAsync(ct);

        return await conn.QuerySingleOrDefaultAsync<CompanySetting>(
            new CommandDefinition(
                sql,
                new { CompanyCode = companyCode },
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
                updated_at = @UpdatedAt
            FROM companies c
            WHERE c.id = company_settings.company_id
              AND c.company_code = @CompanyCode;
            """;

        await using var conn =
            await connectionFactory.OpenAsync(ct);

        await conn.ExecuteAsync(
            new CommandDefinition(
                sql,
                setting,
                cancellationToken: ct));
    }

    public async Task<List<FiscalYear>> GetFiscalYearsByCompanyCodeAsync(
            string companyCode,
            CancellationToken ct = default)
    {
        const string sql = """
            SELECT
                fy.id AS Id,
                fy.company_id AS CompanyId,
                c.company_code AS CompanyCode,
                fy.year_code AS YearCode,
                fy.start_date_index AS StartDateIndex,
                fy.end_date_index AS EndDateIndex,
                fy.is_closed AS IsClosed,
                fy.is_current AS IsCurrent,
                fy.created_at AS CreatedAt,
                fy.updated_at AS UpdatedAt
            FROM fiscal_years fy
            JOIN companies c ON fy.company_id = c.id
            WHERE c.company_code = @CompanyCode;
            """;

        await using var conn =
            await connectionFactory.OpenAsync(ct);

        return (await conn.QueryAsync<FiscalYear>(
            new CommandDefinition(
                sql,
                new { CompanyCode = companyCode },
                cancellationToken: ct))).ToList();
    }

    public async Task<FiscalYear?> GetFiscalYearByCompanyCodeAndYearCodeAsync(
            string companyCode,
            string yearCode,
            CancellationToken ct = default)
    {
        const string sql = """
            SELECT
                fy.id AS Id,
                fy.company_id AS CompanyId,
                c.company_code AS CompanyCode,
                fy.year_code AS YearCode,
                fy.start_date_index AS StartDateIndex,
                fy.end_date_index AS EndDateIndex,
                fy.is_closed AS IsClosed,
                fy.is_current AS IsCurrent,
                fy.created_at AS CreatedAt,
                fy.updated_at AS UpdatedAt
            FROM fiscal_years fy
            JOIN companies c ON fy.company_id = c.id
            WHERE c.company_code = @CompanyCode
              AND fy.year_code = @YearCode;
            """;

        await using var conn =
            await connectionFactory.OpenAsync(ct);

        return await conn.QueryFirstOrDefaultAsync<FiscalYear>(
            new CommandDefinition(
                sql,
                new { CompanyCode = companyCode, YearCode = yearCode },
                cancellationToken: ct));
    }

    public async Task<FiscalYear?> GetFiscalYearByIdAsync(
            string id,
            CancellationToken ct = default)
    {
        const string sql = """
            SELECT
                fy.id AS Id,
                fy.company_id AS CompanyId,
                c.company_code AS CompanyCode,
                fy.year_code AS YearCode,
                fy.start_date_index AS StartDateIndex,
                fy.end_date_index AS EndDateIndex,
                fy.is_closed AS IsClosed,
                fy.is_current AS IsCurrent,
                fy.created_at AS CreatedAt,
                fy.updated_at AS UpdatedAt
            FROM fiscal_years fy
            JOIN companies c ON fy.company_id = c.id
            WHERE fy.id = @Id;
            """;

        await using var conn =
            await connectionFactory.OpenAsync(ct);

        return await conn.QueryFirstOrDefaultAsync<FiscalYear>(
            new CommandDefinition(
                sql,
                new { Id = id },
                cancellationToken: ct));
    }

    public async Task CreateFiscalYearAsync(
            FiscalYear fiscalYear,
            CancellationToken ct = default)
    {
        const string sql = """
               INSERT INTO fiscal_years (
                  id,
                  company_id,
                  year_code,
                  start_date_index,
                  end_date_index,
                  is_closed,
                  is_current,
                  created_at,
                  updated_at
               )
               VALUES (
                   @Id,
                   @CompanyId,
                   @YearCode,
                   @StartDateIndex,
                   @EndDateIndex,
                   @IsClosed,
                   @IsCurrent,
                   @CreatedAt,
                   @UpdatedAt
               );
               """;
        await using var conn =
                await connectionFactory.OpenAsync(ct);
        await conn.ExecuteAsync(
                    new CommandDefinition(
                        sql,
                        fiscalYear,
                    cancellationToken: ct));
    }

    public async Task UpdateFiscalYearAsync(
            FiscalYear fiscalYear,
            CancellationToken ct = default)
    {
        const string sql = """
               UPDATE fiscal_years
               SET
                   company_id = @CompanyId,
                   year_code = @YearCode,
                   start_date_index = @StartDateIndex,
                   end_date_index = @EndDateIndex,
                   is_closed = @IsClosed,
                   is_current = @IsCurrent,
                   created_at = @CreatedAt,
                   updated_at = @UpdatedAt
               WHERE id = @Id;
               """;
        await using var conn =
                await connectionFactory.OpenAsync(ct);
        await conn.ExecuteAsync(
                    new CommandDefinition(
                        sql,
                        fiscalYear,
                    cancellationToken: ct));
    }
}
