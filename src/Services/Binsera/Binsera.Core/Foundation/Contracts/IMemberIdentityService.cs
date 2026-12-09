using Binsera.Core.Foundation.Models;

namespace Binsera.Core.Foundation.Contracts
{
    public interface IMemberIdentityService
    {
        Task<MemberIdentity> GetAsync(long memberId, CancellationToken ct = default);
        Task<MemberIdentity> GetByLoginIdAsync(string loginId, CancellationToken ct = default);
        Task<MemberIdentity> GetByGraphIdAsync(string graphId, CancellationToken ct = default);
        Task<bool> UpdateNameAsync(long memberId, string fullName, CancellationToken ct = default);
        Task<bool> UpdateMobileAsync(long memberId, string mobile, CancellationToken ct = default);
        Task<bool> UpdateEmailAsync(long memberId, string newEmail, CancellationToken ct = default);
        Task<bool> IsEmailInUseAsync(string normalizedEmail, long? excludeMemberId = null, CancellationToken ct = default);
    }
}
