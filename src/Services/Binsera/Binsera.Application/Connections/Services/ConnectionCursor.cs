using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Binsera.Application.Connections.Services
{
    internal class ConnectionCursor
    {
        public string Mode { get; set; }
        public string FilterHash { get; set; }
        public DateTime SortOnUtc { get; set; }
        public string ConnectionNumber { get; set; }
    }

    internal static class ConnectionCursorCodec
    {
        private static readonly byte[] Secret = Encoding.UTF8.GetBytes("raah-connections-cursor-v1");

        public static string Encode(ConnectionCursor cursor)
        {
            var json = JsonSerializer.SerializeToUtf8Bytes(cursor);
            var signature = HMACSHA256.HashData(Secret, json);
            return $"{Base64Url(json)}.{Base64Url(signature)}";
        }

        public static bool TryDecode(string token, out ConnectionCursor cursor)
        {
            cursor = null;
            if (string.IsNullOrWhiteSpace(token))
                return false;

            var parts = token.Split('.');
            if (parts.Length != 2)
                return false;

            byte[] json;
            byte[] signature;
            try
            {
                json = FromBase64Url(parts[0]);
                signature = FromBase64Url(parts[1]);
            }
            catch
            {
                return false;
            }

            var expected = HMACSHA256.HashData(Secret, json);
            if (!CryptographicOperations.FixedTimeEquals(expected, signature))
                return false;

            try
            {
                cursor = JsonSerializer.Deserialize<ConnectionCursor>(json);
                return cursor != null;
            }
            catch
            {
                return false;
            }
        }

        private static string Base64Url(byte[] bytes)
            => Convert.ToBase64String(bytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');

        private static byte[] FromBase64Url(string value)
        {
            var normalized = value.Replace('-', '+').Replace('_', '/');
            switch (normalized.Length % 4)
            {
                case 2:
                    normalized += "==";
                    break;
                case 3:
                    normalized += "=";
                    break;
            }

            return Convert.FromBase64String(normalized);
        }
    }
}
