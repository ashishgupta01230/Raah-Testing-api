using Binsera.Core.Matching.Domain.Raah;
using Binsera.Core.Matching.Enums;

namespace Binsera.Core.Matching.Contracts
{
    public interface IMatchingEngine
    {
        Task<int> RunForRouteAsync(long routeId, MatchTrigger trigger, CancellationToken ct = default);
        Task<int> RunForPairAsync(long memberAId, long memberBId, CancellationToken ct = default);
        Task<MatchingRun> RunAllAsync(long requestedBy, CancellationToken ct = default);
        Task ProcessRunAsync(long runId, CancellationToken ct = default);
        Task<int> WithdrawForRouteAsync(long routeId, CancellationToken ct = default);
        Task<int> WithdrawForMemberAsync(long memberId, CancellationToken ct = default);
    }
}
