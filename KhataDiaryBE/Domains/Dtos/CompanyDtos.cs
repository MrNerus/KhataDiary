namespace KhataDiary.Domains.Dtos;

public sealed class CompanySettingResponseDto
{
    public string Id { get; set; } = null!;
    public string CompanyId { get; set; } = null!;

    public string AccountCodeMode { get; set; } = "Auto";
    public string CurrencyCode { get; set; } = "NPR";
    public int FiscalYearStartMonth { get; set; } = 4;

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class UpdateCompanySettingDto
{
    public string AccountCodeMode { get; set; } = "Auto";

    public string CurrencyCode { get; set; } = "NPR";

    public int FiscalYearStartMonth { get; set; } = 4;
}

public sealed class CreateCompanyDto
{
    public string Name { get; set; } = null!;
    public string? LegalName { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? PanNumber { get; set; }
}

public sealed class UpdateCompanyDto
{
    public string Name { get; set; } = null!;
    public string? LegalName { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? PanNumber { get; set; }
    public bool IsActive { get; set; }
}

public sealed class CompanyResponseDto
{
    public string Id { get; set; } = null!;

    public string Name { get; set; } = null!;
    public string? LegalName { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? PanNumber { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}