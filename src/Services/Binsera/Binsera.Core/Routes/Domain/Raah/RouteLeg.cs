using Binsera.Core.Routes.Enums;
using HautSphere.BuildingBlocks.Domain;

namespace Binsera.Core.Routes.Domain.Raah
{
    public class RouteLeg : AuditableDomainBase
    {
        private RouteLeg()
        {
        }

        private RouteLeg(long routeVersionId, LegType legType, int? departureTimeMinutes)
        {
            RouteVersionId = routeVersionId;
            LegType = legType;
            DepartureTimeMinutes = departureTimeMinutes;
        }

        public long RouteVersionId { get; private set; }
        public LegType LegType { get; private set; }
        public int? DepartureTimeMinutes { get; private set; }

        public static RouteLeg Create(long routeVersionId, LegType legType, int? departureTimeMinutes)
            => new(routeVersionId, legType, departureTimeMinutes);

        public void SetDepartureTime(int? departureTimeMinutes)
        {
            DepartureTimeMinutes = departureTimeMinutes;
        }
    }
}
