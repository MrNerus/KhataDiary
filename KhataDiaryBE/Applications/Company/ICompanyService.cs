using KhataDiary.Domains.Dtos;

namespace KhataDiary.Applications.Company
{
    public interface ICompanyService
    {
        Task<CompanyResponseDto> CreateAsync(
        CreateCompanyDto dto,
        CancellationToken ct = default);

        Task<List<CompanyResponseDto>> GetAllAsync(
            CancellationToken ct = default);

        Task<CompanyResponseDto> GetByIdAsync(
            string id,
            CancellationToken ct = default);

        Task<CompanyResponseDto> UpdateAsync(
            string id,
            UpdateCompanyDto dto,
            CancellationToken ct = default);

        Task<CompanySettingResponseDto> GetSettingByCompanyIdAsync(
        string companyId,
        CancellationToken ct = default);

        Task<CompanySettingResponseDto> UpdateSettingAsync(
            string companyId,
            UpdateCompanySettingDto dto,
            CancellationToken ct = default);
    }
}
