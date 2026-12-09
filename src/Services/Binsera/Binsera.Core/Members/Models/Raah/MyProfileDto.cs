namespace Binsera.Core.Members.Models.Raah
{
    public class MyProfileDto
    {
        public long MemberId { get; set; }
        public string MemberNumber { get; set; }
        public string FullName { get; set; }
        public string PhotoUrl { get; set; }
        public long? PhotoMediaId { get; set; }
        public string Gender { get; set; }
        public string Email { get; set; }
        public string Mobile { get; set; }
        public string JourneyRole { get; set; }
        public string Vehicle { get; set; }
        public bool EmailVerified { get; set; }
        public string MemberStatus { get; set; }
        public DateTime MemberSince { get; set; }
        public RatingSummaryDto Rating { get; set; }
        public bool ProfileComplete { get; set; }
        public ProfileFlagsDto Flags { get; set; }
    }

    public class RatingSummaryDto
    {
        public decimal? Average { get; set; }
        public int Count { get; set; }
        public bool IsNewMember { get; set; }
        public int Threshold { get; set; }
    }

    public class ProfileFlagsDto
    {
        public bool CanEditGender { get; set; }
        public bool CanChangeRole { get; set; }
        public bool HasActiveRoute { get; set; }
    }
}
