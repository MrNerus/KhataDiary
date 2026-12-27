using KhataDiary.Applications.Auth;
using KhataDiary.Applications.Company;
using KhataDiary.Domains.Dtos;
using KhataDiary.Domains.Entities;
using KhataDiary.Extensions;

namespace KhataDiary.Services;

public sealed class RoleService(
    IRoleRepository roleRepository,
    ICompanyRepository companyRepository) : IRoleService
{
    public async Task<List<RoleSummaryResponseDto>> GetAllAsync(
        string companyCode,
        bool includeInactive = false,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        var roles = await roleRepository.GetAllByCompanyAsync(company.Id, includeInactive, ct);

        return roles.Select(r => r.ToRoleSummaryResponse()).ToList();
    }

    public async Task<RoleResponseDto> GetByIdAsync(
        string companyCode,
        long id,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        return await BuildRoleResponseAsync(company.Id, id, ct);
    }

    public async Task<RoleResponseDto> CreateAsync(
        string companyCode,
        CreateRoleDto dto,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new ArgumentException("Role name is required.");

        var company = await GetCompanyOrThrowAsync(companyCode, ct);

        var role = new Role
        {
            Name = dto.Name.Trim(),
            Description = Clean(dto.Description),
            CompanyId = company.Id,
            CompanyCode = company.CompanyCode,
            IsSystem = false,
            IsActive = dto.IsActive
        };

        var roleId = await roleRepository.CreateAsync(role, dto.PermissionIds ?? [], ct);
        return await BuildRoleResponseAsync(company.Id, roleId, ct);
    }

    public async Task<RoleResponseDto> UpdateAsync(
        string companyCode,
        long id,
        UpdateRoleDto dto,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new ArgumentException("Role name is required.");

        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        var existing = await roleRepository.GetByIdAsync(company.Id, id, ct: ct)
            ?? throw new KeyNotFoundException("Role not found.");

        if (existing.IsSystem && !dto.IsActive)
            throw new InvalidOperationException("System roles cannot be deactivated.");

        var activeChanged = existing.IsActive != dto.IsActive;

        existing.Name = dto.Name.Trim();
        existing.Description = Clean(dto.Description);
        existing.IsActive = dto.IsActive;

        await roleRepository.UpdateAsync(existing, bumpAuthzVersion: activeChanged, ct);
        return await BuildRoleResponseAsync(company.Id, id, ct);
    }

    public async Task DeleteAsync(
        string companyCode,
        long id,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        var existing = await roleRepository.GetByIdAsync(company.Id, id, ct: ct)
            ?? throw new KeyNotFoundException("Role not found.");

        if (existing.IsSystem)
            throw new InvalidOperationException("System roles cannot be deleted.");

        await roleRepository.SoftDeleteAsync(company.Id, id, ct);
    }

    public async Task<List<PermissionResponseDto>> GetRolePermissionsAsync(
        string companyCode,
        long roleId,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        _ = await roleRepository.GetByIdAsync(company.Id, roleId, ct: ct)
            ?? throw new KeyNotFoundException("Role not found.");

        var permissions = await roleRepository.GetRolePermissionsAsync(company.Id, roleId, ct);
        return permissions.Select(p => p.ToPermissionResponse()).ToList();
    }

    public async Task<List<PermissionResponseDto>> ReplaceRolePermissionsAsync(
        string companyCode,
        long roleId,
        long[] permissionIds,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        await roleRepository.ReplaceRolePermissionsAsync(company.Id, roleId, permissionIds ?? [], ct);

        var permissions = await roleRepository.GetRolePermissionsAsync(company.Id, roleId, ct);
        return permissions.Select(p => p.ToPermissionResponse()).ToList();
    }

    public async Task<List<PermissionResponseDto>> AssignPermissionAsync(
        string companyCode,
        long roleId,
        long permissionId,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        await roleRepository.AssignPermissionAsync(company.Id, roleId, permissionId, ct);

        var permissions = await roleRepository.GetRolePermissionsAsync(company.Id, roleId, ct);
        return permissions.Select(p => p.ToPermissionResponse()).ToList();
    }

    public async Task<List<PermissionResponseDto>> RemovePermissionAsync(
        string companyCode,
        long roleId,
        long permissionId,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        await roleRepository.RemovePermissionAsync(company.Id, roleId, permissionId, ct);

        var permissions = await roleRepository.GetRolePermissionsAsync(company.Id, roleId, ct);
        return permissions.Select(p => p.ToPermissionResponse()).ToList();
    }

    public async Task<List<PermissionResponseDto>> SetAllPermissionsAsync(
        string companyCode,
        long roleId,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        await roleRepository.SetAllPermissionsAsync(company.Id, roleId, ct);

        var permissions = await roleRepository.GetRolePermissionsAsync(company.Id, roleId, ct);
        return permissions.Select(p => p.ToPermissionResponse()).ToList();
    }

    public async Task<List<PermissionResponseDto>> RemoveAllPermissionsAsync(
        string companyCode,
        long roleId,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        await roleRepository.RemoveAllPermissionsAsync(company.Id, roleId, ct);

        var permissions = await roleRepository.GetRolePermissionsAsync(company.Id, roleId, ct);
        return permissions.Select(p => p.ToPermissionResponse()).ToList();
    }

    public async Task<List<PermissionResponseDto>> GetAllMasterPermissionsAsync(
        bool includeInactive = false,
        CancellationToken ct = default)
    {
        var permissions = await roleRepository.GetAllPermissionsAsync(includeInactive, ct);
        return permissions.Select(p => p.ToPermissionResponse()).ToList();
    }

    public async Task<PermissionResponseDto> GetMasterPermissionByIdAsync(
        long id,
        CancellationToken ct = default)
    {
        var permission = await roleRepository.GetPermissionByIdAsync(id, ct)
            ?? throw new KeyNotFoundException("Permission not found.");

        return permission.ToPermissionResponse();
    }

    private async Task<RoleResponseDto> BuildRoleResponseAsync(
        string companyId,
        long roleId,
        CancellationToken ct)
    {
        var role = await roleRepository.GetByIdAsync(companyId, roleId, ct: ct)
            ?? throw new KeyNotFoundException("Role not found.");

        var permissions = await roleRepository.GetRolePermissionsAsync(companyId, roleId, ct);
        return role.ToRoleResponse(permissions);
    }

    private async Task<Company> GetCompanyOrThrowAsync(
        string companyCode,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(companyCode))
            throw new ArgumentException("Company code is required.");

        return await companyRepository.GetByCompanyCodeAsync(companyCode.Trim(), ct)
            ?? throw new KeyNotFoundException("Company not found.");
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
