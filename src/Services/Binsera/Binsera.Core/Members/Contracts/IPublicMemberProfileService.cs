using Binsera.Core.Foundation.Models;
using Binsera.Core.Members.Models.Raah;

namespace Binsera.Core.Members.Contracts
{
    public interface IPublicMemberProfileService
    {
        Task<ProfileResult<PublicMemberProfileDto>> GetAsync(long memberId, long? viewerMemberId, CancellationToken ct = default);
    }
}
