namespace Bionic.Auth.Sessions;

public class AuthSession
{
    public string SessionId { get; set; }

    public string AccessToken { get; set; }
    public DateTime AccessTokenExpiresAt { get; set; }

    public string RefreshTokenEncrypted { get; set; }

    public DateTime SessionExpiresAt { get; set; }

    public bool AccessTokenExpired =>
        DateTime.UtcNow >= AccessTokenExpiresAt;
}