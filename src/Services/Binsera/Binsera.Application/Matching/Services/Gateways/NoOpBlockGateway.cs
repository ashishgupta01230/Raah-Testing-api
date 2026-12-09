using Binsera.Core.Matching.Contracts.Gateways;
using HautSphere.BuildingBlocks.Application.Attributes;

namespace Binsera.Application.Matching.Services.Gateways
{
    [AutoRegister(includeInterfaces: true)]
    public class NoOpBlockGateway : IBlockGateway
    {
        public Task<bool> IsBlockedPairAsync(long memberAId, long memberBId, CancellationToken ct = default)
            => Task.FromResult(false);

        public Task<IReadOnlySet<long>> GetBlockedMemberIdsAsync(long memberId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlySet<long>>(new HashSet<long>());
    }
}
