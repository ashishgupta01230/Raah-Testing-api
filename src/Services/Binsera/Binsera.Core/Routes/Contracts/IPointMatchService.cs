namespace Binsera.Core.Routes.Contracts
{
    public interface IPointMatchService
    {
        bool AreSamePlace(string a, string b, int thresholdPercent);
        double Similarity(string a, string b);
        string Normalize(string value);
    }
}
