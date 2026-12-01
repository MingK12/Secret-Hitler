using System.Collections.Concurrent;
using SecretHitler.Application.DTOs;
using SecretHitler.Application.Services;

namespace SecretHitler.Web.Endpoints;

public static class AuthEndpoints
{
    public const string CookieName = "sh_auth";
    private static readonly ConcurrentDictionary<string, RateBucket> RateLimits = new();

    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/api/auth/register", (HttpContext ctx, AuthRequest req, AuthApplicationService auth) =>
        {
            if (!AllowRequest(ctx))
                return Results.Json(AuthResult.Failure("error.auth_rate_limited"), statusCode: 429);

            var res = auth.Register(req.Username ?? "", req.Password ?? "");
            if (!res.Ok || res.Token is null || res.User is null)
                return Results.BadRequest(new { ok = false, errorCode = res.ErrorCode });

            SetAuthCookie(ctx, res.Token);
            return Results.Ok(new { ok = true, user = res.User });
        });

        app.MapPost("/api/auth/login", (HttpContext ctx, AuthRequest req, AuthApplicationService auth) =>
        {
            if (!AllowRequest(ctx))
                return Results.Json(AuthResult.Failure("error.auth_rate_limited"), statusCode: 429);

            var res = auth.Login(req.Username ?? "", req.Password ?? "");
            if (!res.Ok || res.Token is null || res.User is null)
                return Results.BadRequest(new { ok = false, errorCode = res.ErrorCode });

            SetAuthCookie(ctx, res.Token);
            return Results.Ok(new { ok = true, user = res.User });
        });

        app.MapPost("/api/auth/logout", (HttpContext ctx) =>
        {
            ctx.Response.Cookies.Delete(CookieName, new CookieOptions { Path = "/" });
            return Results.Ok(new { ok = true });
        });

        app.MapGet("/api/auth/me", (HttpContext ctx, AuthApplicationService auth) =>
        {
            if (!ctx.Request.Cookies.TryGetValue(CookieName, out var token))
                return Results.Ok(new { user = (AuthUserDto?)null });

            var user = auth.ValidateSession(token);
            if (user is null)
            {
                ctx.Response.Cookies.Delete(CookieName, new CookieOptions { Path = "/" });
            }
            return Results.Ok(new { user });
        });
    }

    private static void SetAuthCookie(HttpContext ctx, string token)
    {
        ctx.Response.Cookies.Append(CookieName, token, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = ctx.Request.IsHttps,
            Path = "/",
            Expires = DateTimeOffset.UtcNow.AddDays(30)
        });
    }

    private static bool AllowRequest(HttpContext ctx)
    {
        var ip = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        if (RateLimits.Count > 2000)
            RateLimits.Clear();

        var bucket = RateLimits.AddOrUpdate(
            ip,
            _ => new RateBucket(1, now),
            (_, existing) => now - existing.WindowStartMs > 60_000
                ? new RateBucket(1, now)
                : existing with { Count = existing.Count + 1 });

        return bucket.Count <= 20;
    }

    public sealed record AuthRequest(string? Username, string? Password);
    private sealed record RateBucket(int Count, long WindowStartMs);
}
