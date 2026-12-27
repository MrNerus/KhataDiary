using KhataDiary.Domains.Entities;

namespace KhataDiary.Applications.Auth;

public interface IRoleRepository
{
    Task<List<Role>> GetAllByCompanyAsync(
        string companyId,
        bool includeInactive = false,
        CancellationToken ct = default);

    Task<Role?> GetByIdAsync(
        string companyId,
        long id,
        bool includeDeleted = false,
        CancellationToken ct = default);

    Task<long> CreateAsync(
        Role role,
        long[] permissionIds,
        CancellationToken ct = default);

    Task UpdateAsync(
        Role role,
        bool bumpAuthzVersion,
        CancellationToken ct = default);

    Task SoftDeleteAsync(
        string companyId,
        long id,
        CancellationToken ct = default);

    Task<List<Permission>> GetRolePermissionsAsync(
        string companyId,
        long roleId,
        CancellationToken ct = default);

    Task ReplaceRolePermissionsAsync(
        string companyId,
        long roleId,
        long[] permissionIds,
        CancellationToken ct = default);

    Task AssignPermissionAsync(
        string companyId,
        long roleId,
        long permissionId,
        CancellationToken ct = default);

    Task RemovePermissionAsync(
        string companyId,
        long roleId,
        long permissionId,
        CancellationToken ct = default);

    Task SetAllPermissionsAsync(
        string companyId,
        long roleId,
        CancellationToken ct = default);

    Task RemoveAllPermissionsAsync(
        string companyId,
        long roleId,
        CancellationToken ct = default);

    Task<List<Permission>> GetAllPermissionsAsync(
        bool includeInactive = false,
        CancellationToken ct = default);

    Task<Permission?> GetPermissionByIdAsync(
        long id,
        CancellationToken ct = default);
}
