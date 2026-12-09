using Binsera.Core.Connections.Contracts.Gateways;
using Binsera.Core.Connections.Models.Raah;
using HautSphere.BuildingBlocks.Application.Attributes;

namespace Binsera.Application.Connections.Services.Gateways
{
    [AutoRegister(includeInterfaces: true)]
    public class NoOpChatLifecycleGateway : IChatLifecycleGateway
    {
        public Task<ConnectionChatState> GetStateAsync(long connectionId, long viewerMemberId, CancellationToken ct = default)
            => Task.FromResult(new ConnectionChatState());

        public Task<long?> OpenChatAsync(long connectionId, string firstMessage, CancellationToken ct = default)
            => Task.FromResult<long?>(null);

        public Task CloseChatAsync(long connectionId, string reason, CancellationToken ct = default)
            => Task.CompletedTask;
    }
}
