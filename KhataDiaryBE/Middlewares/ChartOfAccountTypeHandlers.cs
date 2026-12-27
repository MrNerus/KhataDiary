using Dapper;
using KhataDiary.Domains.Enums;
using System.Data;

namespace KhataDiary.Middlewares;

public sealed class AccountLevelTypeHandler
    : SqlMapper.TypeHandler<AccountLevelType>
{
    public override void SetValue(
        IDbDataParameter parameter,
        AccountLevelType value)
    {
        parameter.Value = value.ToString();
    }

    public override AccountLevelType Parse(object value)
    {
        return Enum.Parse<AccountLevelType>(
            value.ToString()!,
            ignoreCase: true);
    }
}

public sealed class DefaultOpeningOnHandler
    : SqlMapper.TypeHandler<DefaultOpeningOn>
{
    public override void SetValue(
        IDbDataParameter parameter,
        DefaultOpeningOn value)
    {
        parameter.Value = value.ToString();
    }

    public override DefaultOpeningOn Parse(object value)
    {
        return Enum.Parse<DefaultOpeningOn>(
            value.ToString()!,
            ignoreCase: true);
    }
}
