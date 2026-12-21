using KhataDiary.Domains.Entities;

namespace KhataDiary.Applications.Company
{
    public interface ICompanyRepository
    {
        Task<CompanySetting?> GetSettingByCompanyIdAsync(
            string companyId,
            CancellationToken ct = default);

        Task UpdateSettingAsync(
            CompanySetting setting,
            CancellationToken ct = default);

        Task CreateAsync(
        Domains.Entities.Company company,
        CancellationToken ct = default);

        Task<List<Domains.Entities.Company>> GetAllAsync(
            CancellationToken ct = default);

        Task<Domains.Entities.Company?> GetByIdAsync(
            string id,
            CancellationToken ct = default);

        Task UpdateAsync(
            Domains.Entities.Company company,
            CancellationToken ct = default);
    }
}
