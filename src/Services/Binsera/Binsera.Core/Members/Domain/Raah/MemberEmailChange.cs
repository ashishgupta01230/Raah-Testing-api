using Binsera.Core.Members.Enums;
using HautSphere.BuildingBlocks.Domain;

namespace Binsera.Core.Members.Domain.Raah
{
    public class MemberEmailChange : AuditableDomainBase
    {
        private MemberEmailChange()
        {
        }

        private MemberEmailChange(long memberId, string newEmail, string normalizedEmail, string tokenHash, DateTime expiresAtUtc)
        {
            MemberId = memberId;
            NewEmail = newEmail;
            NormalizedEmail = normalizedEmail;
            TokenHash = tokenHash;
            ExpiresAtUtc = expiresAtUtc;
            Status = EmailChangeStatus.Pending;
        }

        public long MemberId { get; private set; }
        public string NewEmail { get; private set; }
        public string NormalizedEmail { get; private set; }
        public string TokenHash { get; private set; }
        public DateTime ExpiresAtUtc { get; private set; }
        public DateTime? ConsumedAtUtc { get; private set; }
        public EmailChangeStatus Status { get; private set; }

        public static MemberEmailChange Create(long memberId, string newEmail, string normalizedEmail, string tokenHash, DateTime expiresAtUtc)
            => new(memberId, newEmail, normalizedEmail, tokenHash, expiresAtUtc);

        public void Cancel()
        {
            Status = EmailChangeStatus.Cancelled;
        }

        public void MarkVerified(DateTime consumedAtUtc)
        {
            Status = EmailChangeStatus.Verified;
            ConsumedAtUtc = consumedAtUtc;
        }

        public void MarkExpired()
        {
            Status = EmailChangeStatus.Expired;
        }
    }
}
