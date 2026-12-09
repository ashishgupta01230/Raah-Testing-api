using Binsera.Core.Matching.Models.Raah;

namespace Binsera.Core.Matching.Contracts
{
    public enum LeadWriteAction
    {
        Skipped = 0,
        Created = 1,
        Updated = 2
    }

    public interface ILeadWriter
    {
        Task<LeadWriteAction> UpsertSideAsync(
            RouteSnapshot forSnapshot,
            RouteSnapshot matchedSnapshot,
            MatchOutcome outcome,
            bool forSideIsSaathi,
            CancellationToken ct = default);

        Task<int> WithdrawForRouteAsync(long routeId, CancellationToken ct = default);
        Task<int> WithdrawForMemberAsync(long memberId, CancellationToken ct = default);
        Task<int> WithdrawPairAsync(long memberAId, long memberBId, CancellationToken ct = default);
        Task<int> WithdrawNoLongerMatchingAsync(long routeId, long routeVersionId, CancellationToken ct = default);
        Task<int> WithdrawReturnOnlyLeadsAsync(long routeId, long routeVersionId, CancellationToken ct = default);
    }
}
