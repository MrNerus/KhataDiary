using KhataDiary.Applications.Company;
using KhataDiary.Domains.Dtos;
using KhataDiary.Domains.Entities;
using KhataDiary.Domains.Enums;

namespace KhataDiary.Services
{
    public class CompanyService(
        ICompanyRepository repository) : ICompanyService
    {

        public async Task<CompanyResponseDto> CreateAsync(
        CreateCompanyDto dto,
        CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                throw new ArgumentException("Company name is required.");

            var now = DateTime.UtcNow;

            var company = new Company
            {
                Id = Guid.NewGuid().ToString(),
                Name = dto.Name.Trim(),
                LegalName = Clean(dto.LegalName),
                Address = Clean(dto.Address),
                Phone = Clean(dto.Phone),
                Email = Clean(dto.Email),
                PanNumber = Clean(dto.PanNumber),
                IsActive = true,
                CreatedAt = now
            };

            await repository.CreateAsync(company, ct);

            return MapToResponse(company);
        }

        public async Task<List<CompanyResponseDto>> GetAllAsync(
            CancellationToken ct = default)
        {
            var companies = await repository.GetAllAsync(ct);

            return companies.Select(MapToResponse).ToList();
        }

        public async Task<CompanyResponseDto> GetByIdAsync(
            string id,
            CancellationToken ct = default)
        {
            var company = await repository.GetByIdAsync(id, ct);

            if (company is null)
                throw new KeyNotFoundException("Company not found.");

            return MapToResponse(company);
        }

        public async Task<CompanyResponseDto> UpdateAsync(
            string id,
            UpdateCompanyDto dto,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                throw new ArgumentException("Company name is required.");

            var company = await repository.GetByIdAsync(id, ct);

            if (company is null)
                throw new KeyNotFoundException("Company not found.");

            company.Name = dto.Name.Trim();
            company.LegalName = Clean(dto.LegalName);
            company.Address = Clean(dto.Address);
            company.Phone = Clean(dto.Phone);
            company.Email = Clean(dto.Email);
            company.PanNumber = Clean(dto.PanNumber);
            company.IsActive = dto.IsActive;
            company.UpdatedAt = DateTime.UtcNow;

            await repository.UpdateAsync(company, ct);

            return MapToResponse(company);
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
        }

        public async Task<CompanySettingResponseDto> GetSettingByCompanyIdAsync(
            string companyId,
            CancellationToken ct = default)
        {
            var setting = await repository.GetSettingByCompanyIdAsync(
                companyId, ct);

            if (setting is null)
                throw new KeyNotFoundException(
                    "Company settings not found.");

            return MapToResponse(setting);
        }

        public async Task<CompanySettingResponseDto> UpdateSettingAsync(
            string companyId,
            UpdateCompanySettingDto dto,
            CancellationToken ct = default)
        {
            if (!Enum.TryParse<AccountCodeMode>(
                dto.AccountCodeMode,
                true,
                out var accountCodeMode)
            || !Enum.IsDefined(accountCodeMode))
            {
                throw new ArgumentException(
                    "Invalid account code mode.");
            }

            if (string.IsNullOrWhiteSpace(dto.CurrencyCode) ||
                dto.CurrencyCode.Length != 3)
                throw new ArgumentException(
                    "Currency code must contain exactly 3 characters.");

            if (dto.FiscalYearStartMonth < 1 ||
                dto.FiscalYearStartMonth > 12)
                throw new ArgumentException(
                    "Fiscal year start month must be between 1 and 12.");

            var setting = await repository.GetSettingByCompanyIdAsync(
                companyId, ct);

            if (setting is null)
                throw new KeyNotFoundException(
                    "Company settings not found.");

            setting.AccountCodeMode = accountCodeMode;

            setting.CurrencyCode = dto.CurrencyCode.Trim()
                .ToUpperInvariant();

            setting.FiscalYearStartMonth =
                dto.FiscalYearStartMonth;

            setting.UpdatedAt = DateTime.UtcNow;

            await repository.UpdateSettingAsync(setting, ct);

            return MapToResponse(setting);
        }

        private static CompanyResponseDto MapToResponse(
    Company company)
        {
            return new CompanyResponseDto
            {
                Id = company.Id,
                Name = company.Name,
                LegalName = company.LegalName,
                Address = company.Address,
                Phone = company.Phone,
                Email = company.Email,
                PanNumber = company.PanNumber,
                IsActive = company.IsActive,
                CreatedAt = company.CreatedAt,
                UpdatedAt = company.UpdatedAt
            };
        }

        private static CompanySettingResponseDto MapToResponse(
            CompanySetting setting)
        {
            return new CompanySettingResponseDto
            {
                Id = setting.Id,
                CompanyId = setting.CompanyId,
                AccountCodeMode = setting.AccountCodeMode.ToString(),
                CurrencyCode = setting.CurrencyCode,
                FiscalYearStartMonth =
                    setting.FiscalYearStartMonth,
                CreatedAt = setting.CreatedAt,
                UpdatedAt = setting.UpdatedAt
            };
        }
    }
}