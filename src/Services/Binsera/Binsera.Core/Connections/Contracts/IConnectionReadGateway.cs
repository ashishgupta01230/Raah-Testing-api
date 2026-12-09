using Binsera.Core.Connections.Domain.Raah;
using Binsera.Core.Connections.Models.Raah;

namespace Binsera.Core.Connections.Contracts
{
    public interface IConnectionReadGateway
    {
        Task<Connection> GetOpenConnectionAsync(long memberAId, long memberBId, CancellationToken ct = default);
        Task<Connection> GetForChatAsync(long connectionId, CancellationToken ct = default);
        Task<ConnectionSnapshotDto> GetSnapshotAsync(long connectionId, CancellationToken ct = default);
        Task<bool> IsChatOpenAsync(long connectionId, CancellationToken ct = default);
    }
}
