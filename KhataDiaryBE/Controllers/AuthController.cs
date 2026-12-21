using KhataDiary.Domains.Dtos;
using KhataDiary.Services;
using Microsoft.AspNetCore.Mvc;

namespace KhataDiary.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    SessionService sessionService) : ControllerBase
{
    private const string CookieName = "KhataDiary_session";

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new
            {
                message = "Username and password are required."
            });
        }

        var result = await sessionService.LoginAsync(
            request.Username,
            request.Password);

        if (result is null)
        {
            return Unauthorized(new
            {
                message = "Invalid username or password."
            });
        }

        var (token, response) = result.Value;

        Response.Cookies.Append(
            CookieName,
            token,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Path = "/",
                Expires = response.ExpiresAt,
                IsEssential = true
            });

        return Ok(response);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var token = Request.Cookies[CookieName];

        if (!string.IsNullOrWhiteSpace(token))
        {
            await sessionService.LogoutAsync(token);
        }

        Response.Cookies.Delete(
            CookieName,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Path = "/"
            });

        return Ok(new
        {
            message = "Logged out successfully."
        });
    }

    [HttpGet("me")]
    public IActionResult Me()
    {
        var user = HttpContext.Items["CurrentUser"] as CurrentUser;

        if (user is null)
            return Unauthorized();

        return Ok(user);
    }
}