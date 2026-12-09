namespace Binsera.Core.Members.Contracts.Gateways
{
    public class ActiveRouteSummary
    {
        public long RouteId { get; set; }
        public string RouteNumber { get; set; }
        public string StartCity { get; set; }
        public string EndCity { get; set; }
    }

    public class RouteDeactivationResult
    {
        public bool Deactivated { get; set; }
        public int WithdrawnRequestCount { get; set; }
        public int ClosedConnectionCount { get; set; }
    }

    public interface IActiveRouteGateway
    {
        Task<ActiveRouteSummary> GetActiveRouteSummaryAsync(long memberId, CancellationToken ct = default);
        Task<RouteDeactivationResult> DeactivateActiveRouteAsync(long memberId, CancellationToken ct = default);
    }
}
