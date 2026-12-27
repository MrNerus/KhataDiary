namespace KhataDiary.Domains.Entities;

public sealed class User
{
    public long Id { get; set; }

    public string Username { get; set; } = "";
    public string? Email { get; set; }
    public string CompanyId { get; set; } = "";
    public string CompanyCode { get; set; } = "";

    public string PasswordHash { get; set; } = "";

    public bool IsActive { get; set; }
    public bool MustChangePassword { get; set; }

    public int AuthzVersion { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public sealed class Role
{
    public long Id { get; set; }

    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string CompanyId { get; set; } = "";
    public string CompanyCode { get; set; } = "";

    public bool IsSystem { get; set; }
    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public sealed class Permission
{
    public long Id { get; set; }

    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public sealed class UserRole
{
    public long UserId { get; set; }
    public long RoleId { get; set; }

    public DateTime AssignedAt { get; set; }
}

public sealed class RolePermission
{
    public long RoleId { get; set; }
    public long PermissionId { get; set; }
}

public sealed class UserSession
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public string TokenHash { get; set; } = "";

    public int AuthzVersion { get; set; }

    public DateTime ExpiresAt { get; set; }
    public DateTime LastUsedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}