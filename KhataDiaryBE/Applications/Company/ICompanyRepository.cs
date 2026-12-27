using KhataDiary.Domains.Dtos;
using KhataDiary.Domains.Entities;

namespace KhataDiary.Applications.Company
{
    public interface ICompanyRepository
    {
        Task<CompanySetting?> GetSettingByCompanyCodeAsync(
            string companyCode,
            CancellationToken ct = default);

        Task UpdateSettingAsync(
            CompanySetting setting,
            CancellationToken ct = default);

        Task<long> CreateAsync(
        Domains.Entities.Company company,
        Domains.Entities.User adminUser,
        CancellationToken ct = default);

        Task<long> SetupCompanyAsync(
            Domains.Entities.Company company,
            CompanySetting setting,
            Domains.Entities.FiscalYear fiscalYear,
            Domains.Entities.User adminUser,
            CancellationToken ct = default);

        Task<List<Domains.Entities.Company>> GetAllAsync(
            CancellationToken ct = default);

        Task<Domains.Entities.Company?> GetByCompanyCodeAsync(
            string companyCode,
            CancellationToken ct = default);

        Task<Domains.Entities.Company?> GetByCompanyIdAsync(
            string companyId,
            CancellationToken ct = default);

        Task UpdateAsync(
            Domains.Entities.Company company,
            CancellationToken ct = default);

        Task<List<Domains.Entities.FiscalYear>> GetFiscalYearsByCompanyCodeAsync(
            string companyCode,
            CancellationToken ct = default);

        Task<Domains.Entities.FiscalYear?> GetFiscalYearByCompanyCodeAndYearCodeAsync(
            string companyCode,
            string yearCode,
            CancellationToken ct = default);

        Task<Domains.Entities.FiscalYear?> GetFiscalYearByIdAsync(
            string id,
            CancellationToken ct = default);

        Task CreateFiscalYearAsync(
            Domains.Entities.FiscalYear fiscalYear, 
            CancellationToken ct = default
        );

        Task UpdateFiscalYearAsync(
            Domains.Entities.FiscalYear fiscalYear, 
            CancellationToken ct = default
        );
    }
}
