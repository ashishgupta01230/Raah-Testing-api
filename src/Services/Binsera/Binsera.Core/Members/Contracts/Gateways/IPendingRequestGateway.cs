namespace Binsera.Core.Members.Contracts.Gateways
{
    public interface IPendingRequestGateway
    {
        Task<int> CountActiveRequestsAsync(long memberId, CancellationToken ct = default);
        Task<int> WithdrawPendingAsync(long memberId, CancellationToken ct = default);
    }
}
