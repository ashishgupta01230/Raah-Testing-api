using System.Text;
using System.Text.RegularExpressions;
using Binsera.Core.Routes.Contracts;
using HautSphere.BuildingBlocks.Application.Attributes;

namespace Binsera.Application.Routes.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class PointMatchService : IPointMatchService
    {
        public string Normalize(string value)
            => Regex.Replace((value ?? "").Trim(), @"\s+", " ").ToUpperInvariant();

        public double Similarity(string a, string b)
        {
            var left = Normalize(a);
            var right = Normalize(b);

            if (left.Length == 0 && right.Length == 0)
                return 100;
            if (left.Length == 0 || right.Length == 0)
                return 0;
            if (left == right)
                return 100;

            var distance = Levenshtein(left, right);
            var max = Math.Max(left.Length, right.Length);
            return Math.Round((1d - (double)distance / max) * 100d, 2);
        }

        public bool AreSamePlace(string a, string b, int thresholdPercent)
        {
            var leftNumbers = DigitsOnly(a);
            var rightNumbers = DigitsOnly(b);

            if (leftNumbers.Length > 0 && rightNumbers.Length > 0
                && !string.Equals(leftNumbers, rightNumbers, StringComparison.Ordinal))
            {
                return false;
            }

            return Similarity(a, b) >= thresholdPercent;
        }

        private static string DigitsOnly(string value)
        {
            var builder = new StringBuilder();
            foreach (var character in value ?? "")
            {
                if (char.IsDigit(character))
                    builder.Append(character);
            }

            return builder.ToString();
        }

        private static int Levenshtein(string left, string right)
        {
            var previous = new int[right.Length + 1];
            var current = new int[right.Length + 1];

            for (var j = 0; j <= right.Length; j++)
                previous[j] = j;

            for (var i = 1; i <= left.Length; i++)
            {
                current[0] = i;
                for (var j = 1; j <= right.Length; j++)
                {
                    var cost = left[i - 1] == right[j - 1] ? 0 : 1;
                    current[j] = Math.Min(
                        Math.Min(current[j - 1] + 1, previous[j] + 1),
                        previous[j - 1] + cost);
                }

                (previous, current) = (current, previous);
            }

            return previous[right.Length];
        }
    }
}
