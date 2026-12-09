using MatchType = Binsera.Core.Matching.Enums.MatchType;
using Binsera.Core.Matching.Enums;
using Binsera.Core.Routes.Enums;
using HautSphere.BuildingBlocks.Domain;

namespace Binsera.Core.Matching.Domain.Raah
{
    public class LeadLegResult : AuditableDomainBase
    {
        private LeadLegResult()
        {
        }

        private LeadLegResult(long leadId, LegType legType)
        {
            LeadId = leadId;
            LegType = legType;
        }

        public long LeadId { get; private set; }
        public LegType LegType { get; private set; }
        public bool Matched { get; private set; }
        public MatchType MatchType { get; private set; }
        public int SharedPointCount { get; private set; }
        public int TimeDifferenceMinutes { get; private set; }
        public int CommonDaysCount { get; private set; }
        public int ForDepartureMinutes { get; private set; }
        public int MatchedDepartureMinutes { get; private set; }

        public static LeadLegResult Create(long leadId, LegType legType)
            => new(leadId, legType);

        public void Apply(
            bool matched,
            MatchType matchType,
            int sharedPointCount,
            int timeDifferenceMinutes,
            int commonDaysCount,
            int forDepartureMinutes,
            int matchedDepartureMinutes)
        {
            Matched = matched;
            MatchType = matchType;
            SharedPointCount = sharedPointCount;
            TimeDifferenceMinutes = timeDifferenceMinutes;
            CommonDaysCount = commonDaysCount;
            ForDepartureMinutes = forDepartureMinutes;
            MatchedDepartureMinutes = matchedDepartureMinutes;
        }
    }
}
