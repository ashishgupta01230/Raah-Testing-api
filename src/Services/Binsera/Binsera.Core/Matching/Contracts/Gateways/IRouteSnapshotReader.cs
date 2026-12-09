using Binsera.Core.Matching.Models.Raah;

namespace Binsera.Core.Matching.Contracts.Gateways
{
    public interface IRouteSnapshotReader
    {
        Task<RouteSnapshot> GetRouteSnapshotAsync(long routeId, CancellationToken ct = default);
        Task<IReadOnlyList<RouteSnapshot>> GetActiveSnapshotsForMemberAsync(long memberId, CancellationToken ct = default);
        Task<IReadOnlyList<RouteSnapshot>> GetCandidateSnapshotsAsync(RouteSnapshot route, CancellationToken ct = default);
        Task<IReadOnlyList<RouteSnapshot>> GetAllActiveSnapshotsAsync(CancellationToken ct = default);
        Task<IReadOnlyList<RouteSnapshot>> GetSnapshotsByRouteIdsAsync(IEnumerable<long> routeIds, CancellationToken ct = default);
    }
}
