using Binsera.Core.Routes.Enums;
using HautSphere.BuildingBlocks.Domain;

namespace Binsera.Core.Routes.Domain.Raah
{
    public class RouteLegDay : DomainBase
    {
        private RouteLegDay()
        {
        }

        private RouteLegDay(long routeLegId, TravelDay dayOfWeek)
        {
            RouteLegId = routeLegId;
            DayOfWeek = dayOfWeek;
        }

        public long RouteLegId { get; private set; }
        public TravelDay DayOfWeek { get; private set; }

        public static RouteLegDay Create(long routeLegId, TravelDay dayOfWeek)
            => new(routeLegId, dayOfWeek);
    }
}
