using KhataDiary.Domains.Dtos;

namespace KhataDiary.Extensions;

public static class PermissionExtensions
{
    public static CurrentUser? GetCurrentUser(
        this HttpContext context)
    {
        return context.Items["CurrentUser"] as CurrentUser;
    }

    public static bool HasPermission(
        this HttpContext context,
        string permission)
    {
        var user = context.GetCurrentUser();

        return user?.Permissions.Contains(
            permission,
            StringComparer.OrdinalIgnoreCase
        ) == true;
    }
}
