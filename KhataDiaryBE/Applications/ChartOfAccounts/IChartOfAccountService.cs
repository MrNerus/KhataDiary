using KhataDiary.Domains.Dtos;

namespace KhataDiary.Applications.ChartOfAccounts;

public interface IChartOfAccountService
{
    Task<List<ChartOfAccountResponseDto>> GetAllAsync(
        string companyCode,
        bool includeInactive = false,
        string? levelType = null,
        string? search = null,
        CancellationToken ct = default);

    Task<List<ChartOfAccountTreeNodeDto>> GetTreeAsync(
        string companyCode,
        bool includeInactive = false,
        CancellationToken ct = default);

    Task<ChartOfAccountResponseDto> GetByIdAsync(
        string companyCode,
        int id,
        CancellationToken ct = default);

    Task<List<ChartOfAccountResponseDto>> GetChildrenAsync(
        string companyCode,
        int parentId,
        bool includeInactive = false,
        CancellationToken ct = default);

    Task<ChartOfAccountResponseDto> CreateAsync(
        string companyCode,
        CreateChartOfAccountDto dto,
        CancellationToken ct = default);

    Task<ChartOfAccountResponseDto> UpdateAsync(
        string companyCode,
        int id,
        UpdateChartOfAccountDto dto,
        CancellationToken ct = default);

    Task DeleteAsync(
        string companyCode,
        int id,
        CancellationToken ct = default);
}
