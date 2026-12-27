namespace KhataDiary.Domains.Dtos;

public sealed record LoginRequest(
    string Username,
    string Password
);

public sealed record LoginResponse(
    long UserId,
    string Username,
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

public class CreateUserDto
{
    public required string Username { get; set; }
    public string? Email { get; set; }
    public required string CompanyCode { get; set; }
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; } = true;
    public string[] Roles { get; set; } = Array.Empty<string>();
    public string[] Permissions { get; set; } = Array.Empty<string>();
}

public sealed class UserDto: CreateUserDto
{
    public long Id { get; set; }
    public int AuthzVersion { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreateRoleDto
{
    public required string Name { get; set; }
    public string? Description { get; set; }
    public required string CompanyCode { get; set; }
    public bool IsSystem { get; set; } = false;
    public bool IsActive { get; set; } = true;
}

public sealed class RoleDto: CreateRoleDto
{
    public long Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed record AssignRoleToUserDto
{
    public long UserId { get; set; }
    public long RoleId { get; set; }
}

public sealed record AssignPermissionToRoleDto
{
    public long RoleId { get; set; }
    public long[] PermissionIds { get; set; } = Array.Empty<long>();
}