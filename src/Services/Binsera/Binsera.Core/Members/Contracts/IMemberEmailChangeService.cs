using Binsera.Core.Foundation.Models;
using Binsera.Core.Members.Models.Raah;

namespace Binsera.Core.Members.Contracts
{
    public interface IMemberEmailChangeService
    {
        Task<ProfileResult<EmailChangeRequestedDto>> RequestAsync(long memberId, string actorName, ChangeEmailRequest request, CancellationToken ct = default);
        Task<ProfileResult<VerifyEmailChangeResponse>> VerifyAsync(string token, CancellationToken ct = default);
    }
}
