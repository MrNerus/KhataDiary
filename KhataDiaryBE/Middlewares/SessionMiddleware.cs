using KhataDiary.Services;

namespace KhataDiary.Middlewares;

public sealed class SessionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        SessionService sessionService)
    {
        // Login doesn't require authentication.
        if (context.Request.Path.StartsWithSegments("/api/auth/login"))
        {
            await next(context);
            return;
        }

        // Allow bootstrapping the very first company before any user exists.
        if (HttpMethods.IsPost(context.Request.Method) &&
            context.Request.Path.Equals("/api/company/setup", StringComparison.OrdinalIgnoreCase) &&
            string.IsNullOrWhiteSpace(context.Request.Cookies["KhataDiary_session"]) &&
            !await sessionService.HasAnyCompanyAsync(context.RequestAborted))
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
