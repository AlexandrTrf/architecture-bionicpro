using Duende.IdentityModel.Client;

namespace Bionic.Auth.Services;

public class KeycloakClient
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public KeycloakClient(HttpClient http, IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    string TokenEndpoint =>
        $"http://keycloak:8080/realms/reports-realm/protocol/openid-connect/token";

    public async Task<TokenResponse> ExchangeCodeAsync(
        string code, string codeVerifier)
    {
        var response = await _http.RequestAuthorizationCodeTokenAsync(
            new AuthorizationCodeTokenRequest
            {
                Address = TokenEndpoint,
                ClientId = _config["Keycloak:ClientId"],
                ClientSecret = _config["Keycloak:ClientSecret"],
                Code = code,
                RedirectUri = _config["Keycloak:RedirectUri"],
                //CodeVerifier = codeVerifier
            });
        
        if (response.IsError)
        {
            Console.WriteLine("TOKEN ERROR: " + response.Error);
            Console.WriteLine("DESC: " + response.ErrorDescription);
            Console.WriteLine("RAW: " + response.Raw);
            throw new Exception("Token exchange failed");
        }

        return response;
    }

    public async Task<TokenResponse> RefreshAsync(string refreshToken)
    {
        return await _http.RequestRefreshTokenAsync(
            new RefreshTokenRequest
            {
                Address = TokenEndpoint,
                ClientId = _config["Keycloak:ClientId"],
                ClientSecret = _config["Keycloak:ClientSecret"],
                RefreshToken = refreshToken
            });
    }
}