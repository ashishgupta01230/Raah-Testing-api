using Binsera.Core.Foundation.Models;
using Binsera.Core.Leads.Models.Raah;

namespace Binsera.Core.Leads.Contracts
{
    public interface ILeadLifecycleService
    {
        Task<ProfileResult<DismissResultDto>> DismissAsync(
            long viewerMemberId,
            long leadId,
            CancellationToken ct = default);

        Task<ProfileResult<UndoDismissResultDto>> UndoDismissAsync(
            long viewerMemberId,
            long leadId,
            CancellationToken ct = default);

        Task<ProfileResult<ConnectPreflightDto>> GetConnectPreflightAsync(
            long viewerMemberId,
            long leadId,
            CancellationToken ct = default);

        Task<ProfileResult<ConnectResultDto>> ConnectAsync(
            long viewerMemberId,
            long leadId,
            CancellationToken ct = default);
    }
}
