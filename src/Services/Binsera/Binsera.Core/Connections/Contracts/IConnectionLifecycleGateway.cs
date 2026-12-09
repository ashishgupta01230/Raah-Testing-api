using Binsera.Core.Connections.Enums;

namespace Binsera.Core.Connections.Contracts
{
    public interface IConnectionLifecycleGateway
    {
        Task<int> WithdrawPendingForMemberAsync(
            long memberId,
            ConnectionEndReason reason,
            CancellationToken ct = default);

        Task EndAcceptedAsync(
            long connectionId,
            ConnectionEndReason reason,
            CancellationToken ct = default);

        Task<int> EndForBlockAsync(
            long memberAId,
            long memberBId,
            CancellationToken ct = default);
    }
}
