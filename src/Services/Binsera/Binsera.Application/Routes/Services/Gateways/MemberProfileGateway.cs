using Binsera.Core.Members.Domain.Raah;
using Binsera.Core.Routes.Contracts.Gateways;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Routes.Services.Gateways
{
    [AutoRegister(includeInterfaces: true)]
    public class MemberProfileGateway(IUnitOfWork unitOfWork) : IMemberProfileGateway
    {
        private readonly IRepository<MemberProfile> _profileRepository = unitOfWork.Repository<MemberProfile>();

        public async Task<MemberRoleAndVehicle> GetRoleAndVehicleAsync(long memberId, CancellationToken ct = default)
        {
            var profile = await _profileRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.MemberId == memberId, ct);

            if (profile == null)
                return null;

            return new MemberRoleAndVehicle
            {
                JourneyRole = profile.JourneyRole,
                VehicleType = profile.VehicleType
            };
        }
    }
}
