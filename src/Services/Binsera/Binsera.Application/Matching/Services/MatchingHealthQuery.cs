using MatchType = Binsera.Core.Matching.Enums.MatchType;
using Binsera.Core.Matching.Contracts;
using Binsera.Core.Matching.Domain.Raah;
using Binsera.Core.Matching.Enums;
using Binsera.Core.Matching.Models.Raah;
using Binsera.Core.Routes.Domain.Raah;
using Binsera.Core.Routes.Enums;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Matching.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class MatchingHealthQuery(IUnitOfWork unitOfWork) : IMatchingHealthQuery
    {
        private readonly IRepository<Route> _routeRepository = unitOfWork.Repository<Route>();
        private readonly IRepository<RouteVersion> _versionRepository = unitOfWork.Repository<RouteVersion>();
        private readonly IRepository<RoutePoint> _pointRepository = unitOfWork.Repository<RoutePoint>();
        private readonly IRepository<RouteLeg> _legRepository = unitOfWork.Repository<RouteLeg>();
        private readonly IRepository<Lead> _leadRepository = unitOfWork.Repository<Lead>();
        private readonly IRepository<LeadLegResult> _legResultRepository = unitOfWork.Repository<LeadLegResult>();
        private readonly IRepository<LeadPointPair> _pointPairRepository = unitOfWork.Repository<LeadPointPair>();

        public async Task<MatchingHealthDto> GetHealthAsync(CancellationToken ct = default)
        {
            var routes = await _routeRepository.TableNoTracking
                .Where(x => x.Status == RouteStatus.Active)
                .ToListAsync(ct);

            var routeIds = routes.Select(x => x.Id).ToList();
            var versions = await _versionRepository.TableNoTracking
                .Where(x => routeIds.Contains(x.RouteId) && x.IsCurrent)
                .ToListAsync(ct);

            var leads = await _leadRepository.TableNoTracking
                .Where(x => x.Status != LeadStatus.WithdrawnBySystem)
                .ToListAsync(ct);

            var leadIds = leads.Select(x => x.Id).ToList();
            var legResults = leadIds.Count == 0
                ? new List<LeadLegResult>()
                : await _legResultRepository.TableNoTracking
                    .Where(x => leadIds.Contains(x.LeadId) && x.Matched)
                    .ToListAsync(ct);

            var routeIdsWithLeads = leads
                .SelectMany(x => new[] { x.ForRouteId, x.MatchedRouteId })
                .ToHashSet();

            var dto = new MatchingHealthDto
            {
                NoLeadRoutes = routes.Count(x => !routeIdsWithLeads.Contains(x.Id)),
                LeadsPerRoute = routes.Count == 0
                    ? 0
                    : Math.Round((decimal)leads.Count / routes.Count, 2),
                LeadToRequestRate = leads.Count == 0
                    ? 0
                    : Math.Round((decimal)leads.Count(x => x.Status == LeadStatus.Requested) / leads.Count, 2),
                RequestToAcceptRate = 0,
                AvgHoursToAnswer = 0,
                SupplyDemand = new SupplyDemandDto
                {
                    SaathiRoutes = routes.Count(x => x.RouteType == RouteType.Saathi),
                    RaahiRoutes = routes.Count(x => x.RouteType == RouteType.Raahi)
                },
                MatchMix = new MatchMixDto
                {
                    Going = new MatchMixLegDto
                    {
                        Full = legResults.Count(x => x.LegType == LegType.Going && x.MatchType == MatchType.FullRoute),
                        Segment = legResults.Count(x => x.LegType == LegType.Going && x.MatchType == MatchType.UsefulSegment)
                    },
                    Return = new MatchMixLegDto
                    {
                        Full = legResults.Count(x => x.LegType == LegType.Return && x.MatchType == MatchType.FullRoute),
                        Segment = legResults.Count(x => x.LegType == LegType.Return && x.MatchType == MatchType.UsefulSegment)
                    }
                }
            };

            var versionByRoute = versions
                .GroupBy(x => x.RouteId)
                .ToDictionary(x => x.Key, x => x.OrderByDescending(v => v.VersionNo).First());

            dto.ByCity = BuildCityHealth(routes, versionByRoute, leads);
            dto.MostUsedStops = await BuildMostUsedStopsAsync(ct);
            dto.UnmatchedStops = await BuildUnmatchedStopsAsync(ct);

            return dto;
        }

        public async Task<IReadOnlyList<UnmatchedStopDto>> GetUnmatchedStopsAsync(CancellationToken ct = default)
        {
            return await BuildUnmatchedStopsAsync(ct);
        }

        private static List<CityHealthDto> BuildCityHealth(
            List<Route> routes,
            Dictionary<long, RouteVersion> versionByRoute,
            List<Lead> leads)
        {
            var cities = new Dictionary<string, CityHealthDto>(StringComparer.OrdinalIgnoreCase);

            foreach (var route in routes)
            {
                if (!versionByRoute.TryGetValue(route.Id, out var version))
                    continue;

                AddCity(cities, version.StartCityName, route.RouteType);
                AddCity(cities, version.EndCityName, route.RouteType);
            }

            foreach (var lead in leads)
            {
                if (string.IsNullOrWhiteSpace(lead.ForStartCity))
                    continue;

                if (!cities.TryGetValue(lead.ForStartCity.Trim(), out var city))
                {
                    city = new CityHealthDto { City = lead.ForStartCity.Trim() };
                    cities[city.City] = city;
                }

                city.Leads++;
            }

            return cities.Values
                .OrderByDescending(x => x.SaathiRoutes + x.RaahiRoutes)
                .ThenBy(x => x.City)
                .ToList();
        }

        private static void AddCity(Dictionary<string, CityHealthDto> cities, string name, RouteType routeType)
        {
            if (string.IsNullOrWhiteSpace(name))
                return;

            if (!cities.TryGetValue(name.Trim(), out var city))
            {
                city = new CityHealthDto { City = name.Trim() };
                cities[city.City] = city;
            }

            if (routeType == RouteType.Saathi)
                city.SaathiRoutes++;
            else
                city.RaahiRoutes++;
        }

        private async Task<List<StopUsageDto>> BuildMostUsedStopsAsync(CancellationToken ct)
        {
            var points = await (
                from point in _pointRepository.TableNoTracking
                join leg in _legRepository.TableNoTracking on point.RouteLegId equals leg.Id
                join version in _versionRepository.TableNoTracking on leg.RouteVersionId equals version.Id
                join route in _routeRepository.TableNoTracking on version.RouteId equals route.Id
                where route.Status == RouteStatus.Active && version.IsCurrent
                select point.Name).ToListAsync(ct);

            return points
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .GroupBy(x => x.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(x => new StopUsageDto { Name = x.Key, Count = x.Count() })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.Name)
                .Take(20)
                .ToList();
        }

        private async Task<List<UnmatchedStopDto>> BuildUnmatchedStopsAsync(CancellationToken ct)
        {
            var points = await (
                from point in _pointRepository.TableNoTracking
                join leg in _legRepository.TableNoTracking on point.RouteLegId equals leg.Id
                join version in _versionRepository.TableNoTracking on leg.RouteVersionId equals version.Id
                join route in _routeRepository.TableNoTracking on version.RouteId equals route.Id
                where route.Status == RouteStatus.Active && version.IsCurrent
                select new { point.Name, point.NormalizedName }).ToListAsync(ct);

            var pairedNames = await _pointPairRepository.TableNoTracking
                .Select(x => new { x.ForPointName, x.MatchedPointName })
                .ToListAsync(ct);

            var matched = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in pairedNames)
            {
                if (!string.IsNullOrWhiteSpace(pair.ForPointName))
                    matched.Add(pair.ForPointName.Trim());
                if (!string.IsNullOrWhiteSpace(pair.MatchedPointName))
                    matched.Add(pair.MatchedPointName.Trim());
            }

            return points
                .Where(x => !string.IsNullOrWhiteSpace(x.Name) && !matched.Contains(x.Name.Trim()))
                .GroupBy(x => x.NormalizedName, StringComparer.OrdinalIgnoreCase)
                .Select(x => new UnmatchedStopDto
                {
                    Name = x.OrderBy(v => v.Name).First().Name.Trim(),
                    Variants = x.Select(v => v.Name.Trim())
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(v => v)
                        .ToList(),
                    RouteCount = x.Count()
                })
                .OrderByDescending(x => x.RouteCount)
                .ThenBy(x => x.Name)
                .Take(50)
                .ToList();
        }
    }
}
