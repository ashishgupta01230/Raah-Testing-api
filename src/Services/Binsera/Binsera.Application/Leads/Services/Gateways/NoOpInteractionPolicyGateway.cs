using Binsera.Core.Leads.Contracts.Gateways;
using HautSphere.BuildingBlocks.Application.Attributes;

namespace Binsera.Application.Leads.Services.Gateways
{
    [AutoRegister(includeInterfaces: true)]
    public class NoOpInteractionPolicyGateway : IInteractionPolicyGateway
    {
        public Task<bool> CanBlockAsync(long viewerMemberId, long matchedMemberId, CancellationToken ct = default)
            => Task.FromResult(false);

        public Task<bool> CanReportAsync(long viewerMemberId, long matchedMemberId, CancellationToken ct = default)
            => Task.FromResult(false);

        public Task<bool> IsBlockedPairAsync(long viewerMemberId, long matchedMemberId, CancellationToken ct = default)
            => Task.FromResult(false);
    }
}
