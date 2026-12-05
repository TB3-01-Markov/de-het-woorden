using System.Security.Cryptography;
using System.Text;

namespace DeHetWoorden.Api;

/// <summary>
/// Secret tokens that prove "I created this room". The client keeps the token; the database
/// only stores its SHA-256 hash, so a leaked database does not leak working tokens.
/// </summary>
public static class HostTokens
{
    /// <summary>Request header that carries the token.</summary>
    public const string Header = "X-Host-Token";

    public static (string Token, string Hash) Create()
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        return (token, Hash(token));
    }

    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public static bool Matches(string? token, string expectedHash) =>
        !string.IsNullOrEmpty(token)
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Hash(token)), Encoding.UTF8.GetBytes(expectedHash));
}
