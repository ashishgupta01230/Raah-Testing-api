using Binsera.Core.Members.Enums;
using HautSphere.BuildingBlocks.Domain;

namespace Binsera.Core.Members.Domain.Raah
{
    public class MemberProfile : AuditableDomainBase
    {
        private MemberProfile()
        {
        }

        private MemberProfile(long memberId, JourneyRole journeyRole)
        {
            MemberId = memberId;
            JourneyRole = journeyRole;
            RatingCount = 0;
        }

        public long MemberId { get; private set; }
        public JourneyRole JourneyRole { get; private set; }
        public VehicleType? VehicleType { get; private set; }
        public long? PhotoMediaId { get; private set; }
        public decimal? RatingAverage { get; private set; }
        public int RatingCount { get; private set; }
        public DateTime? ProfileCompletedAtUtc { get; private set; }
        public byte[] RowVersion { get; set; }

        public static MemberProfile Create(long memberId, JourneyRole journeyRole)
            => new(memberId, journeyRole);

        public void ChangeRole(JourneyRole journeyRole)
        {
            JourneyRole = journeyRole;
        }

        public void ChangeVehicle(VehicleType? vehicleType)
        {
            VehicleType = vehicleType;
        }

        public void ChangePhoto(long? photoMediaId)
        {
            PhotoMediaId = photoMediaId;
        }

        public void SetRatingSummary(decimal? average, int count)
        {
            RatingAverage = average;
            RatingCount = count;
        }

        public void MarkCompleted(DateTime completedAtUtc)
        {
            ProfileCompletedAtUtc = completedAtUtc;
        }
    }
}
