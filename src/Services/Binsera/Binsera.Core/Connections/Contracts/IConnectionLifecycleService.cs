using Binsera.Core.Connections.Models.Raah;
using Binsera.Core.Foundation.Models;

namespace Binsera.Core.Connections.Contracts
{
    public interface IConnectionLifecycleService
    {
        Task<ProfileResult<ConnectionActionResultDto>> AcceptAsync(
            long viewerMemberId,
            long connectionId,
            CancellationToken ct = default);

        Task<ProfileResult<ConnectionActionResultDto>> RejectAsync(
            long viewerMemberId,
            long connectionId,
            CancellationToken ct = default);

        Task<ProfileResult<ConnectionActionResultDto>> WithdrawAsync(
            long viewerMemberId,
            long connectionId,
            CancellationToken ct = default);

        Task<ProfileResult<ConnectionActionResultDto>> DisconnectAsync(
            long viewerMemberId,
            long connectionId,
            CancellationToken ct = default);
    }
}
