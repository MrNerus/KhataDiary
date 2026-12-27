using KhataDiary.Domains.Enums;

namespace KhataDiary.Domains.Dtos;

public sealed class CompanySettingResponseDto
{
    public string Id { get; set; } = null!;
    public string CompanyCode { get; set; } = null!;

    public string AccountCodeMode { get; set; } = "Auto";
    public string CurrencyCode { get; set; } = "NPR";

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class UpdateCompanySettingDto
{
    public string AccountCodeMode { get; set; } = "Auto";

    public string CurrencyCode { get; set; } = "NPR";

}

public sealed class CreateCompanyDto
{
    public string CompanyCode { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? LegalName { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string RegistrationType { get; set; } = "PAN";
    public string PanNumber { get; set; } = null!;

}

public sealed class UpdateCompanyDto
{
    public string CompanyCode { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? LegalName { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string PanNumber { get; set; } = null!;
    public string RegistrationType { get; set; } = "PAN";
    public bool IsActive { get; set; }
}

public sealed class CompanyResponseDto: CompanySummaryResponseDto
{
    public string Id { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CompanySummaryResponseDto
{
    public string CompanyCode { get; set; } = null!;

    public string Name { get; set; } = null!;
    public string? LegalName { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string RegistrationType { get; set; } = "PAN";
    public string PanNumber { get; set; } = null!;

    public bool IsActive { get; set; }
}

public class FiscalYearSummaryResponseDto
{
    public string CompanyCode { get; set; } = null!;
    public string YearCode { get; set; } = null!;
    public int StartDateIndex { get; set; }
    public int EndDateIndex { get; set; }
    public bool IsClosed { get; set; }
    public bool IsCurrent { get; set; }
}

public sealed class FiscalYearResponseDto: FiscalYearSummaryResponseDto
{
    public string Id { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class CreateFiscalYearDto
{
    public string YearCode { get; set; } = null!;
    public int StartDateIndex { get; set; }
    public int EndDateIndex { get; set; }
    public bool IsClosed { get; set; }
    public bool IsCurrent { get; set; }
}

public sealed class UpdateFiscalYearDto
{
    public string YearCode { get; set; } = null!;
    public int StartDateIndex { get; set; }
    public int EndDateIndex { get; set; }
    public bool IsClosed { get; set; }
    public bool IsCurrent { get; set; }
}

public sealed class SetupAdminUserDto
{
    public string Username { get; set; } = "admin";
    public string? Email { get; set; }
    public string? Password { get; set; }
}

public sealed class SetupCompanyDto
{
    public required CreateCompanyDto CompanyProfile { get; set; }
    public required CreateFiscalYearDto FiscalYear { get; set; }
    public required UpdateCompanySettingDto CompanySetting { get; set; }
    public SetupAdminUserDto? AdminUser { get; set; }
}

public sealed class SetupCompanyResponseDto
{
    public required CompanyResponseDto CompanyProfile { get; set; }
    public required FiscalYearResponseDto FiscalYear { get; set; }
    public required CompanySettingResponseDto CompanySetting { get; set; }
    public required UserResponseDto AdminUser { get; set; }
}