using HautSphere.BuildingBlocks.Domain;

namespace Binsera.Core.Routes.Domain.Raah
{
    public class RoutePoint : AuditableDomainBase
    {
        private RoutePoint()
        {
        }

        private RoutePoint(long routeLegId, int order, string name, string normalizedName)
        {
            RouteLegId = routeLegId;
            Order = order;
            Name = name;
            NormalizedName = normalizedName;
        }

        public long RouteLegId { get; private set; }
        public int Order { get; private set; }
        public string Name { get; private set; }
        public string NormalizedName { get; private set; }

        public static RoutePoint Create(long routeLegId, int order, string name, string normalizedName)
            => new(routeLegId, order, name, normalizedName);
    }
}
