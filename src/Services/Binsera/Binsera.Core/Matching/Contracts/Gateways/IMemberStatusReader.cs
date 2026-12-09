namespace Binsera.Core.Matching.Contracts.Gateways
{
    public interface IMemberStatusReader
    {
        Task<IReadOnlyDictionary<long, string>> GetStatusesAsync(IEnumerable<long> memberIds, CancellationToken ct = default);
    }
}
