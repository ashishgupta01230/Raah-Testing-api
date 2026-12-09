using Binsera.Core.Connections.Contracts.Gateways;
using HautSphere.BuildingBlocks.Application.Attributes;

namespace Binsera.Application.Connections.Services.Gateways
{
    [AutoRegister(includeInterfaces: true)]
    public class NoOpNotificationGateway : INotificationGateway
    {
        public Task NotifyAsync(
            long recipientMemberId,
            string eventType,
            long connectionId,
            string message,
            CancellationToken ct = default)
            => Task.CompletedTask;
    }
}
