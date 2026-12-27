using Dapper;
using KhataDiary.Domains.Entities;
using KhataDiary.Domains.Enums;
using Microsoft.Data.Sqlite;

namespace KhataDiary.Infrastructure.Persistence.Seeders;

public static class ChartOfAccountSeeder
{
    private sealed record SeedRow(
        string AccountHead,
        string SubHeading,
        string AccountType,
        string? DefaultAccount,
        DefaultOpeningOn? DefaultOpeningOn);

    private sealed record SeedNode(int Id, string PathById, string PathByName);

    private static readonly SeedRow[] DefaultAccounts =
    [
        // Assets - Current Assets
        new("Assets", "Current Assets", "Cash & Bank", "Cash", DefaultOpeningOn.Debit),
        new("Assets", "Current Assets", "Stock in Hand", null, null),
        new("Assets", "Current Assets", "Advances, Deposits and Prepayments", null, null),
        new("Assets", "Current Assets", "Duties & Taxes Receivable", "VAT Receivable", DefaultOpeningOn.Debit),
        new("Assets", "Current Assets", "Accounts Receivable", null, null),
        new("Assets", "Current Assets", "Other Current Assets", null, null),

        // Assets - Non Current Assets
        new("Assets", "Non Current Assets", "Fixed Assets", null, null),
        new("Assets", "Non Current Assets", "Accumulated Depreciation", null, null),
        new("Assets", "Non Current Assets", "Other Non Current Assets", null, null),

        // Liabilities - Current Liabilities
        new("Liabilities", "Current Liabilities", "Accounts Payable", null, null),
        new("Liabilities", "Current Liabilities", "Short Term Liabilities", null, null),
        new("Liabilities", "Current Liabilities", "Duties & Tax Payable", "VAT Payable", DefaultOpeningOn.Credit),
        new("Liabilities", "Current Liabilities", "Other Current Liabilities", null, null),

        // Liabilities - Non Current Liabilities
        new("Liabilities", "Non Current Liabilities", "Long Term Liabilities", null, null),
        new("Liabilities", "Non Current Liabilities", "Other Non Current Liabilities", null, null),

        // Equity - Capital
        new("Equity", "Capital", "Owner's Equity", null, null),

        // Equity - Reserves & Surplus
        new("Equity", "Reserves & Surplus", "Retained Earnings", null, null),
        new("Equity", "Reserves & Surplus", "Reserves", null, null),

        // Income - Direct Incomes
        new("Income", "Direct Incomes", "Sales Income", "Sales", DefaultOpeningOn.Credit),
        new("Income", "Direct Incomes", "Sales Income", "Sales Return", DefaultOpeningOn.Debit),
        new("Income", "Direct Incomes", "Service Income", null, null),
        new("Income", "Direct Incomes", "Other Direct Income", null, null),

        // Income - Indirect Incomes
        new("Income", "Indirect Incomes", "Interest Income", null, null),
        new("Income", "Indirect Incomes", "Rental Income", null, null),
        new("Income", "Indirect Incomes", "Other Indirect Income", null, null),

        // Expenses - Direct Expenses
        new("Expenses", "Direct Expenses", "Purchase", "Purchase", DefaultOpeningOn.Debit),
        new("Expenses", "Direct Expenses", "Purchase", "Purchase Return", DefaultOpeningOn.Credit),
        new("Expenses", "Direct Expenses", "Other Direct Expenses", null, null),

        // Expenses - Indirect Expenses
        new("Expenses", "Indirect Expenses", "Operating Expenses", null, null),
        new("Expenses", "Indirect Expenses", "Other Indirect Expenses", "Bank Charge", DefaultOpeningOn.Debit),
        new("Expenses", "Indirect Expenses", "Other Indirect Expenses", "Adjustment", DefaultOpeningOn.Debit),
    ];

    public static async Task SeedDefaultsAsync(
        SqliteConnection conn,
        SqliteTransaction tx,
        string companyId,
        string now,
        CancellationToken ct = default)
    {
        var alreadySeeded = await conn.ExecuteScalarAsync<bool>(
            new CommandDefinition(
                """
                SELECT EXISTS(
                    SELECT 1 FROM chart_of_accounts
                    WHERE company_id = @CompanyId
                );
                """,
                new { CompanyId = companyId },
                tx,
                cancellationToken: ct));

        if (alreadySeeded)
            return;

        var heads = new Dictionary<string, SeedNode>(StringComparer.OrdinalIgnoreCase);
        var subHeadings = new Dictionary<(string Head, string Sub), SeedNode>();
        var accountTypes = new Dictionary<(string Head, string Sub, string Type), SeedNode>();

        foreach (var row in DefaultAccounts)
        {
            if (!heads.TryGetValue(row.AccountHead, out var headNode))
            {
                headNode = await InsertNodeAsync(
                    conn, tx, companyId, row.AccountHead,
                    AccountLevelType.AccountHead, null, null, now, ct);
                heads[row.AccountHead] = headNode;
            }

            var subKey = (row.AccountHead, row.SubHeading);
            if (!subHeadings.TryGetValue(subKey, out var subNode))
            {
                subNode = await InsertNodeAsync(
                    conn, tx, companyId, row.SubHeading,
                    AccountLevelType.SubHeading, headNode, null, now, ct);
                subHeadings[subKey] = subNode;
            }

            var typeKey = (row.AccountHead, row.SubHeading, row.AccountType);
            if (!accountTypes.TryGetValue(typeKey, out var typeNode))
            {
                typeNode = await InsertNodeAsync(
                    conn, tx, companyId, row.AccountType,
                    AccountLevelType.AccountType, subNode, null, now, ct);
                accountTypes[typeKey] = typeNode;
            }

            if (row.DefaultAccount is not null)
            {
                await InsertNodeAsync(
                    conn, tx, companyId, row.DefaultAccount,
                    AccountLevelType.Ledger, typeNode, row.DefaultOpeningOn, now, ct);
            }
        }
    }

    private static async Task<SeedNode> InsertNodeAsync(
        SqliteConnection conn,
        SqliteTransaction tx,
        string companyId,
        string name,
        AccountLevelType levelType,
        SeedNode? parent,
        DefaultOpeningOn? defaultOpeningOn,
        string now,
        CancellationToken ct)
    {
        var id = await conn.ExecuteScalarAsync<int>(
            new CommandDefinition(
                """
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
                    NULL,
                    @LevelType,
                    NULL,
                    1,
                    1,
                    @DefaultOpeningOn,
                    @ParentId,
                    '',
                    '',
                    @Now,
                    @Now
                );
                SELECT last_insert_rowid();
                """,
                new
                {
                    CompanyId = companyId,
                    Name = name,
                    LevelType = levelType.ToString(),
                    DefaultOpeningOn = defaultOpeningOn?.ToString(),
                    ParentId = parent?.Id,
                    Now = now
                },
                tx,
                cancellationToken: ct));

        var pathById = parent is null
            ? id.ToString()
            : $"{parent.PathById}{ChartOfAccountConstants.PathSeparator}{id}";

        var pathByName = parent is null
            ? name
            : $"{parent.PathByName}{ChartOfAccountConstants.PathSeparator}{name}";

        await conn.ExecuteAsync(
            new CommandDefinition(
                """
                UPDATE chart_of_accounts
                SET path_by_id = @PathById,
                    path_by_name = @PathByName
                WHERE id = @Id;
                """,
                new { Id = id, PathById = pathById, PathByName = pathByName },
                tx,
                cancellationToken: ct));

        return new SeedNode(id, pathById, pathByName);
    }
}
