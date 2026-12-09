using Binsera.Core.Leads.Enums;

namespace Binsera.Core.Leads.Contracts.Gateways
{
    public class ConnectionEligibility
    {
        public LeadConnectionState State { get; set; } = LeadConnectionState.None;
        public bool CanConnect { get; set; }
        public int? DaysLeft { get; set; }
        public string DisabledReasonCode { get; set; }
        public string DisabledReasonMessage { get; set; }
        public long? IncomingConnectionId { get; set; }
        public long? OutgoingConnectionId { get; set; }

        public static ConnectionEligibility NotAvailable()
            => new()
            {
                State = LeadConnectionState.None,
                CanConnect = false,
                DisabledReasonCode = "NOT_AVAILABLE",
                DisabledReasonMessage = "Connecting is not available yet."
            };
    }

    public class ConnectionRequestResult
    {
        public bool Success { get; set; }
        public long? ConnectionId { get; set; }
        public string ConnectionNumber { get; set; }
        public string ErrorCode { get; set; }
        public string Message { get; set; }
        public int? DaysLeft { get; set; }
        public long? IncomingConnectionId { get; set; }

        public static ConnectionRequestResult Ok(long connectionId, string connectionNumber)
            => new()
            {
                Success = true,
                ConnectionId = connectionId,
                ConnectionNumber = connectionNumber
            };

        public static ConnectionRequestResult Fail(string errorCode, string message, int? daysLeft = null, long? incomingConnectionId = null)
            => new()
            {
                Success = false,
                ErrorCode = errorCode,
                Message = message,
                DaysLeft = daysLeft,
                IncomingConnectionId = incomingConnectionId
            };
    }

    public interface IConnectionRequestGateway
    {
        Task<ConnectionEligibility> GetEligibilityAsync(
            long viewerMemberId,
            long matchedMemberId,
            long leadId,
            CancellationToken ct = default);

        Task<IReadOnlyDictionary<long, LeadConnectionState>> GetStatesAsync(
            long viewerMemberId,
            IEnumerable<long> matchedMemberIds,
            CancellationToken ct = default);

        Task<ConnectionRequestResult> SendRequestAsync(
            long viewerMemberId,
            long matchedMemberId,
            long leadId,
            CancellationToken ct = default);
    }
}
