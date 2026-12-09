using Binsera.Core.Leads.Enums;
using HautSphere.BuildingBlocks.Domain;

namespace Binsera.Core.Leads.Domain.Raah
{
    public class LeadHistory : AuditableDomainBase
    {
        private LeadHistory()
        {
        }

        private LeadHistory(
            long leadId,
            LeadHistoryEventType eventType,
            LeadHistoryActorType actorType,
            long? actorMemberId,
            string detail,
            DateTime occurredOnUtc)
        {
            LeadId = leadId;
            EventType = eventType;
            ActorType = actorType;
            ActorMemberId = actorMemberId;
            Detail = detail;
            OccurredOnUtc = occurredOnUtc;
        }

        public long LeadId { get; private set; }
        public LeadHistoryEventType EventType { get; private set; }
        public LeadHistoryActorType ActorType { get; private set; }
        public long? ActorMemberId { get; private set; }
        public string Detail { get; private set; }
        public DateTime OccurredOnUtc { get; private set; }

        public static LeadHistory Create(
            long leadId,
            LeadHistoryEventType eventType,
            LeadHistoryActorType actorType,
            long? actorMemberId,
            string detail,
            DateTime occurredOnUtc)
            => new(leadId, eventType, actorType, actorMemberId, detail, occurredOnUtc);
    }

    public enum LeadHistoryActorType
    {
        Member = 1,
        System = 2
    }
}
