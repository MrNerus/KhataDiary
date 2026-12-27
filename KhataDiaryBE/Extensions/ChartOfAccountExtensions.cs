using KhataDiary.Domains.Dtos;
using KhataDiary.Domains.Entities;

namespace KhataDiary.Extensions;

public static class ChartOfAccountExtensions
{
    public static ChartOfAccountResponseDto ToResponse(this ChartOfAccount account)
    {
        return new ChartOfAccountResponseDto
        {
            Id = account.Id,
            CompanyCode = account.CompanyCode,
            Name = account.Name,
            Code = account.Code,
            LevelType = account.LevelType.ToString(),
            Description = account.Description,
            IsActive = account.IsActive,
            IsSystem = account.IsSystem,
            DefaultOpeningOn = account.DefaultOpeningOn?.ToString(),
            ParentId = account.ParentId,
            PathById = account.PathById,
            PathByName = account.PathByName,
            CreatedAt = account.CreatedAt,
            UpdatedAt = account.UpdatedAt
        };
    }

    public static ChartOfAccountTreeNodeDto ToTreeNode(this ChartOfAccount account)
    {
        return new ChartOfAccountTreeNodeDto
        {
            Id = account.Id,
            CompanyCode = account.CompanyCode,
            Name = account.Name,
            Code = account.Code,
            LevelType = account.LevelType.ToString(),
            Description = account.Description,
            IsActive = account.IsActive,
            IsSystem = account.IsSystem,
            DefaultOpeningOn = account.DefaultOpeningOn?.ToString(),
            ParentId = account.ParentId,
            PathById = account.PathById,
            PathByName = account.PathByName
        };
    }

    public static List<ChartOfAccountTreeNodeDto> ToTree(this IEnumerable<ChartOfAccount> accounts)
    {
        var nodes = accounts
            .Select(a => a.ToTreeNode())
            .ToDictionary(n => n.Id);

        var roots = new List<ChartOfAccountTreeNodeDto>();

        foreach (var node in nodes.Values)
        {
            if (node.ParentId.HasValue && nodes.TryGetValue(node.ParentId.Value, out var parent))
            {
                parent.Children.Add(node);
            }
            else
            {
                roots.Add(node);
            }
        }

        return roots;
    }
}
