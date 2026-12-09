namespace Binsera.Core.Members.Models.Raah
{
    public class RoleChangePreflightDto
    {
        public string CurrentRole { get; set; }
        public IReadOnlyList<string> TargetRoles { get; set; }
        public bool HasActiveRoute { get; set; }
        public ActiveRouteSummaryDto ActiveRouteSummary { get; set; }
        public bool WillWithdrawLeads { get; set; }
        public bool WillWithdrawPendingRequests { get; set; }
        public bool KeepsConnections { get; set; }
        public bool RequiresVehicle { get; set; }
    }

    public class ActiveRouteSummaryDto
    {
        public string RouteNumber { get; set; }
        public string StartCity { get; set; }
        public string EndCity { get; set; }
    }

    public class ProfileOptionsDto
    {
        public IReadOnlyList<ProfileOptionDto> VehicleTypes { get; set; }
        public int PhotoMaxMb { get; set; }
        public int NameMin { get; set; }
        public int NameMax { get; set; }
        public int RatingThreshold { get; set; }
        public int EmailChangeLinkHours { get; set; }
        public int EmailResendCooldownSeconds { get; set; }
    }

    public class ProfileOptionDto
    {
        public string Value { get; set; }
        public string Label { get; set; }
    }

    public class PublicMemberProfileDto
    {
        public long MemberId { get; set; }
        public string FullName { get; set; }
        public string PhotoUrl { get; set; }
        public string Gender { get; set; }
        public string JourneyRole { get; set; }
        public string Vehicle { get; set; }
        public bool EmailVerifiedBadge { get; set; }
        public RatingSummaryDto Rating { get; set; }
        public DateTime MemberSince { get; set; }
        public PublicRouteSummaryDto CurrentRoute { get; set; }
    }

    public class PublicRouteSummaryDto
    {
        public string RouteNumber { get; set; }
        public string StartCity { get; set; }
        public string EndCity { get; set; }
        public PublicLegDto Going { get; set; }
        public PublicLegDto Return { get; set; }
    }

    public class PublicLegDto
    {
        public IReadOnlyList<PublicPointDto> Points { get; set; }
        public IReadOnlyList<string> Days { get; set; }
        public string DepartureTime { get; set; }
    }

    public class PublicPointDto
    {
        public int Order { get; set; }
        public string Name { get; set; }
    }
}
