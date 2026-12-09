using Binsera.Core.Leads.Models.Raah;
using Binsera.Core.Members.Models.Raah;

namespace Binsera.Core.Connections.Models.Raah
{
    public class ConnectionEligibilityDto
    {
        public string State { get; set; }
        public bool CanConnect { get; set; }
        public int? DaysLeft { get; set; }
        public string DisabledReasonCode { get; set; }
        public string DisabledReasonMessage { get; set; }
        public string RequestMessage { get; set; }
        public long? IncomingConnectionId { get; set; }
        public long? OutgoingConnectionId { get; set; }
    }

    public class PublicConnectionStateDto
    {
        public long OtherMemberId { get; set; }
        public string State { get; set; }
        public bool CanConnect { get; set; }
        public int? DaysLeft { get; set; }
        public long? OutgoingConnectionId { get; set; }
        public long? IncomingConnectionId { get; set; }
    }

    public class ConnectionMatchPointDto
    {
        public int Order { get; set; }
        public string Name { get; set; }
        public string MatchedName { get; set; }
    }

    public class LegMatchSummaryDto
    {
        public string LegType { get; set; }
        public string MatchType { get; set; }
        public List<ConnectionMatchPointDto> SharedPoints { get; set; } = new();
        public List<string> CommonDays { get; set; } = new();
        public string SenderTime { get; set; }
        public string ReceiverTime { get; set; }
        public int TimeGapMinutes { get; set; }
    }

    public class ConnectionMatchSummaryDto
    {
        public LegMatchSummaryDto Going { get; set; }
        public LegMatchSummaryDto Return { get; set; }
    }

    public class ConnectionRequestActionsDto
    {
        public bool CanAccept { get; set; }
        public bool CanReject { get; set; }
        public bool CanWithdraw { get; set; }
    }

    public class ConnectionRequestListItemDto
    {
        public long ConnectionId { get; set; }
        public string ConnectionNumber { get; set; }
        public string Direction { get; set; }
        public string Status { get; set; }
        public string StatusLabel { get; set; }
        public PublicMemberCardDto OtherMember { get; set; }
        public string RequestMessage { get; set; }
        public DateTime SentOn { get; set; }
        public DateTime ExpiresOn { get; set; }
        public int? DaysLeft { get; set; }
        public DateTime? RespondedOn { get; set; }
        public ConnectionMatchSummaryDto MatchSummary { get; set; }
        public bool RouteChangedSinceRequest { get; set; }
        public ConnectionRequestActionsDto Actions { get; set; } = new();
    }

    public class ConnectionChatDto
    {
        public long? ChatId { get; set; }
        public bool IsOpen { get; set; }
        public bool CanOpen { get; set; }
    }

    public class ConnectionRatingDto
    {
        public bool CanRate { get; set; }
        public bool AlreadyRated { get; set; }
    }

    public class ConnectionListItemDto
    {
        public long ConnectionId { get; set; }
        public string ConnectionNumber { get; set; }
        public string Status { get; set; }
        public string StatusLabel { get; set; }
        public PublicMemberCardDto OtherMember { get; set; }
        public DateTime AcceptedOn { get; set; }
        public DateTime? EndedOn { get; set; }
        public ConnectionChatDto Chat { get; set; } = new();
    }

    public class ConnectionListMetaDto
    {
        public int PageSize { get; set; }
        public int Shown { get; set; }
        public bool HasMore { get; set; }
        public string NextCursor { get; set; }
    }

    public class ConnectionRequestListResponseDto
    {
        public List<ConnectionRequestListItemDto> Items { get; set; } = new();
        public ConnectionListMetaDto Meta { get; set; }
    }

    public class ConnectionListResponseDto
    {
        public List<ConnectionListItemDto> Items { get; set; } = new();
        public ConnectionListMetaDto Meta { get; set; }
    }

    public class ConnectionDetailActionsDto
    {
        public bool CanAccept { get; set; }
        public bool CanReject { get; set; }
        public bool CanWithdraw { get; set; }
        public bool CanDisconnect { get; set; }
        public bool CanBlock { get; set; }
        public bool CanReport { get; set; }
        public bool CanOpenChat { get; set; }
        public bool CanRate { get; set; }
    }

    public class ConnectionRoutePairDto
    {
        public PublicRouteSummaryDto Sender { get; set; }
        public PublicRouteSummaryDto Receiver { get; set; }
    }

    public class ConnectionDetailDto
    {
        public long ConnectionId { get; set; }
        public string ConnectionNumber { get; set; }
        public string Status { get; set; }
        public string StatusLabel { get; set; }
        public string ViewerRole { get; set; }
        public PublicMemberProfileDto OtherMember { get; set; }
        public string RequestMessage { get; set; }
        public DateTime SentOn { get; set; }
        public DateTime? RespondedOn { get; set; }
        public DateTime ExpiresOn { get; set; }
        public DateTime? EndedOn { get; set; }
        public string EndedBy { get; set; }
        public ConnectionRoutePairDto RouteAtRequest { get; set; }
        public ConnectionRoutePairDto CurrentRoutes { get; set; }
        public bool RouteChangedSinceRequest { get; set; }
        public ConnectionMatchSummaryDto MatchAtRequest { get; set; }
        public ConnectionChatDto Chat { get; set; } = new();
        public ConnectionRatingDto Rating { get; set; } = new();
        public ConnectionDetailActionsDto Actions { get; set; } = new();
    }

    public class ConnectionActionResultDto
    {
        public long ConnectionId { get; set; }
        public string ConnectionNumber { get; set; }
        public string Status { get; set; }
        public string StatusLabel { get; set; }
        public string OtherMemberName { get; set; }
        public long? ChatId { get; set; }
    }

    public class SendRequestResultDto
    {
        public long ConnectionId { get; set; }
        public string ConnectionNumber { get; set; }
        public string ConnectionStatus { get; set; }
        public string LeadStatus { get; set; }
    }

    public class ConnectionHistoryItemDto
    {
        public DateTime OccurredOnUtc { get; set; }
        public string EventType { get; set; }
        public string Actor { get; set; }
        public string Detail { get; set; }
    }

    public class ConnectionListQuery
    {
        public string Status { get; set; }
        public int? Limit { get; set; }
        public string Cursor { get; set; }
    }

    public class ConnectionChatState
    {
        public long? ChatId { get; set; }
        public bool IsOpen { get; set; }
    }

    public class ConnectionRatingState
    {
        public bool CanRate { get; set; }
        public bool AlreadyRated { get; set; }
    }

    public class ConnectionSnapshotDto
    {
        public long ConnectionId { get; set; }
        public string ConnectionNumber { get; set; }
        public long SenderMemberId { get; set; }
        public long ReceiverMemberId { get; set; }
        public string Status { get; set; }
        public string SenderRouteSnapshotJson { get; set; }
        public string ReceiverRouteSnapshotJson { get; set; }
        public string MatchSnapshotJson { get; set; }
    }
}
