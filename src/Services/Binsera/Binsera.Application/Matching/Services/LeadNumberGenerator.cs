using Binsera.Core.Matching.Contracts;
using Binsera.Core.Matching.Domain.Raah;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Matching.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class LeadNumberGenerator(IUnitOfWork unitOfWork) : ILeadNumberGenerator
    {
        private readonly IRepository<Lead> _leadRepository = unitOfWork.Repository<Lead>();

        public async Task<string> NextAsync(CancellationToken ct = default)
        {
            var numbers = await _leadRepository.TableNoTracking
                .Select(x => x.LeadNumber)
                .ToListAsync(ct);

            var maximum = 0;
            foreach (var number in numbers)
            {
                if (string.IsNullOrWhiteSpace(number))
                    continue;

                var raw = number.StartsWith("LED-", StringComparison.OrdinalIgnoreCase)
                    ? number[4..]
                    : number;

                if (int.TryParse(raw, out var value) && value > maximum)
                    maximum = value;
            }

            return $"LED-{(maximum + 1).ToString("D7")}";
        }
    }
}
