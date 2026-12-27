using KhataDiary.Domains.Dtos;
using KhataDiary.Domains.Entities;
using KhataDiary.Domains.Enums;

namespace KhataDiary.Extensions
{
    public static class CompanyExtensions
    {
        public static CompanyResponseDto ToCompanyResponse(this Company company)
        {
            return new CompanyResponseDto
            {
                Id = company.Id,
                CompanyCode = company.CompanyCode,
                Name = company.Name,
                LegalName = company.LegalName,
                Address = company.Address,
                Phone = company.Phone,
                Email = company.Email,
                RegistrationType = (company.RegistrationType == RegistrationTypeEnum.PAN) ? "PAN" : "VAT",
                PanNumber = company.PanNumber,
                IsActive = company.IsActive,
                CreatedAt = company.CreatedAt,
                UpdatedAt = company.UpdatedAt,
            };
        }

        public static CompanySummaryResponseDto ToCompanySummaryResponse(this Company company)
        {
            return new CompanySummaryResponseDto
            {
                CompanyCode = company.CompanyCode,
                Name = company.Name,
                LegalName = company.LegalName,
                Address = company.Address,
                Phone = company.Phone,
                Email = company.Email,
                RegistrationType = (company.RegistrationType == RegistrationTypeEnum.PAN) ? "PAN" : "VAT",
                PanNumber = company.PanNumber,
                IsActive = company.IsActive,
            };
        }

        public static CompanySettingResponseDto ToCompanySettingResponse(this CompanySetting setting)
        {
            return new CompanySettingResponseDto
            {
                Id = setting.Id,
                CompanyCode = setting.CompanyCode,
                AccountCodeMode = setting.AccountCodeMode.ToString(),
                CurrencyCode = setting.CurrencyCode,
                CreatedAt = setting.CreatedAt,
                UpdatedAt = setting.UpdatedAt,
            };
        }

        public static FiscalYearSummaryResponseDto ToFiscalYearSummaryResponse(this FiscalYear fiscalYear)
        {
            return new FiscalYearSummaryResponseDto
            {
                CompanyCode = fiscalYear.CompanyCode,
                YearCode = fiscalYear.YearCode,
                StartDateIndex = fiscalYear.StartDateIndex,
                EndDateIndex = fiscalYear.EndDateIndex,
                IsClosed = fiscalYear.IsClosed,
                IsCurrent = fiscalYear.IsCurrent,
            };
        }

        public static FiscalYearResponseDto ToFiscalYearResponse(this FiscalYear fiscalYear)
        {
            return new FiscalYearResponseDto
            {
                Id = fiscalYear.Id,
                CompanyCode = fiscalYear.CompanyCode,
                YearCode = fiscalYear.YearCode,
                StartDateIndex = fiscalYear.StartDateIndex,
                EndDateIndex = fiscalYear.EndDateIndex,
                IsClosed = fiscalYear.IsClosed,
                IsCurrent = fiscalYear.IsCurrent,
                CreatedAt = fiscalYear.CreatedAt,
                UpdatedAt = fiscalYear.UpdatedAt,
            };
        }
    }
}
