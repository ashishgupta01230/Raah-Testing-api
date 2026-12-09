using Binsera.Core.Connections.Models.Raah;

namespace Binsera.Core.Connections.Contracts.Gateways
{
    public interface IChatLifecycleGateway
    {
        Task<ConnectionChatState> GetStateAsync(long connectionId, long viewerMemberId, CancellationToken ct = default);
        Task<long?> OpenChatAsync(long connectionId, string firstMessage, CancellationToken ct = default);
        Task CloseChatAsync(long connectionId, string reason, CancellationToken ct = default);
    }
}
