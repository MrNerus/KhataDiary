using KhataDiary.Domains.Enums;

namespace KhataDiary.Domains.Entities;

public static class ChartOfAccountConstants
{
    public const string PathSeparator = "~/~";
}

public sealed class ChartOfAccount
{
    public int Id { get; set; }

    public string CompanyId { get; set; } = "";
    public string CompanyCode { get; set; } = "";

    public string Name { get; set; } = "";
    public string? Code { get; set; }

    public AccountLevelType LevelType { get; set; }

    public string? Description { get; set; }

    public bool IsActive { get; set; }
    public bool IsSystem { get; set; }

    public DefaultOpeningOn? DefaultOpeningOn { get; set; }

    public int? ParentId { get; set; }

    public string PathById { get; set; } = "";
    public string PathByName { get; set; } = "";

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
