using Binsera.Core.Cities.Contracts;
using HautSphere.BuildingBlocks.Application.Attributes;

namespace Binsera.Application.Cities.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class PendingCityRequestService(ICityDirectory cityDirectory) : ICityRequestService
    {
        public async Task<CityRequestResult> SubmitAsync(long memberId, string cityName, CancellationToken ct = default)
        {
            var name = cityName?.Trim();
            if (string.IsNullOrWhiteSpace(name) || name.Length < 2 || name.Length > 120)
                return CityRequestResult.Fail("ROUTE_CITY_REQUIRED", "Enter the city name.");

            var cities = await cityDirectory.GetActiveCitiesAsync(name, ct);
            var exists = cities.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            if (exists)
                return CityRequestResult.Fail("CITY_ALREADY_EXISTS", "This city is already listed.");

            return CityRequestResult.Ok();
        }
    }
}
