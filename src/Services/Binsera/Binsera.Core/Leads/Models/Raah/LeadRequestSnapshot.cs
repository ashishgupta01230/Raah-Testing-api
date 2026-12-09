namespace Binsera.Core.Leads.Models.Raah
{
    public class LeadRequestSnapshot
    {
        public long LeadId { get; set; }
        public string LeadNumber { get; set; }
        public string Status { get; set; }
        public long ForMemberId { get; set; }
        public long MatchedMemberId { get; set; }
        public long ForRouteId { get; set; }
        public long MatchedRouteId { get; set; }
        public long ForRouteVersionId { get; set; }
        public long MatchedRouteVersionId { get; set; }
        public string ForStartCity { get; set; }
        public string ForEndCity { get; set; }
        public string MatchedStartCity { get; set; }
        public string MatchedEndCity { get; set; }
        public int LegsMatched { get; set; }
        public int FullRouteLegs { get; set; }
        public int TotalSharedPoints { get; set; }
        public decimal AvgTimeGapMinutes { get; set; }
        public int CommonDaysTotal { get; set; }
        public List<LeadLegSummaryDto> Legs { get; set; } = new();
    }
}
