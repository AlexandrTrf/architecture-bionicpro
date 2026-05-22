using System.Security.Cryptography;
using System.Text;

namespace Bionic.Auth.Services;

public class CryptoService
{
    private readonly byte[] _key =
        SHA256.HashData(Encoding.UTF8.GetBytes("VERY_SECRET_KEY"));

    public string Protect(string value)
    {
        using var aes = Aes.Create();
        aes.Key = _key;
        aes.GenerateIV();

        var encryptor = aes.CreateEncryptor();
        var data = encryptor.TransformFinalBlock(
            Encoding.UTF8.GetBytes(value), 0, value.Length);

        return Convert.ToBase64String(aes.IV.Concat(data).ToArray());
    }

    public string Unprotect(string encrypted)
    {
        var raw = Convert.FromBase64String(encrypted);
        var iv = raw[..16];
        var data = raw[16..];

        using var aes = Aes.Create();
        aes.Key = _key;
        aes.IV = iv;

        var decryptor = aes.CreateDecryptor();
        var decrypted = decryptor.TransformFinalBlock(data, 0, data.Length);

        return Encoding.UTF8.GetString(decrypted);
    }
}