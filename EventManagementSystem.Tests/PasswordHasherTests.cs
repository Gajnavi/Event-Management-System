using System;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Security;

    // PasswordHasher tests for v0.6 (9). No database needed.
    // Most use 1,000 rounds to stay fast; PH09 checks the real default of 600,000.
    [TestClass]
    public class PasswordHasherTests
    {
        private readonly PasswordHasher hasher = new PasswordHasher(1000);

        // PH01: a hash looks like "PBKDF2-SHA256$1000$salt$hash"
        [TestMethod]
        public async Task PH01_HashPassword_HasExpectedFormat()
        {
            string hash = await hasher.HashPasswordAsync("Passw0rd!");

            Assert.IsTrue(hash.StartsWith("PBKDF2-SHA256$1000$"));
            Assert.AreEqual(4, hash.Split('$').Length);
        }

        // PH02: the right password -> verified
        [TestMethod]
        public async Task PH02_VerifyPassword_Correct_True()
        {
            string hash = await hasher.HashPasswordAsync("Passw0rd!");

            Assert.IsTrue(await hasher.VerifyPasswordAsync("Passw0rd!", hash));
        }

        // PH03: the wrong password -> not verified
        [TestMethod]
        public async Task PH03_VerifyPassword_Wrong_False()
        {
            string hash = await hasher.HashPasswordAsync("Passw0rd!");

            Assert.IsFalse(await hasher.VerifyPasswordAsync("passw0rd!", hash));
        }

        // PH04: the same password hashed twice -> two different hashes (random salt), both verify
        [TestMethod]
        public async Task PH04_SamePasswordTwice_DifferentHashes()
        {
            string first = await hasher.HashPasswordAsync("Passw0rd!");
            string second = await hasher.HashPasswordAsync("Passw0rd!");

            Assert.AreNotEqual(first, second);
            Assert.IsTrue(await hasher.VerifyPasswordAsync("Passw0rd!", second));
        }

        // PH05: the seed placeholder "REPLACE_WITH_PBKDF2_HASH" -> never verifies, no crash (see D20)
        [TestMethod]
        public async Task PH05_VerifyPassword_PlaceholderHash_False()
        {
            Assert.IsFalse(await hasher.VerifyPasswordAsync("anything", "REPLACE_WITH_PBKDF2_HASH"));
        }

        // PH06: no password (null) -> not verified
        [TestMethod]
        public async Task PH06_VerifyPassword_Null_False()
        {
            string hash = await hasher.HashPasswordAsync("Passw0rd!");

            Assert.IsFalse(await hasher.VerifyPasswordAsync(null, hash));
        }

        // PH07: rounds below 1,000 or above 10,000,000 -> error
        [TestMethod]
        public void PH07_Constructor_RoundsOutOfRange_Throws()
        {
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => new PasswordHasher(999));
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => new PasswordHasher(10000001));
        }

        // PH08: hashing no password (null) -> error
        [TestMethod]
        public async Task PH08_HashPassword_Null_Throws()
        {
            await AsyncTestHelpers.AssertThrowsAsync<ArgumentNullException>(() => hasher.HashPasswordAsync(null));
        }

        // PH09: the default hasher uses 600,000 rounds (this test takes about a second)
        [TestMethod]
        public async Task PH09_DefaultHasher_Uses600000Rounds()
        {
            string hash = await new PasswordHasher().HashPasswordAsync("Passw0rd!");

            Assert.IsTrue(hash.StartsWith("PBKDF2-SHA256$600000$"));
        }
    }
}
