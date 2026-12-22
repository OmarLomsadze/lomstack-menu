using System.Security.Cryptography;
using System.Text;

namespace Menu.Core.Data;

public static class Tokens
{
    public static string NewEditToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    public static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
