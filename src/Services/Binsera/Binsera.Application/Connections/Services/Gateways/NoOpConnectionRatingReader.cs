using Binsera.Core.Connections.Contracts.Gateways;
using Binsera.Core.Connections.Models.Raah;
using HautSphere.BuildingBlocks.Application.Attributes;

namespace Binsera.Application.Connections.Services.Gateways
{
    [AutoRegister(includeInterfaces: true)]
    public class NoOpConnectionRatingReader : IConnectionRatingReader
    {
        public Task<ConnectionRatingState> GetAsync(
            long connectionId,
            long viewerMemberId,
            CancellationToken ct = default)
            => Task.FromResult(new ConnectionRatingState());
    }
}
