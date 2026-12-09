namespace Binsera.Core.Foundation.Contracts
{
    public interface IAppConfigReader
    {
        string GetString(string key, string defaultValue);
        int GetInt(string key, int defaultValue);
        decimal GetDecimal(string key, decimal defaultValue);
        IReadOnlyList<string> GetStringList(string key, params string[] defaults);
    }
}
