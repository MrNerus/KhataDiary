using KhataDiary.Services;

namespace KhataDiary.Middlewares;

public sealed class SessionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        SessionService sessionService)
    {
        // Login and other public endpoints don't require authentication.
        if (context.Request.Path.StartsWithSegments("/api/auth/login"))
        {
            await next(context);
            return;
        }

        var token = context.Request.Cookies["KhataDiary_session"];

        if (string.IsNullOrWhiteSpace(token))
        {
            context.Response.StatusCode = 401;
            return;
        }

        var user = await sessionService.ValidateAsync(token);

        if (user is null)
        {
            context.Response.Cookies.Delete("KhataDiary_session");
            context.Response.StatusCode = 401;
            return;
        }

        context.Items["CurrentUser"] = user;

        await next(context);
    }
}
