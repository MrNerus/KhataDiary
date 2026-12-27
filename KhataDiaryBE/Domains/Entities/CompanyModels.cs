using KhataDiary.Domains.Dtos;
using KhataDiary.Domains.Enums;

namespace KhataDiary.Domains.Entities;

public sealed class Company
{
    public string Id { get; set; } = null!;
    public string CompanyCode { get; set; } = null!;

    public string Name { get; set; } = null!;
    public string? LegalName { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string PanNumber { get; set; } = String.Empty;
    public RegistrationTypeEnum RegistrationType { get; set; } = RegistrationTypeEnum.PAN;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class CompanySetting
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string CompanyCode { get; set; } = null!;

    public AccountCodeMode AccountCodeMode { get; set; }
        = AccountCodeMode.Auto;


    public string CurrencyCode { get; set; } = "NPR";

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}


public sealed class FiscalYear
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string CompanyId { get; set; } = null!;
    public string CompanyCode { get; set; } = null!;
    public string YearCode { get; set; } = null!;
    public int StartDateIndex { get; set; } 
    public int EndDateIndex { get; set; }
    public bool IsClosed { get; set; } = false;
    public bool IsCurrent { get; set; } = false;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class SetupCompanyModel
{
    public required Company CompanyProfile { get; set; }
    public required FiscalYear FiscalYear { get; set; }
    public required CompanySetting CompanySetting { get; set; }
}