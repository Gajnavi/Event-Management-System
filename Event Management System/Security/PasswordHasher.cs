using System;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace EventManagementSystem.Security
{
    // PBKDF2-HMAC-SHA256 password hashing (D09, A2)
    // Stored format: PBKDF2-SHA256$<iterations>$<base64 salt>$<base64 hash>
    // Hashing is slow on purpose, so it runs on one background task to keep the UI responsive
    // It is never called inside a database transaction (no locks are held while hashing)
    internal class PasswordHasher
    {
        public const string Prefix = "PBKDF2-SHA256";
        public const int DefaultIterations = 600000;
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int MinIterations = 1000;
        private const int MaxIterations = 10000000;

        private readonly int iterations;

        public PasswordHasher()
            : this(DefaultIterations)
        {
        }

        // A smaller iteration count is only used by tests
        public PasswordHasher(int iterations)
        {
            if (iterations < MinIterations || iterations > MaxIterations)
            {
                throw new ArgumentOutOfRangeException(nameof(iterations));
            }

            this.iterations = iterations;
        }

        public Task<string> HashPasswordAsync(string password)
        {
            return Task.Factory.StartNew<string>(HashPassword, password);
        }

        // Returns false for a wrong password or a malformed stored hash (never throws)
        public Task<bool> VerifyPasswordAsync(string password, string storedHash)
        {
            string[] pair = new string[] { password, storedHash };
            return Task.Factory.StartNew<bool>(VerifyPassword, pair);
        }

        // Same cost as a real check, used for unknown, inactive or locked accounts (A4)
        public Task<bool> VerifyAgainstDummyAsync(string password)
        {
            string[] pair = new string[] { password, null };
            return Task.Factory.StartNew<bool>(VerifyPassword, pair);
        }

        private string HashPassword(object state)
        {
            string password = (string)state;
            if (password == null)
            {
                throw new ArgumentNullException(nameof(password));
            }

            byte[] salt = new byte[SaltSize];
            using (RNGCryptoServiceProvider random = new RNGCryptoServiceProvider())
            {
                random.GetBytes(salt);
            }

            byte[] hash = Derive(password, salt, iterations);

            return Prefix + "$" + iterations + "$" + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(hash);
        }

        private bool VerifyPassword(object state)
        {
            string[] pair = (string[])state;
            string password = pair[0];
            string storedHash = pair[1];

            if (password == null)
            {
                return false;
            }

            int storedIterations;
            byte[] salt;
            byte[] expected;

            if (!TryParse(storedHash, out storedIterations, out salt, out expected))
            {
                // Dummy work with the default cost, then fail
                Derive(password, new byte[SaltSize], DefaultIterations);
                return false;
            }

            byte[] actual = Derive(password, salt, storedIterations);

            return FixedTimeEquals(actual, expected);
        }

        private static byte[] Derive(string password, byte[] salt, int count)
        {
            using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(password, salt, count, HashAlgorithmName.SHA256))
            {
                return pbkdf2.GetBytes(HashSize);
            }
        }

        private static bool TryParse(string storedHash, out int count, out byte[] salt, out byte[] hash)
        {
            count = 0;
            salt = null;
            hash = null;

            if (storedHash == null)
            {
                return false;
            }

            string[] parts = storedHash.Split('$');
            if (parts.Length != 4 || parts[0] != Prefix)
            {
                return false;
            }

            if (!int.TryParse(parts[1], out count) || count < MinIterations || count > MaxIterations)
            {
                return false;
            }

            try
            {
                salt = Convert.FromBase64String(parts[2]);
                hash = Convert.FromBase64String(parts[3]);
            }
            catch (FormatException)
            {
                return false;
            }

            return salt.Length == SaltSize && hash.Length == HashSize;
        }

        // Compare every byte so the time taken does not reveal where the first difference is
        private static bool FixedTimeEquals(byte[] first, byte[] second)
        {
            if (first.Length != second.Length)
            {
                return false;
            }

            int difference = 0;
            for (int i = 0; i < first.Length; i++)
            {
                difference = difference | (first[i] ^ second[i]);
            }

            return difference == 0;
        }
    }
}
