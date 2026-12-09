using Binsera.Core.Foundation.Models;
using Binsera.Core.Members.Models.Raah;

namespace Binsera.Core.Members.Contracts
{
    public interface IMemberProfileService
    {
        Task<ProfileResult<MyProfileDto>> GetMyProfileAsync(long memberId, CancellationToken ct = default);
        Task<ProfileResult<MyProfileDto>> UpdateAsync(long memberId, string actorName, UpdateMyProfileRequest request, CancellationToken ct = default);
        Task<ProfileResult<PhotoUploadResultDto>> UploadPhotoAsync(long memberId, string actorName, ProfilePhotoUpload photo, CancellationToken ct = default);
        Task<ProfileResult<PhotoRemovalResultDto>> RemovePhotoAsync(long memberId, string actorName, CancellationToken ct = default);
        Task<ProfileResult<MyProfileDto>> ChangeVehicleAsync(long memberId, string actorName, ChangeVehicleRequest request, CancellationToken ct = default);
        Task<ProfileResult<ProfileOptionsDto>> GetOptionsAsync(CancellationToken ct = default);
        Task<ProfileResult<RoleChangePreflightDto>> GetRoleChangePreflightAsync(long memberId, CancellationToken ct = default);
        Task<ProfileResult<RoleChangeResultDto>> ChangeRoleAsync(long memberId, string actorName, ChangeJourneyRoleRequest request, CancellationToken ct = default);
        Task<ProfileResult<DeactivateAccountResponse>> DeactivateAsync(long memberId, string actorName, DeactivateAccountRequest request, CancellationToken ct = default);
    }
}
