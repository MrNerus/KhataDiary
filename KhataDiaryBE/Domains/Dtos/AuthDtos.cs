namespace KhataDiary.Domains.Dtos;

public sealed record LoginRequest(
    string Username,
    string Password
);

public sealed record LoginResponse(
    long UserId,
    string Username,
    string[] Roles,
    string[] Permissions,
    DateTime ExpiresAt
);

public sealed record CurrentUser(
    long UserId,
    string Username,
    int AuthzVersion,
    string[] Roles,
    string[] Permissions
);