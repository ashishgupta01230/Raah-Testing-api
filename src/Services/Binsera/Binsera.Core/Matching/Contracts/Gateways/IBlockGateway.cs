using Binsera.Core.Matching.Models.Raah;

namespace Binsera.Core.Matching.Contracts.Gateways
{
    public interface IBlockGateway
    {
        Task<bool> IsBlockedPairAsync(long memberAId, long memberBId, CancellationToken ct = default);
        Task<IReadOnlySet<long>> GetBlockedMemberIdsAsync(long memberId, CancellationToken ct = default);
    }
}
