using Binsera.Core.Routes.Enums;
using HautSphere.BuildingBlocks.Domain;

namespace Binsera.Core.Routes.Domain.Raah
{
    public class Route : AuditableDomainBase
    {
        private Route()
        {
        }

        private Route(long memberId, RouteType routeType, string routeNumber)
        {
            MemberId = memberId;
            RouteType = routeType;
            RouteNumber = routeNumber;
            Status = RouteStatus.Draft;
            CurrentVersionNo = 1;
        }

        public string RouteNumber { get; private set; }
        public long MemberId { get; private set; }
        public RouteType RouteType { get; private set; }
        public RouteStatus Status { get; private set; }
        public int CurrentVersionNo { get; private set; }
        public DateTime? ActiveSinceUtc { get; private set; }
        public DateTime? DeactivatedAtUtc { get; private set; }
        public RouteDeactivationReason? DeactivationReasonCode { get; private set; }
        public byte[] RowVersion { get; set; }

        public static Route Create(long memberId, RouteType routeType, string routeNumber)
            => new(memberId, routeType, routeNumber);

        public void Activate(DateTime nowUtc, bool reactivation)
        {
            Status = RouteStatus.Active;
            ActiveSinceUtc = nowUtc;
            DeactivatedAtUtc = null;
            DeactivationReasonCode = null;
        }

        public void Deactivate(DateTime nowUtc, RouteDeactivationReason reason)
        {
            Status = RouteStatus.Inactive;
            DeactivatedAtUtc = nowUtc;
            DeactivationReasonCode = reason;
        }

        public void SetStatus(RouteStatus status)
        {
            Status = status;
        }

        public void SetCurrentVersion(int versionNo)
        {
            CurrentVersionNo = versionNo;
        }

        public void SetRouteNumber(string routeNumber)
        {
            RouteNumber = routeNumber;
        }
    }
}
