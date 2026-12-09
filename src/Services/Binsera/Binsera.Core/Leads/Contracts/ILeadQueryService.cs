using Binsera.Core.Foundation.Models;
using Binsera.Core.Leads.Models.Raah;

namespace Binsera.Core.Leads.Contracts
{
    public interface ILeadQueryService
    {
        Task<ProfileResult<LeadListResponseDto>> GetListAsync(
            long viewerMemberId,
            LeadListQuery query,
            CancellationToken ct = default);

        Task<ProfileResult<LeadListResponseDto>> GetDismissedAsync(
            long viewerMemberId,
            int? limit,
            string cursor,
            CancellationToken ct = default);

        Task<ProfileResult<LeadDetailDto>> GetDetailAsync(
            long viewerMemberId,
            long leadId,
            CancellationToken ct = default);

        Task<ProfileResult<IReadOnlyList<LeadHistoryItemDto>>> GetHistoryAsync(
            long viewerMemberId,
            long leadId,
            CancellationToken ct = default);
    }
}
