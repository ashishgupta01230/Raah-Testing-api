using Binsera.Core.Connections.Models.Raah;

namespace Binsera.Core.Connections.Contracts.Gateways
{
    public interface IConnectionRatingReader
    {
        Task<ConnectionRatingState> GetAsync(long connectionId, long viewerMemberId, CancellationToken ct = default);
    }
}
