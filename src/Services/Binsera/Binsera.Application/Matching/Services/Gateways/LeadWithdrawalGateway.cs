using Binsera.Core.Matching.Contracts;
using Binsera.Core.Routes.Contracts.Gateways;
using HautSphere.BuildingBlocks.Application.Attributes;

namespace Binsera.Application.Matching.Services.Gateways
{
    [AutoRegister(includeInterfaces: true)]
    public class LeadWithdrawalGateway(ILeadWriter leadWriter) : ILeadWithdrawalGateway
    {
        public Task<int> WithdrawAllForRouteAsync(long routeId, CancellationToken ct = default)
            => leadWriter.WithdrawForRouteAsync(routeId, ct);

        public Task<int> WithdrawNoLongerMatchingAsync(long routeId, long routeVersionId, CancellationToken ct = default)
            => leadWriter.WithdrawNoLongerMatchingAsync(routeId, routeVersionId, ct);

        public Task<int> WithdrawReturnOnlyLeadsAsync(long routeId, long routeVersionId, CancellationToken ct = default)
            => leadWriter.WithdrawReturnOnlyLeadsAsync(routeId, routeVersionId, ct);
    }
}
