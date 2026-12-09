using MatchType = Binsera.Core.Matching.Enums.MatchType;
using Binsera.Core.Matching.Enums;
using Binsera.Core.Members.Enums;
using Binsera.Core.Routes.Enums;

namespace Binsera.Core.Matching.Models.Raah
{
    public class PointSnapshot
    {
        public int Order { get; set; }
        public string Name { get; set; }
    }

    public class LegSnapshot
    {
        public LegType LegType { get; set; }
        public List<PointSnapshot> Points { get; set; } = new();
        public HashSet<TravelDay> Days { get; set; } = new();
        public int DepartureMin { get; set; }
    }

    public class RouteSnapshot
    {
        public long MemberId { get; set; }
        public long RouteId { get; set; }
        public long RouteVersionId { get; set; }
        public RouteType Role { get; set; }
        public RouteStatus RouteStatus { get; set; }
        public string MemberStatus { get; set; }
        public int? StartCityId { get; set; }
        public int? EndCityId { get; set; }
        public string StartCityName { get; set; }
        public string EndCityName { get; set; }
        public VehicleType? Vehicle { get; set; }
        public LegSnapshot Going { get; set; }
        public LegSnapshot Return { get; set; }
    }

    public class MatchConfig
    {
        public int TimeToleranceMinutes { get; set; } = 30;
        public int MinSharedPoints { get; set; } = 2;
        public int TextThresholdPercent { get; set; } = 70;

        public string Fingerprint => $"{TimeToleranceMinutes}:{MinSharedPoints}:{TextThresholdPercent}";
    }

    public class PointPair
    {
        public int AOrder { get; set; }
        public string AName { get; set; }
        public int BOrder { get; set; }
        public string BName { get; set; }
        public double Similarity { get; set; }
    }

    public class LegMatchResult
    {
        public LegType LegType { get; set; }
        public bool Matched { get; set; }
        public MatchType MatchType { get; set; }
        public List<PointPair> SharedPoints { get; set; } = new();
        public List<TravelDay> CommonDays { get; set; } = new();
        public int TimeDifferenceMinutes { get; set; }
        public int CommonDaysCount => CommonDays.Count;
        public int ForDepartureMinutes { get; set; }
        public int MatchedDepartureMinutes { get; set; }
    }

    public class MatchOutcome
    {
        public bool IsMatch { get; set; }
        public string EligibilityReason { get; set; }
        public List<LegMatchResult> Legs { get; set; } = new();
        public int LegsMatched { get; set; }
        public int FullRouteLegs { get; set; }
        public int TotalSharedPoints { get; set; }
        public decimal AvgTimeGapMinutes { get; set; }
        public int CommonDaysTotal { get; set; }
        public string InputsHash { get; set; }
        public string ConfigFingerprint { get; set; }
    }

    public static class EligibilityReasons
    {
        public const string Eligible = "ELIGIBLE";
        public const string SameRole = "SAME_ROLE";
        public const string RouteNotActive = "ROUTE_NOT_ACTIVE";
        public const string MemberNotActive = "MEMBER_NOT_ACTIVE";
        public const string NoCityOverlap = "NO_CITY_OVERLAP";
        public const string Blocked = "BLOCKED";
        public const string NoLegMatch = "NO_LEG_MATCH";
    }
}
