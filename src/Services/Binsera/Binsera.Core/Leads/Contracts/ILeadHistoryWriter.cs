using Binsera.Core.Leads.Enums;

namespace Binsera.Core.Leads.Contracts
{
    public interface ILeadHistoryWriter
    {
        Task AppendAsync(
            long leadId,
            LeadHistoryEventType eventType,
            long? actorMemberId,
            string detail,
            CancellationToken ct = default);
    }
}
