using Binsera.Core.Matching.Contracts.Gateways;
using Binsera.Core.Matching.Models.Raah;
using Binsera.Core.Routes.Domain.Raah;
using Binsera.Core.Routes.Enums;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Matching.Services.Gateways
{
    [AutoRegister(includeInterfaces: true)]
    public class RouteSnapshotReader(
        IUnitOfWork unitOfWork,
        IMemberStatusReader memberStatusReader) : IRouteSnapshotReader
    {
        private readonly IRepository<Route> _routeRepository = unitOfWork.Repository<Route>();
        private readonly IRepository<RouteVersion> _versionRepository = unitOfWork.Repository<RouteVersion>();
        private readonly IRepository<RouteLeg> _legRepository = unitOfWork.Repository<RouteLeg>();
        private readonly IRepository<RoutePoint> _pointRepository = unitOfWork.Repository<RoutePoint>();
        private readonly IRepository<RouteLegDay> _dayRepository = unitOfWork.Repository<RouteLegDay>();

        public async Task<RouteSnapshot> GetRouteSnapshotAsync(long routeId, CancellationToken ct = default)
        {
            var snapshots = await LoadSnapshotsAsync(
                _routeRepository.TableNoTracking.Where(x => x.Id == routeId),
                ct);

            return snapshots.FirstOrDefault();
        }

        public async Task<IReadOnlyList<RouteSnapshot>> GetActiveSnapshotsForMemberAsync(
            long memberId,
            CancellationToken ct = default)
        {
            return await LoadSnapshotsAsync(
                _routeRepository.TableNoTracking
                    .Where(x => x.MemberId == memberId && x.Status == RouteStatus.Active),
                ct);
        }

        public async Task<IReadOnlyList<RouteSnapshot>> GetAllActiveSnapshotsAsync(CancellationToken ct = default)
        {
            return await LoadSnapshotsAsync(
                _routeRepository.TableNoTracking.Where(x => x.Status == RouteStatus.Active),
                ct);
        }

        public async Task<IReadOnlyList<RouteSnapshot>> GetSnapshotsByRouteIdsAsync(
            IEnumerable<long> routeIds,
            CancellationToken ct = default)
        {
            var ids = routeIds.Distinct().ToList();
            if (ids.Count == 0)
                return Array.Empty<RouteSnapshot>();

            return await LoadSnapshotsAsync(
                _routeRepository.TableNoTracking.Where(x => ids.Contains(x.Id)),
                ct);
        }

        public async Task<IReadOnlyList<RouteSnapshot>> GetCandidateSnapshotsAsync(
            RouteSnapshot route,
            CancellationToken ct = default)
        {
            var oppositeRole = route.Role == RouteType.Saathi ? RouteType.Raahi : RouteType.Saathi;

            var candidates = await (
                from version in _versionRepository.TableNoTracking
                join candidateRoute in _routeRepository.TableNoTracking on version.RouteId equals candidateRoute.Id
                where version.IsCurrent
                    && candidateRoute.Status == RouteStatus.Active
                    && candidateRoute.RouteType == oppositeRole
                    && candidateRoute.Id != route.RouteId
                select new
                {
                    candidateRoute.Id,
                    version.StartCityId,
                    version.StartCityName,
                    version.EndCityId,
                    version.EndCityName
                }).ToListAsync(ct);

            var ids = candidates
                .Where(x => HasCityOverlap(route, x.StartCityId, x.StartCityName, x.EndCityId, x.EndCityName))
                .Select(x => x.Id)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            return await GetSnapshotsByRouteIdsAsync(ids, ct);
        }

        private async Task<IReadOnlyList<RouteSnapshot>> LoadSnapshotsAsync(
            IQueryable<Route> routeQuery,
            CancellationToken ct)
        {
            var routes = await routeQuery
                .OrderBy(x => x.Id)
                .ToListAsync(ct);

            if (routes.Count == 0)
                return Array.Empty<RouteSnapshot>();

            var routeIds = routes.Select(x => x.Id).ToList();
            var versions = await _versionRepository.TableNoTracking
                .Where(x => routeIds.Contains(x.RouteId) && x.IsCurrent)
                .ToListAsync(ct);

            var versionByRoute = versions
                .GroupBy(x => x.RouteId)
                .ToDictionary(x => x.Key, x => x.OrderByDescending(v => v.VersionNo).First());

            var versionIds = versionByRoute.Values.Select(x => x.Id).ToList();
            var legs = await _legRepository.TableNoTracking
                .Where(x => versionIds.Contains(x.RouteVersionId))
                .ToListAsync(ct);

            var legIds = legs.Select(x => x.Id).ToList();
            var points = await _pointRepository.TableNoTracking
                .Where(x => legIds.Contains(x.RouteLegId))
                .OrderBy(x => x.Order)
                .ToListAsync(ct);

            var days = await _dayRepository.TableNoTracking
                .Where(x => legIds.Contains(x.RouteLegId))
                .ToListAsync(ct);

            var statuses = await memberStatusReader.GetStatusesAsync(
                routes.Select(x => x.MemberId),
                ct);

            var pointsByLeg = points
                .GroupBy(x => x.RouteLegId)
                .ToDictionary(x => x.Key, x => x.OrderBy(p => p.Order).ToList());
            var daysByLeg = days
                .GroupBy(x => x.RouteLegId)
                .ToDictionary(x => x.Key, x => x.Select(d => d.DayOfWeek).ToHashSet());

            var result = new List<RouteSnapshot>();
            foreach (var route in routes)
            {
                if (!versionByRoute.TryGetValue(route.Id, out var version))
                    continue;

                statuses.TryGetValue(route.MemberId, out var memberStatus);

                var snapshot = new RouteSnapshot
                {
                    MemberId = route.MemberId,
                    RouteId = route.Id,
                    RouteVersionId = version.Id,
                    Role = route.RouteType,
                    RouteStatus = route.Status,
                    MemberStatus = memberStatus,
                    StartCityId = version.StartCityId,
                    EndCityId = version.EndCityId,
                    StartCityName = version.StartCityName,
                    EndCityName = version.EndCityName
                };

                foreach (var leg in legs.Where(x => x.RouteVersionId == version.Id))
                {
                    var legSnapshot = new LegSnapshot
                    {
                        LegType = leg.LegType,
                        DepartureMin = leg.DepartureTimeMinutes ?? 0,
                        Points = pointsByLeg.TryGetValue(leg.Id, out var pts)
                            ? pts.Select(p => new PointSnapshot { Order = p.Order, Name = p.Name }).ToList()
                            : new List<PointSnapshot>(),
                        Days = daysByLeg.TryGetValue(leg.Id, out var d)
                            ? d
                            : new HashSet<TravelDay>()
                    };

                    if (leg.LegType == LegType.Going)
                        snapshot.Going = legSnapshot;
                    else
                        snapshot.Return = legSnapshot;
                }

                result.Add(snapshot);
            }

            return result;
        }

        private static bool HasCityOverlap(
            RouteSnapshot route,
            int? startCityId,
            string startCityName,
            int? endCityId,
            string endCityName)
        {
            var mine = CityKeys(route.StartCityId, route.StartCityName, route.EndCityId, route.EndCityName);
            var theirs = CityKeys(startCityId, startCityName, endCityId, endCityName);
            return mine.Overlaps(theirs);
        }

        private static HashSet<string> CityKeys(int? startId, string startName, int? endId, string endName)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (startId.HasValue)
                set.Add($"id:{startId.Value}");
            else if (!string.IsNullOrWhiteSpace(startName))
                set.Add($"name:{startName.Trim()}");

            if (endId.HasValue)
                set.Add($"id:{endId.Value}");
            else if (!string.IsNullOrWhiteSpace(endName))
                set.Add($"name:{endName.Trim()}");

            return set;
        }
    }
}
