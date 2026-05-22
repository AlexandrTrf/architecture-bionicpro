using System.Net;
using Bionic.Auth.Services;
using Bionic.Auth.Sessions;
using Microsoft.AspNetCore.Mvc;

namespace Bionic.Auth.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IConfiguration _config;
    private readonly PkceService _pkce;
    private readonly KeycloakClient _keycloak;
    private readonly ISessionStore _sessions;
    private readonly CryptoService _crypto;

    public AuthController(
        IConfiguration config,
        PkceService pkce,
        KeycloakClient keycloak,
        ISessionStore sessions,
        CryptoService crypto)
    {
        _config = config;
        _pkce = pkce;
        _keycloak = keycloak;
        _sessions = sessions;
        _crypto = crypto;
    }
    
    // 👇 чтобы /api/auth НЕ падал в 404 + CORS
    [HttpGet]
    public IActionResult Root()
    {
        return Unauthorized();
    }

    [HttpGet("login")]
    public IActionResult Login()
    {
        var state = Guid.NewGuid().ToString();

        Response.Cookies.Append(
            "oidc_state",
            state,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = false,
                SameSite = SameSiteMode.Lax
            });

        var redirectUri = _config["Keycloak:RedirectUri"];

        var url =
            $"{_config["Keycloak:Authority"]}/protocol/openid-connect/auth" +
            $"?client_id={_config["Keycloak:ClientId"]}" +
            $"&response_type=code" +
            $"&scope=openid" +
            $"&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
            $"&state={state}";

        return Redirect(url);
    }
    
    [HttpGet("me")]
    public IActionResult Me()
    {
        if (HttpContext.Items["AccessToken"] == null)
            return Unauthorized();

        return Ok(new { authenticated = true });
    }

    [HttpGet("callback")]
    public async Task<IActionResult> Callback(
        string code,
        string state,
        string session_state)
    {
        if (string.IsNullOrEmpty(code))
            return BadRequest("Missing code");

        var expectedState = Request.Cookies["oidc_state"];
        if (string.IsNullOrEmpty(expectedState) || state != expectedState)
            return BadRequest("Invalid state");

        var token = await _keycloak.ExchangeCodeAsync(code,"");

        if (token.IsError)
        {
            Console.WriteLine("TOKEN ERROR: " + token.Error);
            Console.WriteLine("DESC: " + token.ErrorDescription);
            Console.WriteLine("RAW: " + token.Raw);
            return BadRequest("Token exchange failed");
        }

        Console.WriteLine("ACCESS: " + token.AccessToken);
        Console.WriteLine("REFRESH: " + token.RefreshToken);

        var session = new AuthSession
        {
            SessionId = Guid.NewGuid().ToString(),
            AccessToken = token.AccessToken,
            AccessTokenExpiresAt =
                DateTime.UtcNow.AddSeconds(token.ExpiresIn),
            RefreshTokenEncrypted =
                _crypto.Protect(token.RefreshToken),
            SessionExpiresAt = DateTime.UtcNow.AddHours(8)
        };

        _sessions.Set(session);

        Response.Cookies.Append(
            "BIONIC_SESSION",
            session.SessionId,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = false,
                SameSite = SameSiteMode.Lax,
                Expires = session.SessionExpiresAt
            });

        Response.Cookies.Delete("oidc_state");

        return Redirect("http://localhost:3000");
    }
}
