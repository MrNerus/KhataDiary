using Dapper;
using KhataDiary.Domains.Enums;
using System.Data;

namespace KhataDiary.Middlewares;

public sealed class AccountCodeModeHandler
    : SqlMapper.TypeHandler<AccountCodeMode>
{
    public override void SetValue(
        IDbDataParameter parameter,
        AccountCodeMode value)
    {
        parameter.Value = value.ToString();
    }

    public override AccountCodeMode Parse(object value)
    {
        return Enum.Parse<AccountCodeMode>(
            value.ToString()!,
            true);
    }
}