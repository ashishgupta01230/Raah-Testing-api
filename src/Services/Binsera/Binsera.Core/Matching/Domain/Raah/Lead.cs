using Binsera.Core.Matching.Enums;
using HautSphere.BuildingBlocks.Domain;

namespace Binsera.Core.Matching.Domain.Raah
{
    public class Lead : AuditableDomainBase
    {
        private Lead()
        {
        }

        private Lead(string leadNumber, Guid matchGroupId, long forMemberId, long matchedMemberId)
        {
            LeadNumber = leadNumber;
            MatchGroupId = matchGroupId;
            ForMemberId = forMemberId;
            MatchedMemberId = matchedMemberId;
            Status = LeadStatus.New;
            CalculatedOnUtc = DateTime.UtcNow;
        }

        public string LeadNumber { get; private set; }
        public Guid MatchGroupId { get; private set; }
        public long ForMemberId { get; private set; }
        public long MatchedMemberId { get; private set; }
        public long ForRouteId { get; private set; }
        public long MatchedRouteId { get; private set; }
        public long ForRouteVersionId { get; private set; }
        public long MatchedRouteVersionId { get; private set; }
        public string ForStartCity { get; private set; }
        public string ForEndCity { get; private set; }
        public string MatchedStartCity { get; private set; }
        public string MatchedEndCity { get; private set; }
        public int LegsMatched { get; private set; }
        public int FullRouteLegs { get; private set; }
        public int TotalSharedPoints { get; private set; }
        public decimal AvgTimeGapMinutes { get; private set; }
        public int CommonDaysTotal { get; private set; }
        public LeadStatus Status { get; private set; }
        public DateTime? ViewedOnUtc { get; private set; }
        public DateTime? DismissedOnUtc { get; private set; }
        public string InputsHash { get; private set; }
        public string ConfigFingerprint { get; private set; }
        public DateTime CalculatedOnUtc { get; private set; }

        public static Lead Create(string leadNumber, Guid matchGroupId, long forMemberId, long matchedMemberId)
            => new(leadNumber, matchGroupId, forMemberId, matchedMemberId);

        public void ApplyCalculation(
            long forRouteId,
            long matchedRouteId,
            long forRouteVersionId,
            long matchedRouteVersionId,
            string forStartCity,
            string forEndCity,
            string matchedStartCity,
            string matchedEndCity,
            int legsMatched,
            int fullRouteLegs,
            int totalSharedPoints,
            decimal avgTimeGapMinutes,
            int commonDaysTotal,
            string inputsHash,
            string configFingerprint,
            DateTime calculatedOnUtc)
        {
            ForRouteId = forRouteId;
            MatchedRouteId = matchedRouteId;
            ForRouteVersionId = forRouteVersionId;
            MatchedRouteVersionId = matchedRouteVersionId;
            ForStartCity = forStartCity;
            ForEndCity = forEndCity;
            MatchedStartCity = matchedStartCity;
            MatchedEndCity = matchedEndCity;
            LegsMatched = legsMatched;
            FullRouteLegs = fullRouteLegs;
            TotalSharedPoints = totalSharedPoints;
            AvgTimeGapMinutes = avgTimeGapMinutes;
            CommonDaysTotal = commonDaysTotal;
            InputsHash = inputsHash;
            ConfigFingerprint = configFingerprint;
            CalculatedOnUtc = calculatedOnUtc;
        }

        public void Withdraw()
        {
            Status = LeadStatus.WithdrawnBySystem;
        }

        public void Revive()
        {
            Status = LeadStatus.New;
        }

        public void SetStatus(LeadStatus status)
        {
            Status = status;
        }

        public void MarkViewed(DateTime viewedOnUtc)
        {
            Status = LeadStatus.Viewed;
            ViewedOnUtc ??= viewedOnUtc;
        }

        public void Dismiss(DateTime dismissedOnUtc)
        {
            Status = LeadStatus.Dismissed;
            DismissedOnUtc = dismissedOnUtc;
        }

        public void UndoDismiss()
        {
            Status = LeadStatus.Viewed;
            DismissedOnUtc = null;
        }

        public void MarkRequested()
        {
            Status = LeadStatus.Requested;
        }

        public void Reopen()
        {
            if (Status == LeadStatus.Requested)
                Status = LeadStatus.Viewed;
        }
    }
}
