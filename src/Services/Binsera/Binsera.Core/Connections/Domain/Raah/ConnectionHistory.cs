using Binsera.Core.Connections.Enums;
using HautSphere.BuildingBlocks.Domain;

namespace Binsera.Core.Connections.Domain.Raah
{
    public class ConnectionHistory : AuditableDomainBase
    {
        private ConnectionHistory()
        {
        }

        private ConnectionHistory(
            long connectionId,
            ConnectionHistoryEventType eventType,
            ConnectionActorType actorType,
            long? actorMemberId,
            string detail,
            DateTime occurredOnUtc)
        {
            ConnectionId = connectionId;
            EventType = eventType;
            ActorType = actorType;
            ActorMemberId = actorMemberId;
            Detail = detail;
            OccurredOnUtc = occurredOnUtc;
        }

        public long ConnectionId { get; private set; }
        public ConnectionHistoryEventType EventType { get; private set; }
        public ConnectionActorType ActorType { get; private set; }
        public long? ActorMemberId { get; private set; }
        public string Detail { get; private set; }
        public DateTime OccurredOnUtc { get; private set; }

        public static ConnectionHistory Create(
            long connectionId,
            ConnectionHistoryEventType eventType,
            ConnectionActorType actorType,
            long? actorMemberId,
            string detail,
            DateTime occurredOnUtc)
            => new(connectionId, eventType, actorType, actorMemberId, detail, occurredOnUtc);
    }
}
