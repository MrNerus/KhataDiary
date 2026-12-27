using KhataDiary.Domains.Dtos;

namespace KhataDiary.Applications.Auth;

public interface IRoleService
{
    Task<List<RoleSummaryResponseDto>> GetAllAsync(
        string companyCode,
        bool includeInactive = false,
        CancellationToken ct = default);

    Task<RoleResponseDto> GetByIdAsync(
        string companyCode,
        long id,
        CancellationToken ct = default);

    Task<RoleResponseDto> CreateAsync(
        string companyCode,
        CreateRoleDto dto,
        CancellationToken ct = default);

    Task<RoleResponseDto> UpdateAsync(
        string companyCode,
        long id,
        UpdateRoleDto dto,
        CancellationToken ct = default);

    Task DeleteAsync(
        string companyCode,
        long id,
        CancellationToken ct = default);

    Task<List<PermissionResponseDto>> GetRolePermissionsAsync(
        string companyCode,
        long roleId,
        CancellationToken ct = default);

    Task<List<PermissionResponseDto>> ReplaceRolePermissionsAsync(
        string companyCode,
        long roleId,
        long[] permissionIds,
        CancellationToken ct = default);

    Task<List<PermissionResponseDto>> AssignPermissionAsync(
        string companyCode,
        long roleId,
        long permissionId,
        CancellationToken ct = default);

    Task<List<PermissionResponseDto>> RemovePermissionAsync(
        string companyCode,
        long roleId,
        long permissionId,
        CancellationToken ct = default);

    Task<List<PermissionResponseDto>> SetAllPermissionsAsync(
        string companyCode,
        long roleId,
        CancellationToken ct = default);

    Task<List<PermissionResponseDto>> RemoveAllPermissionsAsync(
        string companyCode,
        long roleId,
        CancellationToken ct = default);

    Task<List<PermissionResponseDto>> GetAllMasterPermissionsAsync(
        bool includeInactive = false,
        CancellationToken ct = default);

    Task<PermissionResponseDto> GetMasterPermissionByIdAsync(
        long id,
        CancellationToken ct = default);
}
