using Binsera.Core.Routes.Models.Raah;

namespace Binsera.Core.Routes.Contracts
{
    public interface IRoutePublicReader
    {
        Task<PublicRouteSummaryDto> GetActiveRouteAsync(long memberId, CancellationToken ct = default);
        Task<PublicRouteSummaryDto> GetRouteAsync(long routeId, CancellationToken ct = default);
    }
}
