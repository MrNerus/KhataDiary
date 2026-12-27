namespace KhataDiary.Domains.Dtos;

public sealed class ChartOfAccountResponseDto
{
    public int Id { get; set; }
    public string CompanyCode { get; set; } = "";

    public string Name { get; set; } = "";
    public string? Code { get; set; }

    public string LevelType { get; set; } = "";

    public string? Description { get; set; }

    public bool IsActive { get; set; }
    public bool IsSystem { get; set; }

    public string? DefaultOpeningOn { get; set; }

    public int? ParentId { get; set; }

    public string PathById { get; set; } = "";
    public string PathByName { get; set; } = "";

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class ChartOfAccountTreeNodeDto
{
    public int Id { get; set; }
    public string CompanyCode { get; set; } = "";

    public string Name { get; set; } = "";
    public string? Code { get; set; }

    public string LevelType { get; set; } = "";

    public string? Description { get; set; }

    public bool IsActive { get; set; }
    public bool IsSystem { get; set; }

    public string? DefaultOpeningOn { get; set; }

    public int? ParentId { get; set; }

    public string PathById { get; set; } = "";
    public string PathByName { get; set; } = "";

    public List<ChartOfAccountTreeNodeDto> Children { get; set; } = [];
}

public sealed class CreateChartOfAccountDto
{
    public string Name { get; set; } = null!;
    public string? Code { get; set; }
    public string LevelType { get; set; } = null!;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public string? DefaultOpeningOn { get; set; }
    public int ParentId { get; set; }
}

public sealed class UpdateChartOfAccountDto
{
    public string Name { get; set; } = null!;
    public string? Code { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public string? DefaultOpeningOn { get; set; }
    public int? ParentId { get; set; }
}
