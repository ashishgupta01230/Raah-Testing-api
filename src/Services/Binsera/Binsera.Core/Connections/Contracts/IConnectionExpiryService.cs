namespace Binsera.Core.Connections.Contracts
{
    public interface IConnectionExpiryService
    {
        Task<int> ExpireDueAsync(CancellationToken ct = default);
    }
}
