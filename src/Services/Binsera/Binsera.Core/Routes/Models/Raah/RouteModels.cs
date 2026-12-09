namespace Binsera.Core.Routes.Models.Raah
{
    public class RoutePointDto
    {
        public int Order { get; set; }
        public string Name { get; set; }
    }

    public class RouteLegDto
    {
        public List<RoutePointDto> Points { get; set; } = new();
        public List<string> Days { get; set; } = new();
        public string DepartureTime { get; set; }
    }

    public class RouteCityDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class RouteDto
    {
        public long RouteId { get; set; }
        public string RouteNumber { get; set; }
        public string Status { get; set; }
        public string RouteType { get; set; }
        public string Vehicle { get; set; }
        public int VersionNo { get; set; }
        public RouteCityDto StartCity { get; set; }
        public RouteCityDto EndCity { get; set; }
        public RouteLegDto Going { get; set; }
        public RouteLegDto Return { get; set; }
        public DateTime? ActiveSinceUtc { get; set; }
        public DateTime? DeactivatedAtUtc { get; set; }
        public byte[] RowVersion { get; set; }
        public bool CanEdit { get; set; }
        public bool CanActivate { get; set; }
        public bool CanDeactivate { get; set; }
        public bool CanReactivate { get; set; }
        public string EditBlockedReason { get; set; }
    }

    public class RouteSummaryDto
    {
        public long RouteId { get; set; }
        public string RouteNumber { get; set; }
        public string Status { get; set; }
        public string RouteType { get; set; }
        public string Vehicle { get; set; }
        public RouteCityDto StartCity { get; set; }
        public RouteCityDto EndCity { get; set; }
        public RouteLegDto Going { get; set; }
        public RouteLegDto Return { get; set; }
        public DateTime? ActiveSinceUtc { get; set; }
    }

    public class PublicLegDto
    {
        public List<RoutePointDto> Points { get; set; } = new();
        public List<string> Days { get; set; } = new();
        public string DepartureTime { get; set; }
    }

    public class PublicRouteSummaryDto
    {
        public string RouteNumber { get; set; }
        public RouteCityDto StartCity { get; set; }
        public RouteCityDto EndCity { get; set; }
        public PublicLegDto Going { get; set; }
        public PublicLegDto Return { get; set; }
    }
}
