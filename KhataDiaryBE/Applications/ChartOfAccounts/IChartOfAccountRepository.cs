using KhataDiary.Domains.Entities;
using KhataDiary.Domains.Enums;

namespace KhataDiary.Applications.ChartOfAccounts;

public interface IChartOfAccountRepository
{
    Task<List<ChartOfAccount>> GetAllByCompanyAsync(
        string companyId,
        bool includeInactive = false,
        AccountLevelType? levelType = null,
        string? search = null,
        CancellationToken ct = default);

    Task<ChartOfAccount?> GetByIdAsync(
        string companyId,
        int id,
        bool includeDeleted = false,
        CancellationToken ct = default);

    Task<List<ChartOfAccount>> GetByParentIdAsync(
        string companyId,
        int parentId,
        bool includeInactive = false,
        CancellationToken ct = default);

    Task<int> CreateAsync(
        ChartOfAccount account,
        ChartOfAccount parent,
        CancellationToken ct = default);

    Task UpdateAsync(
        ChartOfAccount account,
        string oldPathById,
        string oldPathByName,
        string newPathById,
        string newPathByName,
        CancellationToken ct = default);

    Task<bool> HasActiveChildrenAsync(
        string companyId,
        int id,
        CancellationToken ct = default);

    Task<bool> HasNonDeletedChildrenAsync(
        string companyId,
        int id,
        CancellationToken ct = default);

    Task SoftDeleteAsync(
        string companyId,
        int id,
        CancellationToken ct = default);
}
