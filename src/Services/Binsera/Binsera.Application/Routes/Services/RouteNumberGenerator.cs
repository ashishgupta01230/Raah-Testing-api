using Binsera.Core.Routes.Contracts;
using Binsera.Core.Routes.Domain.Raah;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Routes.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class RouteNumberGenerator(IUnitOfWork unitOfWork) : IRouteNumberGenerator
    {
        private readonly IRepository<Route> _routeRepository = unitOfWork.Repository<Route>();

        public async Task<string> NextAsync(CancellationToken ct = default)
        {
            var numbers = await _routeRepository.TableNoTracking
                .Select(x => x.RouteNumber)
                .ToListAsync(ct);

            var next = numbers
                .Select(ParseNumber)
                .DefaultIfEmpty(0)
                .Max() + 1;

            return $"RTE-{next:D6}";
        }

        private static long ParseNumber(string routeNumber)
        {
            if (string.IsNullOrWhiteSpace(routeNumber))
                return 0;

            var parts = routeNumber.Split('-');
            return parts.Length == 2 && long.TryParse(parts[1], out var value) ? value : 0;
        }
    }
}
