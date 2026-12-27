using KhataDiary.Domains.Dtos;

namespace KhataDiary.Applications.Company
{
    public interface ICompanyService
    {
        Task<CompanyResponseDto> CreateAsync(
        CreateCompanyDto dto,
        CancellationToken ct = default);

        Task<List<CompanySummaryResponseDto>> GetAllAsync(
            CancellationToken ct = default);

        Task<CompanyResponseDto> GetByCompanyCodeAsync(
            string companyCode,
            CancellationToken ct = default);

        Task<CompanyResponseDto> UpdateAsync(
            string id,
            UpdateCompanyDto dto,
            CancellationToken ct = default);

        Task<CompanySettingResponseDto> GetSettingByCompanyCodeAsync(
        string companyCode,
        CancellationToken ct = default);

        Task<CompanySettingResponseDto> UpdateSettingAsync(
            string companyCode,
            UpdateCompanySettingDto dto,
            CancellationToken ct = default);

        Task<List<FiscalYearSummaryResponseDto>> GetFiscalYearsByCompanyCodeAsync(
            string companyCode,
            CancellationToken ct = default);

        Task<FiscalYearResponseDto> GetFiscalYearByCompanyCodeAndYearCodeAsync(
            string companyCode,
            string yearCode,
            CancellationToken ct = default);

        Task<FiscalYearResponseDto> CreateFiscalYearAsync(
            string companyCode,
            CreateFiscalYearDto dto,
            CancellationToken ct = default);

        Task<FiscalYearResponseDto> UpdateFiscalYearAsync(
            string companyCode,
            string id,
            UpdateFiscalYearDto dto,
            CancellationToken ct = default);

        Task<SetupCompanyResponseDto> SetupCompanyAsync(
            SetupCompanyDto dto,
            CancellationToken ct = default);
    }
}
