using Binsera.Core.Cities.Contracts;
using Binsera.Core.Members.Contracts.Gateways;
using Binsera.Core.Routes.Contracts.Gateways;
using Binsera.Core.Routes.Domain.Raah;
using Binsera.Core.Routes.Enums;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Routes.Services.Gateways
{
    [AutoRegister(includeInterfaces: true)]
    public class ActiveRouteGateway(
        IUnitOfWork unitOfWork,
        ILeadWithdrawalGateway leadWithdrawalGateway,
        ICityDirectory cityDirectory) : IActiveRouteGateway
    {
        private readonly IRepository<Route> _routeRepository = unitOfWork.Repository<Route>();
        private readonly IRepository<RouteVersion> _versionRepository = unitOfWork.Repository<RouteVersion>();

        public async Task<ActiveRouteSummary> GetActiveRouteSummaryAsync(long memberId, CancellationToken ct = default)
        {
            var route = await _routeRepository.TableNoTracking
                .Where(x => x.MemberId == memberId && x.Status == RouteStatus.Active)
                .OrderByDescending(x => x.ActiveSinceUtc)
                .FirstOrDefaultAsync(ct);

            if (route == null)
                return null;

            var version = await GetCurrentVersionAsync(route.Id, ct);

            var startCity = version?.StartCityName;
            var endCity = version?.EndCityName;

            if (version?.StartCityId != null && string.IsNullOrWhiteSpace(startCity))
                startCity = (await cityDirectory.GetCityAsync(version.StartCityId.Value, ct))?.Name;

            if (version?.EndCityId != null && string.IsNullOrWhiteSpace(endCity))
                endCity = (await cityDirectory.GetCityAsync(version.EndCityId.Value, ct))?.Name;

            return new ActiveRouteSummary
            {
                RouteId = route.Id,
                RouteNumber = route.RouteNumber,
                StartCity = startCity,
                EndCity = endCity
            };
        }

        public async Task<RouteDeactivationResult> DeactivateActiveRouteAsync(long memberId, CancellationToken ct = default)
        {
            var route = await _routeRepository.Table
                .Where(x => x.MemberId == memberId && x.Status == RouteStatus.Active)
                .OrderByDescending(x => x.ActiveSinceUtc)
                .FirstOrDefaultAsync(ct);

            if (route == null)
                return new RouteDeactivationResult { Deactivated = false };

            var now = DateTime.UtcNow;
            route.Deactivate(now, RouteDeactivationReason.Member);
            await _routeRepository.Save(route);

            var version = await GetCurrentVersionAsync(route.Id, ct);
            if (version != null)
            {
                version.Deactivate(now);
                await _versionRepository.Save(version);
            }

            var withdrawn = await leadWithdrawalGateway.WithdrawAllForRouteAsync(route.Id, ct);

            return new RouteDeactivationResult
            {
                Deactivated = true,
                WithdrawnRequestCount = withdrawn,
                ClosedConnectionCount = 0
            };
        }

        private async Task<RouteVersion> GetCurrentVersionAsync(long routeId, CancellationToken ct)
        {
            return await _versionRepository.TableNoTracking
                .Where(x => x.RouteId == routeId && x.IsCurrent)
                .OrderByDescending(x => x.VersionNo)
                .FirstOrDefaultAsync(ct)
                ?? await _versionRepository.TableNoTracking
                    .Where(x => x.RouteId == routeId)
                    .OrderByDescending(x => x.VersionNo)
                    .FirstOrDefaultAsync(ct);
        }
    }
}
