using Bionic.Auth.Services;
using Bionic.Auth.Sessions;

namespace Bionic.Auth.Middleware;

public class SessionMiddleware
{
    private readonly RequestDelegate _next;

    public SessionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task Invoke(
        HttpContext context,
        ISessionStore store,
        KeycloakClient keycloak,
        CryptoService crypto)
    {
        var sessionId = context.Request.Cookies["BIONIC_SESSION"];
        if (sessionId == null)
        {
            await _next(context);
            return;
        }

        var session = store.Get(sessionId);
        if (session == null)
        {
            context.Response.StatusCode = 401;
            return;
        }

        if (session.AccessTokenExpired)
        {
            var refresh =
                crypto.Unprotect(session.RefreshTokenEncrypted);

            var refreshed =
                await keycloak.RefreshAsync(refresh);

            session.AccessToken = refreshed.AccessToken;
            session.AccessTokenExpiresAt =
                DateTime.UtcNow.AddSeconds(refreshed.ExpiresIn);

            session.RefreshTokenEncrypted =
                crypto.Protect(refreshed.RefreshToken);
        }

        // 🔐 SESSION ROTATION
        var newSessionId = Guid.NewGuid().ToString();
        store.Remove(sessionId);

        session.SessionId = newSessionId;
        store.Set(session);

        context.Response.Cookies.Append(
            "BIONIC_SESSION",
            newSessionId,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = session.SessionExpiresAt
            });

        context.Items["AccessToken"] = session.AccessToken;

        await _next(context);
    }
}