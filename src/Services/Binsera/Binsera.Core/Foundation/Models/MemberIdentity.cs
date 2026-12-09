namespace Binsera.Core.Foundation.Models
{
    public class MemberIdentity
    {
        public long MemberId { get; set; }
        public string LoginId { get; set; }
        public string MemberGraphId { get; set; }
        public string MemberNumber { get; set; }
        public string FullName { get; set; }
        public string Gender { get; set; }
        public string Email { get; set; }
        public string Mobile { get; set; }
        public bool EmailVerified { get; set; }
        public string MemberStatus { get; set; }
        public DateTime MemberSince { get; set; }
    }
}
