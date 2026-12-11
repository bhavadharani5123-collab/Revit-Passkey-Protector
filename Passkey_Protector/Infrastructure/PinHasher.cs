using System;
using System.Security.Cryptography;
using System.Text;

namespace Passkey_Protector.Infrastructure
{
    /// <summary>SHA-256 + random salt PIN hasher.</summary>
    public static class PinHasher
    {
        public static (string hash, string salt) Hash(string pin)
        {
            byte[] saltBytes = new byte[16];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(saltBytes);
            string salt = Convert.ToBase64String(saltBytes);
            return (Compute(pin, salt), salt);
        }

        public static bool Verify(string pin, string hash, string salt)
        {
            if (string.IsNullOrEmpty(pin) || string.IsNullOrEmpty(hash) || string.IsNullOrEmpty(salt))
                return false;
            return string.Equals(Compute(pin, salt), hash, StringComparison.Ordinal);
        }

        private static string Compute(string pin, string salt)
        {
            using var sha = SHA256.Create();
            byte[] bytes = Encoding.UTF8.GetBytes(pin + salt);
            return Convert.ToBase64String(sha.ComputeHash(bytes));
        }
    }
}
