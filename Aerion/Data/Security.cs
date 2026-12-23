using System.Security.Cryptography;

namespace Aerion.Data;

// Passwords are stored as PBKDF2 hashes: v1$iterations$salt$hash (never plain text).
public static class Security
{
    private const int Iterations = 600000;

    // Hashes a new password with a random salt and the stored format.
    public static string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"v1${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    // Checks a typed password against the stored hash in constant time.
    public static bool Verify(string password, string stored)
    {
        var parts = stored.Split('$');
        // Reject malformed hashes that do not follow the v1 format.
        if (parts.Length != 4 || parts[0] != "v1" || !int.TryParse(parts[1], out int iterations))
        {
            return false;
        }
        // Rebuild the hash with the stored salt and compare both byte arrays safely.
        byte[] salt = Convert.FromBase64String(parts[2]);
        byte[] expected = Convert.FromBase64String(parts[3]);
        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
