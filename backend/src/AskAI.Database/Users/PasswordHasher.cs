using System.Security.Cryptography;

namespace AskAI.Database.Users;

/// <summary>
/// One-way password hashing with PBKDF2-SHA256 and a random salt per password.
/// Stored format: "{iterations}.{salt}.{hash}" (Base64). Passwords can be verified, never recovered.
/// </summary>
public static class PasswordHasher
{
    private const int SaltSizeInBytes = 16;
    private const int HashSizeInBytes = 32;
    private const int Iterations = 600_000; // OWASP recommendation for PBKDF2-SHA256
    private static readonly HashAlgorithmName HashAlgorithm = HashAlgorithmName.SHA256;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSizeInBytes);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithm, HashSizeInBytes);

        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string storedPasswordHash)
    {
        var hashParts = storedPasswordHash.Split('.');
        if (hashParts.Length != 3 || !int.TryParse(hashParts[0], out var storedIterations))
        {
            return false;
        }

        var storedSalt = Convert.FromBase64String(hashParts[1]);
        var storedHash = Convert.FromBase64String(hashParts[2]);
        var computedHash = Rfc2898DeriveBytes.Pbkdf2(password, storedSalt, storedIterations, HashAlgorithm, storedHash.Length);

        return CryptographicOperations.FixedTimeEquals(computedHash, storedHash);
    }
}
