using Binsera.Core.Auth.Domain;
using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Members.Contracts;
using Binsera.Core.Members.Models.Raah;
using HautSphere.BuildingBlocks.Configuration.Controller;
using Microsoft.AspNetCore.Mvc;

namespace Binsera.API.Controllers.Profile
{
    [Route("me/profile")]
    public class MemberProfileController(
        IMemberProfileService profileService,
        IPublicMemberProfileService publicProfileService,
        IMemberEmailChangeService emailChangeService,
        IMemberIdentityService identityService,
        IAppConfigReader config) : ApiControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetMyProfile(CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await profileService.GetMyProfileAsync(memberId.Value, ct));
        }

        [HttpGet("preview")]
        public async Task<IActionResult> Preview(CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await publicProfileService.GetAsync(memberId.Value, memberId.Value, ct));
        }

        [HttpGet("options")]
        public async Task<IActionResult> Options(CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            return Map(await profileService.GetOptionsAsync(ct));
        }

        [HttpPut]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateMyProfileRequest request, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await profileService.UpdateAsync(memberId.Value, UserName, request, ct));
        }

        [HttpPost("photo")]
        public async Task<IActionResult> UploadPhoto([FromForm] IFormFile file, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            if (file == null || file.Length == 0)
            {
                return StatusCode(400, new
                {
                    code = "PHOTO_REQUIRED",
                    message = "Choose a photo to upload."
                });
            }

            var maxMb = config.GetInt(RaahConfigKeys.ProfilePhotoMaxMb, 5);
            if (file.Length > maxMb * 1024L * 1024L)
            {
                return StatusCode(400, new
                {
                    code = "PHOTO_TOO_LARGE",
                    message = $"Please upload a JPG or PNG up to {maxMb} MB."
                });
            }

            using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, ct);

            var upload = new ProfilePhotoUpload
            {
                FileName = file.FileName,
                ContentType = file.ContentType,
                Length = file.Length,
                Content = buffer.ToArray()
            };

            return Map(await profileService.UploadPhotoAsync(memberId.Value, UserName, upload, ct));
        }

        [HttpDelete("photo")]
        public async Task<IActionResult> RemovePhoto(CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await profileService.RemovePhotoAsync(memberId.Value, UserName, ct));
        }

        [HttpPut("vehicle")]
        public async Task<IActionResult> ChangeVehicle([FromBody] ChangeVehicleRequest request, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await profileService.ChangeVehicleAsync(memberId.Value, UserName, request, ct));
        }

        [HttpPost("email-change")]
        public async Task<IActionResult> RequestEmailChange([FromBody] ChangeEmailRequest request, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await emailChangeService.RequestAsync(memberId.Value, UserName, request, ct));
        }

        [HttpGet("role-change/preflight")]
        public async Task<IActionResult> RoleChangePreflight(CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await profileService.GetRoleChangePreflightAsync(memberId.Value, ct));
        }

        [HttpPost("role-change")]
        public async Task<IActionResult> ChangeRole([FromBody] ChangeJourneyRoleRequest request, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await profileService.ChangeRoleAsync(memberId.Value, UserName, request, ct));
        }

        [HttpPost("deactivate")]
        public async Task<IActionResult> Deactivate([FromBody] DeactivateAccountRequest request, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await profileService.DeactivateAsync(memberId.Value, UserName, request, ct));
        }

        private async Task<long?> ResolveMemberIdAsync(CancellationToken ct)
        {
            var identity = await identityService.GetByLoginIdAsync(UserName, ct);
            if (identity != null)
                return identity.MemberId;

            if (MemberGraphId.HasValue)
            {
                var byGraph = await identityService.GetByGraphIdAsync(MemberGraphId.Value.ToString(), ct);
                if (byGraph != null)
                    return byGraph.MemberId;
            }

            return null;
        }

        private IActionResult Map<T>(ProfileResult<T> result)
        {
            if (result.Success)
                return StatusCode(result.StatusCode, result.Data);

            return StatusCode(result.StatusCode, new
            {
                code = result.ErrorCode,
                message = result.Message,
                details = result.Details
            });
        }
    }
}
