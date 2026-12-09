using Binsera.Core.Connections.Models.Raah;
using Binsera.Core.Foundation.Models;

namespace Binsera.Core.Connections.Contracts
{
    public interface IConnectionQueryService
    {
        Task<ProfileResult<ConnectionRequestListResponseDto>> GetReceivedAsync(
            long viewerMemberId,
            ConnectionListQuery query,
            CancellationToken ct = default);

        Task<ProfileResult<ConnectionRequestListResponseDto>> GetSentAsync(
            long viewerMemberId,
            ConnectionListQuery query,
            CancellationToken ct = default);

        Task<ProfileResult<ConnectionListResponseDto>> GetConnectionsAsync(
            long viewerMemberId,
            ConnectionListQuery query,
            CancellationToken ct = default);

        Task<ProfileResult<ConnectionDetailDto>> GetDetailAsync(
            long viewerMemberId,
            long connectionId,
            CancellationToken ct = default);

        Task<ProfileResult<IReadOnlyList<ConnectionHistoryItemDto>>> GetHistoryAsync(
            long viewerMemberId,
            long connectionId,
            CancellationToken ct = default);
    }
}
