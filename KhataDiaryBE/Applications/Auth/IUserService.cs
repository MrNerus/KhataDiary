using KhataDiary.Domains.Dtos;

namespace KhataDiary.Applications.Auth;

public interface IUserService
{
    Task<List<UserSummaryResponseDto>> GetAllAsync(
        string companyCode,
        bool includeInactive = false,
        CancellationToken ct = default);

    Task<UserResponseDto> GetByIdAsync(
        string companyCode,
        long id,
        CancellationToken ct = default);

    Task<UserResponseDto> CreateAsync(
        string companyCode,
        CreateUserDto dto,
        CancellationToken ct = default);

    Task<UserResponseDto> UpdateAsync(
        string companyCode,
        long id,
        UpdateUserDto dto,
        CancellationToken ct = default);

    Task DeleteAsync(
        string companyCode,
        long id,
        CancellationToken ct = default);

    Task<List<RoleSummaryResponseDto>> GetUserRolesAsync(
        string companyCode,
        long userId,
        CancellationToken ct = default);

    Task<List<RoleSummaryResponseDto>> ReplaceUserRolesAsync(
        string companyCode,
        long userId,
        long[] roleIds,
        CancellationToken ct = default);

    Task<List<RoleSummaryResponseDto>> AssignRoleAsync(
        string companyCode,
        long userId,
        long roleId,
        CancellationToken ct = default);

    Task<List<RoleSummaryResponseDto>> RemoveRoleAsync(
        string companyCode,
        long userId,
        long roleId,
        CancellationToken ct = default);
}
