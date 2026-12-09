using Binsera.Core.Leads.Models.Raah;

namespace Binsera.Core.Leads.Contracts
{
    public interface ILeadSnapshotReader
    {
        Task<LeadRequestSnapshot> GetForRequestAsync(
            long leadId,
            long senderMemberId,
            CancellationToken ct = default);
    }
}
