using Binsera.Core.Connections.Enums;
using HautSphere.BuildingBlocks.Domain;

namespace Binsera.Core.Connections.Domain.Raah
{
    public class Connection : AuditableDomainBase
    {
        private Connection()
        {
        }

        private Connection(
            string connectionNumber,
            long senderMemberId,
            long receiverMemberId,
            long leadId,
            string requestMessage,
            DateTime sentOnUtc,
            DateTime expiresOnUtc)
        {
            ConnectionNumber = connectionNumber;
            SenderMemberId = senderMemberId;
            ReceiverMemberId = receiverMemberId;
            LowerMemberId = Math.Min(senderMemberId, receiverMemberId);
            HigherMemberId = Math.Max(senderMemberId, receiverMemberId);
            LeadId = leadId;
            Status = ConnectionStatus.Pending;
            RequestMessage = requestMessage;
            SentOnUtc = sentOnUtc;
            ExpiresOnUtc = expiresOnUtc;
        }

        public string ConnectionNumber { get; private set; }
        public long SenderMemberId { get; private set; }
        public long ReceiverMemberId { get; private set; }
        public long LowerMemberId { get; private set; }
        public long HigherMemberId { get; private set; }
        public long LeadId { get; private set; }
        public ConnectionStatus Status { get; private set; }
        public string RequestMessage { get; private set; }
        public DateTime SentOnUtc { get; private set; }
        public DateTime ExpiresOnUtc { get; private set; }
        public DateTime? RespondedOnUtc { get; private set; }
        public DateTime? EndedOnUtc { get; private set; }
        public long? EndedByMemberId { get; private set; }
        public ConnectionEndReason? EndReason { get; private set; }
        public string SenderRouteNumber { get; private set; }
        public string ReceiverRouteNumber { get; private set; }
        public long? SenderRouteVersion { get; private set; }
        public long? ReceiverRouteVersion { get; private set; }
        public string SenderRouteSnapshotJson { get; private set; }
        public string ReceiverRouteSnapshotJson { get; private set; }
        public string MatchSnapshotJson { get; private set; }

        public static Connection Create(
            string connectionNumber,
            long senderMemberId,
            long receiverMemberId,
            long leadId,
            string requestMessage,
            DateTime sentOnUtc,
            DateTime expiresOnUtc)
            => new(connectionNumber, senderMemberId, receiverMemberId, leadId, requestMessage, sentOnUtc, expiresOnUtc);

        public void ApplySnapshots(
            string senderRouteNumber,
            string receiverRouteNumber,
            long? senderRouteVersion,
            long? receiverRouteVersion,
            string senderRouteSnapshotJson,
            string receiverRouteSnapshotJson,
            string matchSnapshotJson)
        {
            SenderRouteNumber = senderRouteNumber;
            ReceiverRouteNumber = receiverRouteNumber;
            SenderRouteVersion = senderRouteVersion;
            ReceiverRouteVersion = receiverRouteVersion;
            SenderRouteSnapshotJson = senderRouteSnapshotJson;
            ReceiverRouteSnapshotJson = receiverRouteSnapshotJson;
            MatchSnapshotJson = matchSnapshotJson;
        }

        public void Accept(DateTime respondedOnUtc)
        {
            Status = ConnectionStatus.Accepted;
            RespondedOnUtc = respondedOnUtc;
        }

        public void Reject(DateTime respondedOnUtc)
        {
            Status = ConnectionStatus.Rejected;
            RespondedOnUtc = respondedOnUtc;
            EndedOnUtc = respondedOnUtc;
            EndReason = ConnectionEndReason.ReceiverRejected;
        }

        public void Withdraw(DateTime endedOnUtc, long? endedByMemberId, ConnectionEndReason reason)
        {
            Status = ConnectionStatus.Withdrawn;
            EndedOnUtc = endedOnUtc;
            EndedByMemberId = endedByMemberId;
            EndReason = reason;
        }

        public void Expire(DateTime endedOnUtc)
        {
            Status = ConnectionStatus.Expired;
            EndedOnUtc = endedOnUtc;
            EndedByMemberId = null;
            EndReason = ConnectionEndReason.SystemExpiry;
        }

        public void Disconnect(DateTime endedOnUtc, long? endedByMemberId, ConnectionEndReason reason)
        {
            Status = ConnectionStatus.Disconnected;
            EndedOnUtc = endedOnUtc;
            EndedByMemberId = endedByMemberId;
            EndReason = reason;
        }

        public void Block(DateTime endedOnUtc, long? endedByMemberId)
        {
            Status = ConnectionStatus.Blocked;
            EndedOnUtc = endedOnUtc;
            EndedByMemberId = endedByMemberId;
            EndReason = ConnectionEndReason.MemberBlocked;
        }
    }
}
