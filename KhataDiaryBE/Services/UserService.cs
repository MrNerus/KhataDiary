using KhataDiary.Applications.Auth;
using KhataDiary.Applications.Company;
using KhataDiary.Domains.Dtos;
using KhataDiary.Domains.Entities;
using KhataDiary.Extensions;
using Microsoft.AspNetCore.Identity;

namespace KhataDiary.Services;

public sealed class UserService(
    IUserRepository userRepository,
    ICompanyRepository companyRepository) : IUserService
{
    private readonly PasswordHasher<object> _passwordHasher = new();

    public async Task<List<UserSummaryResponseDto>> GetAllAsync(
        string companyCode,
        bool includeInactive = false,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        var users = await userRepository.GetAllByCompanyAsync(company.Id, includeInactive, ct);

        if (users.Count == 0)
            return [];

        var roleMap = await userRepository.GetRoleNamesMapByUserIdsAsync(
            company.Id,
            users.Select(u => u.Id).ToArray(),
            ct);

        return users
            .Select(u => u.ToUserSummaryResponse(roleMap.GetValueOrDefault(u.Id, [])))
            .ToList();
    }

    public async Task<UserResponseDto> GetByIdAsync(
        string companyCode,
        long id,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        return await BuildUserResponseAsync(company.Id, id, ct);
    }

    public async Task<UserResponseDto> CreateAsync(
        string companyCode,
        CreateUserDto dto,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Username))
            throw new ArgumentException("Username is required.");

        if (string.IsNullOrWhiteSpace(dto.Password))
            throw new ArgumentException("Password is required.");

        var company = await GetCompanyOrThrowAsync(companyCode, ct);

        var user = new User
        {
            Username = dto.Username.Trim(),
            Email = Clean(dto.Email),
            CompanyId = company.Id,
            CompanyCode = company.CompanyCode,
            PasswordHash = _passwordHasher.HashPassword(new object(), dto.Password),
            IsActive = dto.IsActive,
            MustChangePassword = dto.MustChangePassword
        };

        var userId = await userRepository.CreateAsync(user, dto.RoleIds ?? [], ct);
        return await BuildUserResponseAsync(company.Id, userId, ct);
    }

    public async Task<UserResponseDto> UpdateAsync(
        string companyCode,
        long id,
        UpdateUserDto dto,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Username))
            throw new ArgumentException("Username is required.");

        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        var existing = await userRepository.GetByIdAsync(company.Id, id, ct: ct)
            ?? throw new KeyNotFoundException("User not found.");

        var passwordChanged = !string.IsNullOrWhiteSpace(dto.Password);
        var activeChanged = existing.IsActive != dto.IsActive;

        existing.Username = dto.Username.Trim();
        existing.Email = Clean(dto.Email);
        existing.IsActive = dto.IsActive;
        existing.MustChangePassword = dto.MustChangePassword;

        if (passwordChanged)
            existing.PasswordHash = _passwordHasher.HashPassword(new object(), dto.Password!);

        await userRepository.UpdateAsync(existing, revokeAuthz: passwordChanged || activeChanged, ct);
        return await BuildUserResponseAsync(company.Id, id, ct);
    }

    public async Task DeleteAsync(
        string companyCode,
        long id,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        await userRepository.SoftDeleteAsync(company.Id, id, ct);
    }

    public async Task<List<RoleSummaryResponseDto>> GetUserRolesAsync(
        string companyCode,
        long userId,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        _ = await userRepository.GetByIdAsync(company.Id, userId, ct: ct)
            ?? throw new KeyNotFoundException("User not found.");

        var roles = await userRepository.GetUserRolesAsync(company.Id, userId, ct);
        return roles.Select(r => r.ToRoleSummaryResponse()).ToList();
    }

    public async Task<List<RoleSummaryResponseDto>> ReplaceUserRolesAsync(
        string companyCode,
        long userId,
        long[] roleIds,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        await userRepository.ReplaceUserRolesAsync(company.Id, userId, roleIds ?? [], ct);

        var roles = await userRepository.GetUserRolesAsync(company.Id, userId, ct);
        return roles.Select(r => r.ToRoleSummaryResponse()).ToList();
    }

    public async Task<List<RoleSummaryResponseDto>> AssignRoleAsync(
        string companyCode,
        long userId,
        long roleId,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        await userRepository.AssignRoleAsync(company.Id, userId, roleId, ct);

        var roles = await userRepository.GetUserRolesAsync(company.Id, userId, ct);
        return roles.Select(r => r.ToRoleSummaryResponse()).ToList();
    }

    public async Task<List<RoleSummaryResponseDto>> RemoveRoleAsync(
        string companyCode,
        long userId,
        long roleId,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        await userRepository.RemoveRoleAsync(company.Id, userId, roleId, ct);

        var roles = await userRepository.GetUserRolesAsync(company.Id, userId, ct);
        return roles.Select(r => r.ToRoleSummaryResponse()).ToList();
    }

    private async Task<UserResponseDto> BuildUserResponseAsync(
        string companyId,
        long userId,
        CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(companyId, userId, ct: ct)
            ?? throw new KeyNotFoundException("User not found.");

        var roles = await userRepository.GetUserRolesAsync(companyId, userId, ct);
        var permissions = await userRepository.GetUserPermissionsAsync(companyId, userId, ct);

        return user.ToUserResponse(roles, permissions);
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
