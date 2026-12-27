using KhataDiary.Applications.ChartOfAccounts;
using KhataDiary.Applications.Company;
using KhataDiary.Domains.Dtos;
using KhataDiary.Domains.Entities;
using KhataDiary.Domains.Enums;
using KhataDiary.Extensions;

namespace KhataDiary.Services;

public sealed class ChartOfAccountService(
    IChartOfAccountRepository repository,
    ICompanyRepository companyRepository) : IChartOfAccountService
{
    public async Task<List<ChartOfAccountResponseDto>> GetAllAsync(
        string companyCode,
        bool includeInactive = false,
        string? levelType = null,
        string? search = null,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);

        AccountLevelType? parsedLevelType = null;
        if (!string.IsNullOrWhiteSpace(levelType))
            parsedLevelType = ParseLevelType(levelType);

        var accounts = await repository.GetAllByCompanyAsync(
            company.Id,
            includeInactive,
            parsedLevelType,
            search,
            ct);

        return accounts.Select(a => a.ToResponse()).ToList();
    }

    public async Task<List<ChartOfAccountTreeNodeDto>> GetTreeAsync(
        string companyCode,
        bool includeInactive = false,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        var accounts = await repository.GetAllByCompanyAsync(company.Id, includeInactive, ct: ct);

        return accounts.ToTree();
    }

    public async Task<ChartOfAccountResponseDto> GetByIdAsync(
        string companyCode,
        int id,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        var account = await repository.GetByIdAsync(company.Id, id, ct: ct)
            ?? throw new KeyNotFoundException("Account not found.");

        return account.ToResponse();
    }

    public async Task<List<ChartOfAccountResponseDto>> GetChildrenAsync(
        string companyCode,
        int parentId,
        bool includeInactive = false,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        _ = await repository.GetByIdAsync(company.Id, parentId, ct: ct)
            ?? throw new KeyNotFoundException("Parent account not found.");

        var children = await repository.GetByParentIdAsync(company.Id, parentId, includeInactive, ct);
        return children.Select(a => a.ToResponse()).ToList();
    }

    public async Task<ChartOfAccountResponseDto> CreateAsync(
        string companyCode,
        CreateChartOfAccountDto dto,
        CancellationToken ct = default)
    {
        var name = ValidateAndCleanName(dto.Name);
        var levelType = ParseLevelType(dto.LevelType);

        if (levelType is not (AccountLevelType.Group or AccountLevelType.Ledger))
        {
            throw new ArgumentException(
                "Only 'Group' or 'Ledger' accounts can be created. 'AccountHead', 'SubHeading', and 'AccountType' are system generated.");
        }

        var defaultOpeningOn = ValidateDefaultOpeningOn(levelType, dto.DefaultOpeningOn, requiredForLedger: true);

        var company = await GetCompanyOrThrowAsync(companyCode, ct);

        var parent = await repository.GetByIdAsync(company.Id, dto.ParentId, ct: ct)
            ?? throw new KeyNotFoundException("Parent account not found.");

        EnsureValidParentForUserAccount(parent);

        var account = new ChartOfAccount
        {
            CompanyId = company.Id,
            CompanyCode = company.CompanyCode,
            Name = name,
            Code = Clean(dto.Code),
            LevelType = levelType,
            Description = Clean(dto.Description),
            IsActive = dto.IsActive,
            IsSystem = false,
            DefaultOpeningOn = defaultOpeningOn,
            ParentId = parent.Id
        };

        var newId = await repository.CreateAsync(account, parent, ct);
        var created = await repository.GetByIdAsync(company.Id, newId, ct: ct)
            ?? throw new KeyNotFoundException("Account not found.");

        return created.ToResponse();
    }

    public async Task<ChartOfAccountResponseDto> UpdateAsync(
        string companyCode,
        int id,
        UpdateChartOfAccountDto dto,
        CancellationToken ct = default)
    {
        var name = ValidateAndCleanName(dto.Name);
        var company = await GetCompanyOrThrowAsync(companyCode, ct);

        var existing = await repository.GetByIdAsync(company.Id, id, ct: ct)
            ?? throw new KeyNotFoundException("Account not found.");

        if (existing.IsSystem)
        {
            if (!dto.IsActive)
                throw new InvalidOperationException("System accounts cannot be deactivated.");

            if (!string.Equals(name, existing.Name, StringComparison.Ordinal))
                throw new InvalidOperationException("System accounts cannot be renamed.");

            if (dto.ParentId.HasValue && dto.ParentId.Value != existing.ParentId)
                throw new InvalidOperationException("System accounts cannot be moved.");
        }

        DefaultOpeningOn? defaultOpeningOn;
        if (existing.LevelType == AccountLevelType.Ledger)
        {
            if (existing.IsSystem)
            {
                if (!string.IsNullOrWhiteSpace(dto.DefaultOpeningOn))
                {
                    var requestedOpening = ParseDefaultOpeningOn(dto.DefaultOpeningOn);
                    if (requestedOpening != existing.DefaultOpeningOn)
                        throw new InvalidOperationException(
                            "Default opening side of system ledgers cannot be changed.");
                }

                defaultOpeningOn = existing.DefaultOpeningOn;
            }
            else
            {
                defaultOpeningOn = ValidateDefaultOpeningOn(
                    existing.LevelType, dto.DefaultOpeningOn, requiredForLedger: true);
            }
        }
        else
        {
            defaultOpeningOn = ValidateDefaultOpeningOn(
                existing.LevelType, dto.DefaultOpeningOn, requiredForLedger: false);
        }

        var oldPathById = existing.PathById;
        var oldPathByName = existing.PathByName;
        var newPathById = oldPathById;
        var newPathByName = oldPathByName;

        // Deactivating a group requires no active children
        if (existing.IsActive && !dto.IsActive)
        {
            if (await repository.HasActiveChildrenAsync(company.Id, existing.Id, ct))
                throw new InvalidOperationException(
                    "Cannot deactivate an account that has active child accounts.");
        }

        var targetParentId = dto.ParentId ?? existing.ParentId;
        var isMoving = targetParentId != existing.ParentId;
        var isRenaming = !string.Equals(name, existing.Name, StringComparison.Ordinal);

        if (isMoving)
        {
            if (!targetParentId.HasValue)
                throw new ArgumentException("Parent account is required for Group and Ledger accounts.");

            var newParent = await repository.GetByIdAsync(company.Id, targetParentId.Value, ct: ct)
                ?? throw new KeyNotFoundException("Target parent account not found.");

            EnsureValidParentForUserAccount(newParent);
            EnsureNoCycle(existing, newParent);

            existing.ParentId = newParent.Id;
            newPathById = $"{newParent.PathById}{ChartOfAccountConstants.PathSeparator}{existing.Id}";
            newPathByName = $"{newParent.PathByName}{ChartOfAccountConstants.PathSeparator}{name}";
        }
        else
        {
            // Reactivating requires the current parent to be active
            if (!existing.IsActive && dto.IsActive && existing.ParentId.HasValue)
            {
                var currentParent = await repository.GetByIdAsync(company.Id, existing.ParentId.Value, ct: ct)
                    ?? throw new KeyNotFoundException("Parent account not found.");

                if (!currentParent.IsActive)
                    throw new InvalidOperationException(
                        "Cannot activate an account whose parent account is inactive.");
            }

            if (isRenaming)
            {
                if (existing.ParentId.HasValue)
                {
                    var currentParent = await repository.GetByIdAsync(company.Id, existing.ParentId.Value, ct: ct)
                        ?? throw new KeyNotFoundException("Parent account not found.");

                    newPathByName = $"{currentParent.PathByName}{ChartOfAccountConstants.PathSeparator}{name}";
                }
                else
                {
                    newPathByName = name;
                }
            }
        }

        existing.Name = name;
        existing.Code = Clean(dto.Code);
        existing.Description = Clean(dto.Description);
        existing.IsActive = dto.IsActive;
        existing.DefaultOpeningOn = defaultOpeningOn;

        await repository.UpdateAsync(
            existing,
            oldPathById,
            oldPathByName,
            newPathById,
            newPathByName,
            ct);

        var updated = await repository.GetByIdAsync(company.Id, id, ct: ct)
            ?? throw new KeyNotFoundException("Account not found.");

        return updated.ToResponse();
    }

    public async Task DeleteAsync(
        string companyCode,
        int id,
        CancellationToken ct = default)
    {
        var company = await GetCompanyOrThrowAsync(companyCode, ct);
        var existing = await repository.GetByIdAsync(company.Id, id, ct: ct)
            ?? throw new KeyNotFoundException("Account not found.");

        if (existing.IsSystem)
            throw new InvalidOperationException("System accounts cannot be deleted.");

        if (await repository.HasNonDeletedChildrenAsync(company.Id, id, ct))
            throw new InvalidOperationException(
                "Cannot delete an account that has child accounts.");

        await repository.SoftDeleteAsync(company.Id, id, ct);
    }

    private static string ValidateAndCleanName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Account name is required.");

        var trimmed = name.Trim();

        if (trimmed.Contains(ChartOfAccountConstants.PathSeparator, StringComparison.Ordinal))
            throw new ArgumentException(
                $"Account name cannot contain '{ChartOfAccountConstants.PathSeparator}'.");

        return trimmed;
    }

    private static AccountLevelType ParseLevelType(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            !Enum.TryParse<AccountLevelType>(value.Trim(), ignoreCase: true, out var levelType) ||
            !Enum.IsDefined(levelType))
        {
            throw new ArgumentException(
                "Invalid level type. Allowed values: AccountHead, SubHeading, AccountType, Group, Ledger.");
        }

        return levelType;
    }

    private static DefaultOpeningOn ParseDefaultOpeningOn(string value)
    {
        if (!Enum.TryParse<DefaultOpeningOn>(value.Trim(), ignoreCase: true, out var side) ||
            !Enum.IsDefined(side))
        {
            throw new ArgumentException(
                "Invalid default opening on value. Allowed values: Debit, Credit.");
        }

        return side;
    }

    private static DefaultOpeningOn? ValidateDefaultOpeningOn(
        AccountLevelType levelType,
        string? rawValue,
        bool requiredForLedger)
    {
        if (levelType == AccountLevelType.Ledger)
        {
            if (string.IsNullOrWhiteSpace(rawValue))
            {
                if (requiredForLedger)
                    throw new ArgumentException(
                        "Default opening on ('Debit' or 'Credit') is required for Ledger accounts.");
                return null;
            }

            return ParseDefaultOpeningOn(rawValue);
        }

        if (!string.IsNullOrWhiteSpace(rawValue))
        {
            throw new ArgumentException(
                "Default opening on is only applicable for Ledger accounts.");
        }

        return null;
    }

    private static void EnsureValidParentForUserAccount(ChartOfAccount parent)
    {
        if (!parent.IsActive)
            throw new InvalidOperationException("Cannot attach an account under an inactive parent.");

        if (parent.LevelType is not (AccountLevelType.AccountType or AccountLevelType.Group))
        {
            throw new ArgumentException(
                "Groups and Ledgers can only be placed under an AccountType or another Group.");
        }
    }

    private static void EnsureNoCycle(ChartOfAccount account, ChartOfAccount targetParent)
    {
        if (targetParent.Id == account.Id)
            throw new InvalidOperationException("An account cannot be its own parent.");

        var descendantPrefix = $"{account.PathById}{ChartOfAccountConstants.PathSeparator}";
        if (targetParent.PathById.StartsWith(descendantPrefix, StringComparison.Ordinal))
            throw new InvalidOperationException(
                "Cannot move a group under one of its own descendants.");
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
