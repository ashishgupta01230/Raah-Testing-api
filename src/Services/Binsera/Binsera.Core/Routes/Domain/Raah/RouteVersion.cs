using Binsera.Core.Routes.Enums;
using HautSphere.BuildingBlocks.Domain;

namespace Binsera.Core.Routes.Domain.Raah
{
    public class RouteVersion : AuditableDomainBase
    {
        private RouteVersion()
        {
        }

        private RouteVersion(long routeId, int versionNo, RouteChangeReason changeReason)
        {
            RouteId = routeId;
            VersionNo = versionNo;
            ChangeReason = changeReason;
            IsCurrent = true;
        }

        public long RouteId { get; private set; }
        public int VersionNo { get; private set; }
        public int? StartCityId { get; private set; }
        public int? EndCityId { get; private set; }
        public string StartCityName { get; private set; }
        public string EndCityName { get; private set; }
        public bool HasReturnLeg { get; private set; }
        public bool IsCurrent { get; private set; }
        public DateTime? ActivatedAtUtc { get; private set; }
        public DateTime? DeactivatedAtUtc { get; private set; }
        public RouteChangeReason ChangeReason { get; private set; }

        public static RouteVersion Create(long routeId, int versionNo, RouteChangeReason changeReason)
            => new(routeId, versionNo, changeReason);

        public void SetCities(int? startCityId, int? endCityId, string startCityName, string endCityName)
        {
            StartCityId = startCityId;
            EndCityId = endCityId;
            StartCityName = startCityName;
            EndCityName = endCityName;
        }

        public void SetHasReturnLeg(bool hasReturnLeg)
        {
            HasReturnLeg = hasReturnLeg;
        }

        public void SetCurrent(bool isCurrent)
        {
            IsCurrent = isCurrent;
        }

        public void SetChangeReason(RouteChangeReason changeReason)
        {
            ChangeReason = changeReason;
        }

        public void Activate(DateTime nowUtc)
        {
            ActivatedAtUtc = nowUtc;
            DeactivatedAtUtc = null;
        }

        public void Deactivate(DateTime nowUtc)
        {
            DeactivatedAtUtc = nowUtc;
        }
    }
}
