using Binsera.Core.Foundation.Contracts;
using HautSphere.BuildingBlocks.Application.Attributes;
using Microsoft.Extensions.Configuration;

namespace Binsera.Application.Foundation.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class AppConfigReader(IConfiguration configuration) : IAppConfigReader
    {
        public string GetString(string key, string defaultValue)
        {
            var value = configuration[$"Raah:Config:{key}"]
                ?? configuration[$"Raah:{key}"]
                ?? configuration[key];

            return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
        }

        public int GetInt(string key, int defaultValue)
            => int.TryParse(GetString(key, null), out var value) ? value : defaultValue;

        public decimal GetDecimal(string key, decimal defaultValue)
            => decimal.TryParse(GetString(key, null), out var value) ? value : defaultValue;

        public IReadOnlyList<string> GetStringList(string key, params string[] defaults)
        {
            var section = configuration.GetSection($"Raah:Config:{key}");
            if (section.Exists())
            {
                var values = section.GetChildren()
                    .Select(x => x.Value)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .ToList();

                if (values.Count > 0)
                    return values;
            }

            var raw = configuration[$"Raah:Config:{key}"];
            if (!string.IsNullOrWhiteSpace(raw))
            {
                var values = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (values.Length > 0)
                    return values;
            }

            return defaults;
        }
    }
}
