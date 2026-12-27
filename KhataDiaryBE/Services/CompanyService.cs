using KhataDiary.Applications.Company;
using KhataDiary.Domains.Dtos;
using KhataDiary.Domains.Entities;
using KhataDiary.Domains.Enums;
using KhataDiary.Extensions;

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

            if (string.IsNullOrWhiteSpace(dto.CompanyCode))
                throw new ArgumentException("Company code is required.");

            if (
                !Enum.TryParse<RegistrationTypeEnum>(dto.RegistrationType, true, out var registrationType) 
                || !Enum.IsDefined(registrationType)
            )
            {
                throw new ArgumentException("Invalid registration type.");
            }

            var now = DateTime.UtcNow;

            var company = new Company
            {
                Id = Guid.NewGuid().ToString(),
                CompanyCode = dto.CompanyCode.Trim(),
                Name = dto.Name.Trim(),
                LegalName = Clean(dto.LegalName),
                Address = Clean(dto.Address),
                Phone = Clean(dto.Phone),
                Email = Clean(dto.Email),
                RegistrationType = registrationType,
                PanNumber = dto.PanNumber.Trim(),
                IsActive = true,
                CreatedAt = now
            };

            await repository.CreateAsync(company, ct);

            return company.ToCompanyResponse();
        }

        public async Task<List<CompanySummaryResponseDto>> GetAllAsync(
            CancellationToken ct = default)
        {
            var companies = await repository.GetAllAsync(ct);

            return companies.Select(company => company.ToCompanySummaryResponse()).ToList();
        }

        public async Task<CompanyResponseDto> GetByCompanyCodeAsync(
            string companyCode,
            CancellationToken ct = default)
        {
            var company = await repository.GetByCompanyCodeAsync(companyCode, ct);

            if (company is null)
                throw new KeyNotFoundException("Company not found.");

            return company.ToCompanyResponse();
        }

        public async Task<CompanyResponseDto> UpdateAsync(
            string id,
            UpdateCompanyDto dto,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                throw new ArgumentException("Company name is required.");

            if (string.IsNullOrWhiteSpace(dto.CompanyCode))
                throw new ArgumentException("Company code is required.");

            if (
                !Enum.TryParse<RegistrationTypeEnum>(dto.RegistrationType, true, out var registrationType)
                || !Enum.IsDefined(registrationType)
            )
            {
                throw new ArgumentException("Invalid registration type.");
            }

            var company = await repository.GetByCompanyIdAsync(id, ct);

            if (company is null)
                throw new KeyNotFoundException("Company not found.");

            company.CompanyCode = dto.CompanyCode.Trim();
            company.Name = dto.Name.Trim();
            company.LegalName = Clean(dto.LegalName);
            company.Address = Clean(dto.Address);
            company.Phone = Clean(dto.Phone);
            company.Email = Clean(dto.Email);
            company.RegistrationType = registrationType;
            company.PanNumber = dto.PanNumber.Trim();
            company.IsActive = dto.IsActive;
            company.UpdatedAt = DateTime.UtcNow;

            await repository.UpdateAsync(company, ct);

            return company.ToCompanyResponse();
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
        }

        public async Task<CompanySettingResponseDto> GetSettingByCompanyCodeAsync(
            string companyCode,
            CancellationToken ct = default)
        {
            var setting = await repository.GetSettingByCompanyCodeAsync(
                companyCode, ct);

            if (setting is null)
                throw new KeyNotFoundException(
                    "Company settings not found.");

            return setting.ToCompanySettingResponse();
        }

        public async Task<CompanySettingResponseDto> UpdateSettingAsync(
            string companyCode,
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

            var setting = await repository.GetSettingByCompanyCodeAsync(companyCode, ct);

            if (setting is null)
                throw new KeyNotFoundException("Company settings not found.");

            setting.AccountCodeMode = accountCodeMode;

            setting.CurrencyCode = dto.CurrencyCode.Trim()
                .ToUpperInvariant();

            setting.UpdatedAt = DateTime.UtcNow;

            await repository.UpdateSettingAsync(setting, ct);

            return setting.ToCompanySettingResponse();
        }

        public async Task<List<FiscalYearSummaryResponseDto>> GetFiscalYearsByCompanyCodeAsync(
            string companyCode,
            CancellationToken ct = default)
        {
            var fiscalYears = await repository.GetFiscalYearsByCompanyCodeAsync(
                companyCode, ct);
            return fiscalYears.Select(fy => fy.ToFiscalYearSummaryResponse()).ToList();
        }

        public async Task<FiscalYearResponseDto> GetFiscalYearByCompanyCodeAndYearCodeAsync(
            string companyCode,
            string yearCode,
            CancellationToken ct = default)
        {
            var fiscalYear = await repository.GetFiscalYearByCompanyCodeAndYearCodeAsync(
                companyCode, yearCode, ct);
            if (fiscalYear is null)
                throw new KeyNotFoundException("Fiscal year not found.");
            return fiscalYear.ToFiscalYearResponse();
        }

        public async Task<FiscalYearResponseDto> CreateFiscalYearAsync(
            string companyCode,
            CreateFiscalYearDto dto,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(dto.YearCode))
                throw new ArgumentException("Year code is required.");

            if (dto.StartDateIndex < 1 || dto.StartDateIndex >= dto.EndDateIndex)
                throw new ArgumentException("Fiscal year dates are invalid.");

            var company = await repository.GetByCompanyCodeAsync(companyCode, ct);

            if (company is null)
                throw new KeyNotFoundException("Company not found.");

            var fiscalYear = new FiscalYear
            {
                Id = Guid.NewGuid().ToString(),
                CompanyId = company.Id,
                YearCode = dto.YearCode.Trim(),
                StartDateIndex = dto.StartDateIndex,
                EndDateIndex = dto.EndDateIndex,
                IsClosed = false,
                IsCurrent = dto.IsCurrent,
                CreatedAt = DateTime.UtcNow
            };
            await repository.CreateFiscalYearAsync(fiscalYear, ct);
            return fiscalYear.ToFiscalYearResponse();
        }

        public async Task<FiscalYearResponseDto> UpdateFiscalYearAsync(
            string companyCode,
            string id,
            UpdateFiscalYearDto dto,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(dto.YearCode))
                throw new ArgumentException("Year code is required.");

            if (dto.StartDateIndex < 1 || dto.StartDateIndex >= dto.EndDateIndex)
                throw new ArgumentException("Fiscal year dates are invalid.");

            var fiscalYear = await repository.GetFiscalYearByIdAsync(id, ct);

            if (fiscalYear is null)
                throw new KeyNotFoundException("Fiscal year not found.");

            fiscalYear.YearCode = dto.YearCode.Trim();
            fiscalYear.StartDateIndex = dto.StartDateIndex;
            fiscalYear.EndDateIndex = dto.EndDateIndex;
            fiscalYear.IsClosed = dto.IsClosed;
            fiscalYear.IsCurrent = dto.IsCurrent;
            fiscalYear.UpdatedAt = DateTime.UtcNow;
            await repository.UpdateFiscalYearAsync(fiscalYear, ct);
            return fiscalYear.ToFiscalYearResponse();
        }

        public async Task<SetupCompanyResponseDto> SetupCompanyAsync(SetupCompanyDto dto, CancellationToken ct = default)
        {
            // Create Company with wiith setting.
            var company = await CreateAsync(dto.CompanyProfile, ct);

            // Update Company Setting with provided setting.
            UpdateCompanySettingDto customizedSetting = new()
            {
                AccountCodeMode = dto.CompanySetting.AccountCodeMode,
                CurrencyCode = dto.CompanySetting.CurrencyCode
            };
            var setting = await UpdateSettingAsync(company.CompanyCode, customizedSetting, ct);

            // Create Fiscal Year for the company.
            var fiscalYear = await CreateFiscalYearAsync(company.CompanyCode, dto.FiscalYear, ct);


            // Try Creating Default Account for the company.

            return new SetupCompanyResponseDto
            {
                CompanyProfile = company,
                CompanySetting = setting,
                FiscalYear = fiscalYear,
            };
        }
    }
}