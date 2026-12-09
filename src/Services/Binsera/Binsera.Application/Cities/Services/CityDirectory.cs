using Binsera.Core.Cities.Contracts;
using Binsera.Core.Master.Domain;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Cities.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class CityDirectory(IUnitOfWork unitOfWork) : ICityDirectory
    {
        private readonly IRepository<CityView> _cityRepository = unitOfWork.Repository<CityView>();

        public async Task<IReadOnlyList<CityInfo>> GetActiveCitiesAsync(string search = null, CancellationToken ct = default)
        {
            var query = _cityRepository.TableNoTracking.Where(x => x.Active);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(x => x.CityName.Contains(term));
            }

            return await query
                .OrderBy(x => x.CityName)
                .Select(x => new CityInfo { Id = (int)x.Id, Name = x.CityName })
                .ToListAsync(ct);
        }

        public async Task<bool> IsActiveCityAsync(int cityId, CancellationToken ct = default)
            => await _cityRepository.TableNoTracking.AnyAsync(x => x.Id == cityId && x.Active, ct);

        public async Task<CityInfo> GetCityAsync(int cityId, CancellationToken ct = default)
        {
            var city = await _cityRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.Id == cityId, ct);

            return city == null ? null : new CityInfo { Id = (int)city.Id, Name = city.CityName };
        }
    }
}
