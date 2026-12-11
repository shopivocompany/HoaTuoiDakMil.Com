using System.Security.Cryptography;
using System.Text;

namespace HoaTuoi.Web.Utils
{
    /// <summary>
    /// Băm và kiểm tra mật khẩu.
    /// Định dạng mới: PBKDF2$[số vòng lặp]$[salt Base64]$[hash Base64]
    /// Định dạng cũ : 64 ký tự hex (SHA-256 không salt) - chỉ còn để đăng nhập rồi tự nâng cấp.
    /// </summary>
    public static class SecurityHelper
    {
        private const string Prefix = "PBKDF2";
        private const int SaltSize = 16;         // 128 bit
        private const int HashSize = 32;         // 256 bit
        private const int Iterations = 600_000;  // Khuyến nghị OWASP cho PBKDF2-HMAC-SHA256

        /// <summary>Băm mật khẩu mới (salt ngẫu nhiên riêng cho từng mật khẩu).</summary>
        public static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
            return $"{Prefix}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        /// <summary>Kiểm tra mật khẩu với hash đang lưu (hỗ trợ cả định dạng mới lẫn cũ).</summary>
        public static bool VerifyPassword(string password, string storedHash)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash)) return false;

            if (storedHash.StartsWith(Prefix + "$", StringComparison.Ordinal))
            {
                var parts = storedHash.Split('$');
                if (parts.Length != 4 || !int.TryParse(parts[1], out int iterations) || iterations <= 0)
                    return false;

                try
                {
                    byte[] salt = Convert.FromBase64String(parts[2]);
                    byte[] expected = Convert.FromBase64String(parts[3]);
                    if (expected.Length == 0) return false;

                    byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
                    return CryptographicOperations.FixedTimeEquals(actual, expected);
                }
                catch (FormatException)
                {
                    return false;
                }
            }

            // Hash cũ: SHA-256 không salt
            byte[] legacy = Encoding.ASCII.GetBytes(LegacyHashSha256(password));
            byte[] stored = Encoding.ASCII.GetBytes(storedHash.ToLowerInvariant());
            return CryptographicOperations.FixedTimeEquals(legacy, stored);
        }

        /// <summary>True nếu hash là định dạng cũ hoặc số vòng lặp thấp hơn mức hiện hành.</summary>
        public static bool NeedsRehash(string storedHash)
        {
            if (string.IsNullOrEmpty(storedHash) || !storedHash.StartsWith(Prefix + "$", StringComparison.Ordinal))
                return true;

            var parts = storedHash.Split('$');
            return parts.Length != 4 || !int.TryParse(parts[1], out int iterations) || iterations < Iterations;
        }

        /// <summary>
        /// Sinh mã số ngẫu nhiên 6 chữ số (100000 - 999999) bằng bộ sinh ngẫu nhiên mật mã.
        /// Dùng cho OTP và các mã ngẫu nhiên khác.
        /// </summary>
        public static string GenerateNumericCode()
        {
            return RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        }

        // Chỉ dùng nội bộ để đọc hash cũ. Cố ý để private: không nơi nào khác được băm kiểu cũ nữa.
        private static string LegacyHashSha256(string rawData)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawData));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }
    }
}