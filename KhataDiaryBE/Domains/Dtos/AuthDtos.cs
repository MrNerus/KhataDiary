namespace KhataDiary.Domains.Dtos;

public sealed record LoginRequest(
    string CompanyCode,
    string Username,
    string Password
);

public sealed record LoginResponse(
    long UserId,
    string Username,
    string CompanyCode,
    string[] Roles,
    string[] Permissions,
    DateTime ExpiresAt
);

public sealed record CurrentUser(
    long UserId,
    string Username,
    string CompanyCode,
    int AuthzVersion,
    string[] Roles,
    string[] Permissions
);

public sealed class CreateUserDto
{
    public required string Username { get; set; }
    public string? Email { get; set; }
    public required string Password { get; set; }
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; } = true;
    public long[] RoleIds { get; set; } = [];
}

public sealed class UpdateUserDto
{
    public required string Username { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; }
}

public sealed class UserSummaryResponseDto
{
    public long Id { get; set; }
    public string Username { get; set; } = "";
    public string? Email { get; set; }
    public string CompanyCode { get; set; } = "";
    public bool IsActive { get; set; }
    public bool MustChangePassword { get; set; }
    public string[] Roles { get; set; } = [];
    public DateTime CreatedAt { get; set; }
}

public sealed class UserResponseDto
{
    public long Id { get; set; }
    public string Username { get; set; } = "";
    public string? Email { get; set; }
    public string CompanyCode { get; set; } = "";
    public bool IsActive { get; set; }
    public bool MustChangePassword { get; set; }
    public int AuthzVersion { get; set; }
    public RoleSummaryResponseDto[] Roles { get; set; } = [];
    public string[] Permissions { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class CreateRoleDto
{
    public required string Name { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public long[] PermissionIds { get; set; } = [];
}

public sealed class UpdateRoleDto
{
    public required string Name { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class RoleSummaryResponseDto
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string CompanyCode { get; set; } = "";
    public bool IsSystem { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class RoleResponseDto
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string CompanyCode { get; set; } = "";
    public bool IsSystem { get; set; }
    public bool IsActive { get; set; }
    public PermissionResponseDto[] Permissions { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class PermissionResponseDto
{
    public long Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class AssignRolesToUserDto
{
    public long[] RoleIds { get; set; } = [];
}

public sealed class AssignPermissionsToRoleDto
{
    public long[] PermissionIds { get; set; } = [];
}
