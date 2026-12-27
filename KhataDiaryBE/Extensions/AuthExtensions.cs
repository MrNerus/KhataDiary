using KhataDiary.Domains.Dtos;
using KhataDiary.Domains.Entities;

namespace KhataDiary.Extensions;

public static class AuthExtensions
{
    public static UserSummaryResponseDto ToUserSummaryResponse(
        this User user,
        string[] roles)
    {
        return new UserSummaryResponseDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            CompanyCode = user.CompanyCode,
            IsActive = user.IsActive,
            MustChangePassword = user.MustChangePassword,
            Roles = roles,
            CreatedAt = user.CreatedAt
        };
    }

    public static UserResponseDto ToUserResponse(
        this User user,
        IEnumerable<Role> roles,
        string[] permissions)
    {
        return new UserResponseDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            CompanyCode = user.CompanyCode,
            IsActive = user.IsActive,
            MustChangePassword = user.MustChangePassword,
            AuthzVersion = user.AuthzVersion,
            Roles = roles.Select(r => r.ToRoleSummaryResponse()).ToArray(),
            Permissions = permissions,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }

    public static RoleSummaryResponseDto ToRoleSummaryResponse(this Role role)
    {
        return new RoleSummaryResponseDto
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description,
            CompanyCode = role.CompanyCode,
            IsSystem = role.IsSystem,
            IsActive = role.IsActive,
            CreatedAt = role.CreatedAt
        };
    }

    public static RoleResponseDto ToRoleResponse(
        this Role role,
        IEnumerable<Permission> permissions)
    {
        return new RoleResponseDto
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description,
            CompanyCode = role.CompanyCode,
            IsSystem = role.IsSystem,
            IsActive = role.IsActive,
            Permissions = permissions.Select(p => p.ToPermissionResponse()).ToArray(),
            CreatedAt = role.CreatedAt,
            UpdatedAt = role.UpdatedAt
        };
    }

    public static PermissionResponseDto ToPermissionResponse(this Permission permission)
    {
        return new PermissionResponseDto
        {
            Id = permission.Id,
            Code = permission.Code,
            Name = permission.Name,
            Description = permission.Description,
            IsActive = permission.IsActive,
            CreatedAt = permission.CreatedAt,
            UpdatedAt = permission.UpdatedAt
        };
    }
}
