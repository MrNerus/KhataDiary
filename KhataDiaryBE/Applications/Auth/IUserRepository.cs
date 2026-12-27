using KhataDiary.Domains.Entities;

namespace KhataDiary.Applications.Auth;

public interface IUserRepository
{
    Task<List<User>> GetAllByCompanyAsync(
        string companyId,
        bool includeInactive = false,
        CancellationToken ct = default);

    Task<User?> GetByIdAsync(
        string companyId,
        long id,
        bool includeDeleted = false,
        CancellationToken ct = default);

    Task<long> CreateAsync(
        User user,
        long[] roleIds,
        CancellationToken ct = default);

    Task UpdateAsync(
        User user,
        bool revokeAuthz,
        CancellationToken ct = default);

    Task SoftDeleteAsync(
        string companyId,
        long id,
        CancellationToken ct = default);

    Task<List<Role>> GetUserRolesAsync(
        string companyId,
        long userId,
        CancellationToken ct = default);

    Task<Dictionary<long, string[]>> GetRoleNamesMapByUserIdsAsync(
        string companyId,
        long[] userIds,
        CancellationToken ct = default);

    Task<string[]> GetUserPermissionsAsync(
        string companyId,
        long userId,
        CancellationToken ct = default);

    Task ReplaceUserRolesAsync(
        string companyId,
        long userId,
        long[] roleIds,
        CancellationToken ct = default);

    Task AssignRoleAsync(
        string companyId,
        long userId,
        long roleId,
        CancellationToken ct = default);

    Task RemoveRoleAsync(
        string companyId,
        long userId,
        long roleId,
        CancellationToken ct = default);
}
