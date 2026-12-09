using Binsera.Core.Routes.Enums;
using HautSphere.BuildingBlocks.Domain;

namespace Binsera.Core.Matching.Domain.Raah
{
    public class LeadCommonDay : DomainBase
    {
        private LeadCommonDay()
        {
        }

        private LeadCommonDay(long leadLegResultId, TravelDay dayOfWeek)
        {
            LeadLegResultId = leadLegResultId;
            DayOfWeek = dayOfWeek;
        }

        public long LeadLegResultId { get; private set; }
        public TravelDay DayOfWeek { get; private set; }

        public static LeadCommonDay Create(long leadLegResultId, TravelDay dayOfWeek)
            => new(leadLegResultId, dayOfWeek);
    }
}
