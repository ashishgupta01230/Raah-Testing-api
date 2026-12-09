using Binsera.Application.Media.Contracts;
using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Members.Contracts;
using Binsera.Core.Members.Contracts.Gateways;
using Binsera.Core.Members.Domain.Raah;
using Binsera.Core.Members.Enums;
using Binsera.Core.Members.Models.Raah;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Members.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class PublicMemberProfileService(
        IUnitOfWork unitOfWork,
        IMemberIdentityService identityService,
        IRatingSummaryGateway ratingSummaryGateway,
        IActiveRouteGateway activeRouteGateway,
        IMediaService mediaService,
        IAppConfigReader config) : IPublicMemberProfileService
    {
        private const int DefaultRatingThreshold = 3;

        private readonly IRepository<MemberProfile> _profileRepository = unitOfWork.Repository<MemberProfile>();

        public async Task<ProfileResult<PublicMemberProfileDto>> GetAsync(long memberId, long? viewerMemberId, CancellationToken ct = default)
        {
            var identity = await identityService.GetAsync(memberId, ct);
            if (identity == null)
                return ProfileResult<PublicMemberProfileDto>.Fail(404, "NOT_FOUND", "Profile not found.");

            var profile = await _profileRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.MemberId == memberId, ct);

            var rating = await ratingSummaryGateway.GetAsync(memberId, ct);
            var threshold = config.GetInt(RaahConfigKeys.RatingThreshold, DefaultRatingThreshold);
            var route = await activeRouteGateway.GetActiveRouteSummaryAsync(memberId, ct);
            var role = profile?.JourneyRole ?? JourneyRole.Saathi;

            return ProfileResult<PublicMemberProfileDto>.Ok(new PublicMemberProfileDto
            {
                MemberId = identity.MemberId,
                FullName = identity.FullName,
                PhotoUrl = await ResolvePhotoUrlAsync(profile?.PhotoMediaId),
                Gender = identity.Gender,
                JourneyRole = role.ToString(),
                Vehicle = profile?.VehicleType?.ToString(),
                EmailVerifiedBadge = identity.EmailVerified,
                Rating = new RatingSummaryDto
                {
                    Average = rating?.Average,
                    Count = rating?.Count ?? 0,
                    IsNewMember = (rating?.Count ?? 0) < threshold,
                    Threshold = threshold
                },
                MemberSince = identity.MemberSince,
                CurrentRoute = route == null
                    ? null
                    : new PublicRouteSummaryDto
                    {
                        RouteNumber = route.RouteNumber,
                        StartCity = route.StartCity,
                        EndCity = route.EndCity
                    }
            });
        }

        private async Task<string> ResolvePhotoUrlAsync(long? photoMediaId)
        {
            if (!photoMediaId.HasValue)
                return null;

            var media = await mediaService.GetMediaFile(photoMediaId.Value);
            return media?.Url;
        }
    }
}
