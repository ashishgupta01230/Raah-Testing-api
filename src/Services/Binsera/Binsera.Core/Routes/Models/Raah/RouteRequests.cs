namespace Binsera.Core.Routes.Models.Raah
{
    public class RouteLegInput
    {
        public string[] Points { get; set; }
        public string[] Days { get; set; }
        public string DepartureTime { get; set; }
    }

    public class SaveRouteRequest
    {
        public int? StartCityId { get; set; }
        public int? EndCityId { get; set; }
        public RouteLegInput Going { get; set; }
        public RouteLegInput Return { get; set; }
        public bool SaveAsDraft { get; set; }
    }

    public class ReviewRouteRequest
    {
        public int? StartCityId { get; set; }
        public int? EndCityId { get; set; }
        public RouteLegInput Going { get; set; }
        public RouteLegInput Return { get; set; }
    }

    public class ValidatePointsRequest
    {
        public string LegType { get; set; }
        public string[] Points { get; set; }
    }

    public class DeactivateRouteRequest
    {
        public bool Confirm { get; set; }
    }

    public class CityRequestDto
    {
        public string CityName { get; set; }
    }
}
