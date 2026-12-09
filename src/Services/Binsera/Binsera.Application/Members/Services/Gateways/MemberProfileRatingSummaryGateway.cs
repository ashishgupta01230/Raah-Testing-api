using Binsera.Core.Members.Contracts.Gateways;
using Binsera.Core.Members.Domain.Raah;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Members.Services.Gateways
{
    [AutoRegister(includeInterfaces: true)]
    public class MemberProfileRatingSummaryGateway(IUnitOfWork unitOfWork) : IRatingSummaryGateway
    {
        private readonly IRepository<MemberProfile> _profileRepository = unitOfWork.Repository<MemberProfile>();

        public async Task<RatingSummary> GetAsync(long memberId, CancellationToken ct = default)
        {
            var summary = await _profileRepository.TableNoTracking
                .Where(x => x.MemberId == memberId)
                .Select(x => new { x.RatingAverage, x.RatingCount })
                .FirstOrDefaultAsync(ct);

            return new RatingSummary
            {
                Average = summary?.RatingAverage,
                Count = summary?.RatingCount ?? 0
            };
        }
    }
}
