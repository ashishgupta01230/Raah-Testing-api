namespace Binsera.Core.Routes.Models.Raah
{
    public class RouteOptionItemDto
    {
        public string Value { get; set; }
        public string Label { get; set; }
    }

    public class RouteOptionsDto
    {
        public int MinPoints { get; set; }
        public int MaxPoints { get; set; }
        public int MaxIntermediate { get; set; }
        public List<RouteOptionItemDto> Days { get; set; } = new();
        public bool ReturnLegRequired { get; set; }
        public int DuplicateThreshold { get; set; }
        public string Vehicle { get; set; }
        public int PointMin { get; set; }
        public int PointMaxLength { get; set; }
    }

    public class ReviewCheckDto
    {
        public string Code { get; set; }
        public string Label { get; set; }
        public bool Passed { get; set; }
        public string Message { get; set; }
        public string Tab { get; set; }
    }

    public class ReviewResultDto
    {
        public bool CanActivate { get; set; }
        public List<ReviewCheckDto> Checks { get; set; } = new();
        public RouteDto NormalizedRoute { get; set; }
    }

    public class PointValidationDto
    {
        public int Order { get; set; }
        public string Name { get; set; }
        public string ErrorCode { get; set; }
        public string Message { get; set; }
        public int? ConflictsWithOrder { get; set; }
    }

    public class ValidatePointsResultDto
    {
        public List<PointValidationDto> Points { get; set; } = new();
        public bool HasErrors { get; set; }
    }

    public class ActivationResultDto
    {
        public string Status { get; set; }
        public int VersionNo { get; set; }
        public string RouteNumber { get; set; }
        public bool MatchingQueued { get; set; }
        public int LeadsWithdrawn { get; set; }
    }

    public class DeactivationResultDto
    {
        public string Status { get; set; }
        public int LeadsWithdrawn { get; set; }
        public int PendingRequestsWithdrawn { get; set; }
        public bool ConnectionsKept { get; set; } = true;
    }

    public class RouteHistoryVersionDto
    {
        public int VersionNo { get; set; }
        public RouteCityDto StartCity { get; set; }
        public RouteCityDto EndCity { get; set; }
        public DateTime? ActivatedAtUtc { get; set; }
        public DateTime? DeactivatedAtUtc { get; set; }
        public string ChangeReason { get; set; }
    }

    public class RouteHistoryItemDto
    {
        public long RouteId { get; set; }
        public string RouteNumber { get; set; }
        public string RouteType { get; set; }
        public string Status { get; set; }
        public List<RouteHistoryVersionDto> Versions { get; set; } = new();
    }

    public class RouteHistoryDto
    {
        public List<RouteHistoryItemDto> Routes { get; set; } = new();
        public string NextCursor { get; set; }
    }

    public class CityDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }
}
