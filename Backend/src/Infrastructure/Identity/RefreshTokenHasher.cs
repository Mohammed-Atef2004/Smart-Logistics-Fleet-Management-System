using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.Identity;

/// <summary>
/// Hashes refresh tokens before they are persisted. Refresh tokens are
/// high-entropy random values (512 bits), so a fast deterministic digest
/// (SHA-256) is sufficient: it removes the plaintext secret from the database
/// while still allowing the server to look a token up by its hash.
/// </summary>
internal static class RefreshTokenHasher
{
    public static string Hash(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
