namespace Binsera.Core.Members.Contracts.Gateways
{
    public interface IConnectionGateway
    {
        Task<int> CountActiveConnectionsAsync(long memberId, CancellationToken ct = default);
        Task<int> CloseActiveConnectionsAsync(long memberId, CancellationToken ct = default);
    }
}
