namespace Binsera.Core.Connections.Contracts.Gateways
{
    public interface INotificationGateway
    {
        Task NotifyAsync(
            long recipientMemberId,
            string eventType,
            long connectionId,
            string message,
            CancellationToken ct = default);
    }
}
