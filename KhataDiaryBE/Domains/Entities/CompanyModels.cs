using KhataDiary.Domains.Enums;

namespace KhataDiary.Domains.Entities;

public sealed class Company
{
    public string Id { get; set; } = null!;

    public string Name { get; set; } = null!;
    public string? LegalName { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? PanNumber { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class CompanySetting
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string CompanyId { get; set; } = null!;

    public AccountCodeMode AccountCodeMode { get; set; }
        = AccountCodeMode.Auto;


    public string CurrencyCode { get; set; } = "NPR";

    public int FiscalYearStartMonth { get; set; } = 4;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}