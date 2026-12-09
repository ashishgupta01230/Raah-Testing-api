namespace Binsera.Core.Matching.Models.Raah
{
    public class RecalculateResultDto
    {
        public long RunId { get; set; }
        public string Status { get; set; }
        public string Message { get; set; }
    }

    public class MatchingRunDto
    {
        public long RunId { get; set; }
        public string Status { get; set; }
        public int RoutesEvaluated { get; set; }
        public int LeadsCreated { get; set; }
        public int LeadsUpdated { get; set; }
        public int LeadsWithdrawn { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string ErrorSummary { get; set; }
    }

    public class SampleLegInput
    {
        public string StartCity { get; set; }
        public string EndCity { get; set; }
        public List<string> Points { get; set; } = new();
        public List<string> Days { get; set; } = new();
        public string DepartureTime { get; set; }
    }

    public class TestMatchRequest
    {
        public SampleLegInput Saathi { get; set; }
        public SampleLegInput Raahi { get; set; }
    }

    public class TestMatchCheckDto
    {
        public string Code { get; set; }
        public string Label { get; set; }
        public bool Passed { get; set; }
        public string Detail { get; set; }
    }

    public class TestMatchPointPairDto
    {
        public int ForOrder { get; set; }
        public string ForName { get; set; }
        public int MatchedOrder { get; set; }
        public string MatchedName { get; set; }
        public double Similarity { get; set; }
    }

    public class TestMatchLegDto
    {
        public string LegType { get; set; }
        public bool Passed { get; set; }
        public List<TestMatchCheckDto> Checks { get; set; } = new();
        public List<TestMatchPointPairDto> PointPairs { get; set; } = new();
        public string Classification { get; set; }
    }

    public class TestMatchResultDto
    {
        public bool Eligible { get; set; }
        public List<TestMatchCheckDto> EligibilityChecks { get; set; } = new();
        public List<TestMatchLegDto> Legs { get; set; } = new();
        public string Result { get; set; }
    }

    public class MatchingHealthDto
    {
        public int NoLeadRoutes { get; set; }
        public decimal LeadsPerRoute { get; set; }
        public decimal LeadToRequestRate { get; set; }
        public decimal RequestToAcceptRate { get; set; }
        public decimal AvgHoursToAnswer { get; set; }
        public MatchMixDto MatchMix { get; set; } = new();
        public SupplyDemandDto SupplyDemand { get; set; } = new();
        public List<CityHealthDto> ByCity { get; set; } = new();
        public List<StopUsageDto> MostUsedStops { get; set; } = new();
        public List<UnmatchedStopDto> UnmatchedStops { get; set; } = new();
    }

    public class MatchMixDto
    {
        public MatchMixLegDto Going { get; set; } = new();
        public MatchMixLegDto Return { get; set; } = new();
    }

    public class MatchMixLegDto
    {
        public int Full { get; set; }
        public int Segment { get; set; }
    }

    public class SupplyDemandDto
    {
        public int SaathiRoutes { get; set; }
        public int RaahiRoutes { get; set; }
    }

    public class CityHealthDto
    {
        public string City { get; set; }
        public int SaathiRoutes { get; set; }
        public int RaahiRoutes { get; set; }
        public int Leads { get; set; }
    }

    public class StopUsageDto
    {
        public string Name { get; set; }
        public int Count { get; set; }
    }

    public class UnmatchedStopDto
    {
        public string Name { get; set; }
        public List<string> Variants { get; set; } = new();
        public int RouteCount { get; set; }
    }

    public class MatchLeadDto
    {
        public string LeadNumber { get; set; }
        public Guid MatchGroupId { get; set; }
        public MatchLeadMemberDto MatchedMember { get; set; }
        public List<MatchLeadLegDto> PerLeg { get; set; } = new();
        public MatchLeadCitiesDto Cities { get; set; }
        public DateTime CalculatedOnUtc { get; set; }
    }

    public class MatchLeadMemberDto
    {
        public long MemberId { get; set; }
        public string FullName { get; set; }
        public string PhotoUrl { get; set; }
        public string Gender { get; set; }
        public string JourneyRole { get; set; }
        public string Vehicle { get; set; }
        public bool EmailVerified { get; set; }
        public MatchLeadRatingDto Rating { get; set; }
        public DateTime? MemberSince { get; set; }
    }

    public class MatchLeadRatingDto
    {
        public decimal? Average { get; set; }
        public int Count { get; set; }
        public bool IsNewMember { get; set; }
    }

    public class MatchLeadLegDto
    {
        public string LegType { get; set; }
        public bool Matched { get; set; }
        public string MatchType { get; set; }
        public List<MatchLeadPointDto> SharedPoints { get; set; } = new();
        public List<string> CommonDays { get; set; } = new();
        public string ForDepartureTime { get; set; }
        public string MatchedDepartureTime { get; set; }
        public int TimeDiffMinutes { get; set; }
    }

    public class MatchLeadPointDto
    {
        public int Order { get; set; }
        public string Name { get; set; }
        public string MatchedName { get; set; }
    }

    public class MatchLeadCitiesDto
    {
        public string ForStart { get; set; }
        public string ForEnd { get; set; }
        public string MatchedStart { get; set; }
        public string MatchedEnd { get; set; }
    }
}
