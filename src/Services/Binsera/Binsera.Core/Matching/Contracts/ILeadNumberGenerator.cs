namespace Binsera.Core.Matching.Contracts
{
    public interface ILeadNumberGenerator
    {
        Task<string> NextAsync(CancellationToken ct = default);
    }
}
