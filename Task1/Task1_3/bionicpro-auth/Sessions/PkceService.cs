using System.Security.Cryptography;
using System.Text;

namespace Bionic.Auth.Services;

public class PkceService
{
    public string GenerateVerifier()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    public string GenerateChallenge(string verifier)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(verifier));
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}