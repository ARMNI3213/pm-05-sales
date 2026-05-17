using System;
using System.Security.Cryptography;
using System.Text;

namespace Sales.Security
{
    public static class PasswordHelper
    {
        public static string GenerateSalt()
        {
            var bytes = new byte[16];
            using (var rng = new RNGCryptoServiceProvider())
                rng.GetBytes(bytes);
            return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        }

        public static string HashPassword(string password, string salt)
        {
            using (var sha = SHA256.Create())
            {
                var data  = Encoding.UTF8.GetBytes(salt + password);
                var bytes = sha.ComputeHash(data);
                return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
            }
        }

        public static bool VerifyPassword(string input, string salt, string storedHash)
        {
            return HashPassword(input, salt) == storedHash;
        }
    }
}
