using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Binsera.Application.Leads.Services
{
    internal class LeadCursor
    {
        public string Mode { get; set; }
        public string FilterHash { get; set; }
        public int LegsMatched { get; set; }
        public int FullRouteLegs { get; set; }
        public int TotalSharedPoints { get; set; }
        public decimal AvgTimeGapMinutes { get; set; }
        public int CommonDaysTotal { get; set; }
        public DateTime CreatedDateUtc { get; set; }
        public DateTime DismissedOnUtc { get; set; }
        public string LeadNumber { get; set; }
    }

    internal static class LeadCursorCodec
    {
        private static readonly byte[] Secret = Encoding.UTF8.GetBytes("raah-leads-cursor-v1");

        public static string Encode(LeadCursor cursor)
        {
            var json = JsonSerializer.SerializeToUtf8Bytes(cursor);
            var signature = HMACSHA256.HashData(Secret, json);
            return $"{Base64Url(json)}.{Base64Url(signature)}";
        }

        public static bool TryDecode(string token, out LeadCursor cursor)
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
                cursor = JsonSerializer.Deserialize<LeadCursor>(json);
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
