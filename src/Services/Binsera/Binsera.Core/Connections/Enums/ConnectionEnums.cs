namespace Binsera.Core.Connections.Enums
{
    public enum ConnectionStatus
    {
        Pending = 1,
        Accepted = 2,
        Rejected = 3,
        Withdrawn = 4,
        Expired = 5,
        Disconnected = 6,
        Blocked = 7
    }

    public enum ConnectionEndReason
    {
        SenderWithdrew = 1,
        ReceiverRejected = 2,
        SystemExpiry = 3,
        RouteDeactivated = 4,
        MemberDeactivated = 5,
        MemberBlocked = 6,
        MemberDisconnected = 7
    }

    public enum ConnectionHistoryEventType
    {
        RequestSent = 1,
        Accepted = 2,
        Rejected = 3,
        Withdrawn = 4,
        Expired = 5,
        Disconnected = 6,
        Blocked = 7,
        RouteChanged = 8
    }

    public enum ConnectionActorType
    {
        Member = 1,
        System = 2
    }

    public enum ConnectionDirection
    {
        Received = 1,
        Sent = 2
    }
}
