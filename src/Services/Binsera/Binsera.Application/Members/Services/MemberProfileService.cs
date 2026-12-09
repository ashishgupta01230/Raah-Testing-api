using System.Text.Json;
using System.Text.RegularExpressions;
using Binsera.Application.Media.Contracts;
using Binsera.Core.Audit.Contracts;
using Binsera.Core.Audit.Enums;
using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Members.Contracts;
using Binsera.Core.Members.Contracts.Gateways;
using Binsera.Core.Members.Domain.Raah;
using Binsera.Core.Members.Enums;
using Binsera.Core.Members.Models.Raah;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Members.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class MemberProfileService(
        IUnitOfWork unitOfWork,
        IMemberIdentityService identityService,
        IMemberStatusService memberStatusService,
        IActiveRouteGateway activeRouteGateway,
        IPendingRequestGateway pendingRequestGateway,
        IConnectionGateway connectionGateway,
        IRatingSummaryGateway ratingSummaryGateway,
        IMediaService mediaService,
        IAppConfigReader config,
        IAuditService auditService,
        ISessionRevoker sessionRevoker) : IMemberProfileService
    {
        private const int DefaultNameMin = 3;
        private const int DefaultNameMax = 100;
        private const int DefaultRatingThreshold = 3;
        private const int DefaultPhotoMaxMb = 5;
        private const int DefaultEmailLinkHours = 24;
        private const int DefaultEmailCooldownSeconds = 60;

        private readonly IRepository<MemberProfile> _profileRepository = unitOfWork.Repository<MemberProfile>();

        public async Task<ProfileResult<MyProfileDto>> GetMyProfileAsync(long memberId, CancellationToken ct = default)
        {
            var identity = await identityService.GetAsync(memberId, ct);
            if (identity == null)
                return ProfileResult<MyProfileDto>.Fail(404, "NOT_FOUND", "Profile not found.");

            var profile = await GetOrCreateProfileAsync(memberId, ct);
            return ProfileResult<MyProfileDto>.Ok(await BuildMyProfileAsync(identity, profile, ct));
        }

        public async Task<ProfileResult<MyProfileDto>> UpdateAsync(long memberId, string actorName, UpdateMyProfileRequest request, CancellationToken ct = default)
        {
            var fullName = NormalizeName(request?.FullName);
            if (fullName.Length < DefaultNameMin || fullName.Length > DefaultNameMax)
                return ProfileResult<MyProfileDto>.Fail(400, "PROFILE_NAME_INVALID", "Enter a name between 3 and 100 characters.");

            string mobile = null;
            if (request?.Mobile != null)
            {
                mobile = NormalizeMobile(request.Mobile);
                if (mobile.Length > 0 && (mobile.Length != 10 || !mobile.All(char.IsDigit)))
                    return ProfileResult<MyProfileDto>.Fail(400, "PROFILE_MOBILE_INVALID", "Enter a 10-digit mobile number.");
            }

            var identity = await identityService.GetAsync(memberId, ct);
            if (identity == null)
                return ProfileResult<MyProfileDto>.Fail(404, "NOT_FOUND", "Profile not found.");

            var profile = await GetOrCreateProfileAsync(memberId, ct);

            var oldName = identity.FullName;
            var oldMobile = identity.Mobile;

            if (!await identityService.UpdateNameAsync(memberId, fullName, ct))
                return ProfileResult<MyProfileDto>.Fail(404, "NOT_FOUND", "Profile not found.");

            if (mobile != null && !await identityService.UpdateMobileAsync(memberId, mobile, ct))
                return ProfileResult<MyProfileDto>.Fail(404, "NOT_FOUND", "Profile not found.");

            if (!string.Equals(oldName, fullName, StringComparison.Ordinal))
            {
                await auditService.LogAsync(AuditEventType.ProfileNameChanged,
                    "Member changed their full name.", memberId, "MemberProfile", memberId, actorName,
                    AuditMetadata("fullName", oldName, fullName));
            }

            if (mobile != null && !string.Equals(oldMobile, mobile, StringComparison.Ordinal))
            {
                await auditService.LogAsync(AuditEventType.ProfileMobileChanged,
                    "Member changed their mobile number.", memberId, "MemberProfile", memberId, actorName,
                    AuditMetadata("mobile", MaskMobile(oldMobile), MaskMobile(mobile)));
            }

            identity = await identityService.GetAsync(memberId, ct);
            return ProfileResult<MyProfileDto>.Ok(await BuildMyProfileAsync(identity, profile, ct));
        }

        public async Task<ProfileResult<PhotoUploadResultDto>> UploadPhotoAsync(long memberId, string actorName, ProfilePhotoUpload photo, CancellationToken ct = default)
        {
            var maxMb = config.GetInt(RaahConfigKeys.ProfilePhotoMaxMb, DefaultPhotoMaxMb);
            var maxBytes = maxMb * 1024L * 1024L;

            if (photo == null || photo.Content == null || photo.Content.Length == 0)
                return ProfileResult<PhotoUploadResultDto>.Fail(400, "PHOTO_REQUIRED", "Choose a photo to upload.");

            var extension = Path.GetExtension(photo.FileName ?? "").ToLowerInvariant();
            var allowedContentTypes = new[] { "image/jpeg", "image/png" };

            if (!IsSupportedImage(extension, photo.ContentType, photo.Content))
            {
                return ProfileResult<PhotoUploadResultDto>.Fail(400, "PHOTO_TYPE_INVALID",
                    $"Please upload a JPG or PNG up to {maxMb} MB.");
            }

            if (photo.Length > maxBytes)
            {
                return ProfileResult<PhotoUploadResultDto>.Fail(400, "PHOTO_TOO_LARGE",
                    $"Please upload a JPG or PNG up to {maxMb} MB.");
            }

            var identity = await identityService.GetAsync(memberId, ct);
            if (identity == null)
                return ProfileResult<PhotoUploadResultDto>.Fail(404, "NOT_FOUND", "Profile not found.");

            var profile = await GetOrCreateProfileAsync(memberId, ct);

            var formFile = new InMemoryFormFile(photo.Content, photo.FileName, photo.ContentType);
            var upload = await mediaService.UploadTempAsync(new List<IFormFile> { formFile }, ct);
            var uploaded = upload?.Files?.FirstOrDefault();
            if (uploaded == null)
                return ProfileResult<PhotoUploadResultDto>.Fail(500, "PHOTO_UPLOAD_FAILED", "The photo could not be uploaded.");

            await mediaService.AttachMediaAsync(new[] { uploaded.Id }, "MemberProfile", memberId, ct);

            var oldPhotoId = profile.PhotoMediaId;
            profile.ChangePhoto(uploaded.Id);
            await _profileRepository.Save(profile);

            if (oldPhotoId.HasValue && oldPhotoId.Value != uploaded.Id)
            {
                try
                {
                    await mediaService.DeleteMediaAsync(oldPhotoId.Value);
                }
                catch
                {
                    // Replacement succeeded; a stale file must not fail the profile update.
                }
            }

            await auditService.LogAsync(AuditEventType.ProfilePhotoChanged,
                "Member changed their profile photo.", memberId, "MemberProfile", memberId, actorName,
                AuditMetadata("photoMediaId", oldPhotoId, uploaded.Id));

            var url = uploaded.Url ?? await ResolvePhotoUrlAsync(uploaded.Id);
            return ProfileResult<PhotoUploadResultDto>.Ok(new PhotoUploadResultDto
            {
                MediaId = uploaded.Id,
                PhotoUrl = url
            });
        }

        public async Task<ProfileResult<PhotoRemovalResultDto>> RemovePhotoAsync(long memberId, string actorName, CancellationToken ct = default)
        {
            var identity = await identityService.GetAsync(memberId, ct);
            if (identity == null)
                return ProfileResult<PhotoRemovalResultDto>.Fail(404, "NOT_FOUND", "Profile not found.");

            var profile = await GetOrCreateProfileAsync(memberId, ct);
            if (!profile.PhotoMediaId.HasValue)
                return ProfileResult<PhotoRemovalResultDto>.Fail(404, "PROFILE_PHOTO_NOT_FOUND", "There is no profile photo to remove.");

            var oldPhotoId = profile.PhotoMediaId.Value;
            profile.ChangePhoto(null);
            await _profileRepository.Save(profile);

            try
            {
                await mediaService.DeleteMediaAsync(oldPhotoId);
            }
            catch
            {
                // The profile no longer references the file, so a failed cleanup is tolerated.
            }

            await auditService.LogAsync(AuditEventType.ProfilePhotoRemoved,
                "Member removed their profile photo.", memberId, "MemberProfile", memberId, actorName,
                AuditMetadata("photoMediaId", oldPhotoId, null));

            return ProfileResult<PhotoRemovalResultDto>.Ok(new PhotoRemovalResultDto { PhotoMediaId = null });
        }

        public async Task<ProfileResult<MyProfileDto>> ChangeVehicleAsync(long memberId, string actorName, ChangeVehicleRequest request, CancellationToken ct = default)
        {
            var identity = await identityService.GetAsync(memberId, ct);
            if (identity == null)
                return ProfileResult<MyProfileDto>.Fail(404, "NOT_FOUND", "Profile not found.");

            var profile = await GetOrCreateProfileAsync(memberId, ct);
            if (profile.JourneyRole != JourneyRole.Raahi)
                return ProfileResult<MyProfileDto>.Fail(400, "VEHICLE_NOT_APPLICABLE", "Vehicle applies only to a Raahi.");

            if (!TryParseVehicle(request?.VehicleType, out var vehicle))
                return ProfileResult<MyProfileDto>.Fail(400, "VEHICLE_INVALID", "Choose a valid vehicle.");

            var oldVehicle = profile.VehicleType;
            profile.ChangeVehicle(vehicle);
            await _profileRepository.Save(profile);

            if (oldVehicle != vehicle)
            {
                await auditService.LogAsync(AuditEventType.VehicleChanged,
                    "Member changed their vehicle type.", memberId, "MemberProfile", memberId, actorName,
                    AuditMetadata("vehicleType", oldVehicle, vehicle));
            }

            return ProfileResult<MyProfileDto>.Ok(await BuildMyProfileAsync(identity, profile, ct));
        }

        public Task<ProfileResult<ProfileOptionsDto>> GetOptionsAsync(CancellationToken ct = default)
        {
            var options = new ProfileOptionsDto
            {
                VehicleTypes = GetVehicleOptions()
                    .Select(x => new ProfileOptionDto { Value = x, Label = x })
                    .ToList(),
                PhotoMaxMb = config.GetInt(RaahConfigKeys.ProfilePhotoMaxMb, DefaultPhotoMaxMb),
                NameMin = DefaultNameMin,
                NameMax = DefaultNameMax,
                RatingThreshold = config.GetInt(RaahConfigKeys.RatingThreshold, DefaultRatingThreshold),
                EmailChangeLinkHours = config.GetInt(RaahConfigKeys.EmailChangeLinkHours, DefaultEmailLinkHours),
                EmailResendCooldownSeconds = config.GetInt(RaahConfigKeys.EmailChangeCooldownSeconds, DefaultEmailCooldownSeconds)
            };

            return Task.FromResult(ProfileResult<ProfileOptionsDto>.Ok(options));
        }

        public async Task<ProfileResult<RoleChangePreflightDto>> GetRoleChangePreflightAsync(long memberId, CancellationToken ct = default)
        {
            var identity = await identityService.GetAsync(memberId, ct);
            if (identity == null)
                return ProfileResult<RoleChangePreflightDto>.Fail(404, "NOT_FOUND", "Profile not found.");

            var profile = await GetOrCreateProfileAsync(memberId, ct);
            var targetRole = profile.JourneyRole == JourneyRole.Saathi ? JourneyRole.Raahi : JourneyRole.Saathi;
            var route = await activeRouteGateway.GetActiveRouteSummaryAsync(memberId, ct);

            var preflight = new RoleChangePreflightDto
            {
                CurrentRole = profile.JourneyRole.ToString(),
                TargetRoles = new[] { targetRole.ToString() },
                HasActiveRoute = route != null,
                ActiveRouteSummary = route == null
                    ? null
                    : new ActiveRouteSummaryDto
                    {
                        RouteNumber = route.RouteNumber,
                        StartCity = route.StartCity,
                        EndCity = route.EndCity
                    },
                WillWithdrawLeads = route != null,
                WillWithdrawPendingRequests = route != null,
                KeepsConnections = true,
                RequiresVehicle = targetRole == JourneyRole.Raahi && !profile.VehicleType.HasValue
            };

            return ProfileResult<RoleChangePreflightDto>.Ok(preflight);
        }

        public async Task<ProfileResult<RoleChangeResultDto>> ChangeRoleAsync(long memberId, string actorName, ChangeJourneyRoleRequest request, CancellationToken ct = default)
        {
            if (!TryParseRole(request?.NewRole, out var newRole))
                return ProfileResult<RoleChangeResultDto>.Fail(400, "ROLE_INVALID", "Choose Saathi or Raahi.");

            var identity = await identityService.GetAsync(memberId, ct);
            if (identity == null)
                return ProfileResult<RoleChangeResultDto>.Fail(404, "NOT_FOUND", "Profile not found.");

            var profile = await GetOrCreateProfileAsync(memberId, ct);
            if (profile.JourneyRole == newRole)
                return ProfileResult<RoleChangeResultDto>.Fail(409, "ROLE_UNCHANGED", "You already have this journey role.");

            VehicleType? requestedVehicle = null;
            if (newRole == JourneyRole.Raahi && !string.IsNullOrWhiteSpace(request?.VehicleType))
            {
                if (!TryParseVehicle(request.VehicleType, out var parsedVehicle))
                    return ProfileResult<RoleChangeResultDto>.Fail(400, "VEHICLE_INVALID", "Choose a valid vehicle.");

                requestedVehicle = parsedVehicle;
            }

            if (newRole == JourneyRole.Raahi && !requestedVehicle.HasValue && !profile.VehicleType.HasValue)
                return ProfileResult<RoleChangeResultDto>.Fail(400, "VEHICLE_REQUIRED", "Choose Bike or Car to continue as a Raahi.");

            var route = await activeRouteGateway.GetActiveRouteSummaryAsync(memberId, ct);
            if (route != null && request?.ConfirmDeactivateActiveRoute != true)
            {
                return ProfileResult<RoleChangeResultDto>.Fail(409, "ROUTE_DEACTIVATION_REQUIRED",
                    "Turn off your current route before changing role.",
                    new
                    {
                        activeRouteSummary = new
                        {
                            routeNumber = route.RouteNumber,
                            startCity = route.StartCity,
                            endCity = route.EndCity
                        },
                        willWithdrawLeads = true,
                        willWithdrawPendingRequests = true,
                        keepsConnections = true
                    });
            }

            var deactivation = new RouteDeactivationResult();
            if (route != null)
            {
                deactivation = await activeRouteGateway.DeactivateActiveRouteAsync(memberId, ct);
                if (!deactivation.Deactivated)
                    return ProfileResult<RoleChangeResultDto>.Fail(500, "ROUTE_DEACTIVATION_FAILED",
                        "Your current route could not be turned off. Please try again.");
            }

            var oldRole = profile.JourneyRole;
            var oldVehicle = profile.VehicleType;

            await auditService.LogAsync(AuditEventType.RoleChangeRequested,
                "Member requested a journey role change.", memberId, "MemberProfile", memberId, actorName,
                JsonSerializer.Serialize(new
                {
                    previousRole = oldRole.ToString(),
                    newRole = newRole.ToString(),
                    routeDeactivated = deactivation.Deactivated
                }));

            profile.ChangeRole(newRole);

            var finalVehicle = profile.VehicleType;
            if (newRole == JourneyRole.Raahi && requestedVehicle.HasValue)
            {
                profile.ChangeVehicle(requestedVehicle);
                finalVehicle = requestedVehicle;
            }

            await _profileRepository.Save(profile);

            if (oldVehicle != finalVehicle)
            {
                await auditService.LogAsync(AuditEventType.VehicleChanged,
                    "Member changed their vehicle type during a role change.", memberId, "MemberProfile", memberId, actorName,
                    AuditMetadata("vehicleType", oldVehicle, finalVehicle));
            }

            await auditService.LogAsync(AuditEventType.RoleChanged,
                "Member changed their journey role.", memberId, "MemberProfile", memberId, actorName,
                JsonSerializer.Serialize(new
                {
                    previousRole = oldRole.ToString(),
                    newRole = newRole.ToString(),
                    vehicle = finalVehicle?.ToString()
                }));

            return ProfileResult<RoleChangeResultDto>.Ok(new RoleChangeResultDto
            {
                JourneyRole = newRole.ToString(),
                Vehicle = finalVehicle?.ToString(),
                RouteDeactivated = deactivation.Deactivated,
                NextStep = "CreateRoute"
            });
        }

        public async Task<ProfileResult<DeactivateAccountResponse>> DeactivateAsync(long memberId, string actorName, DeactivateAccountRequest request, CancellationToken ct = default)
        {
            if (request?.Confirm != true)
                return ProfileResult<DeactivateAccountResponse>.Fail(400, "CONFIRMATION_REQUIRED",
                    "Confirm that you understand what will happen.");

            var identity = await identityService.GetAsync(memberId, ct);
            if (identity == null)
                return ProfileResult<DeactivateAccountResponse>.Fail(404, "NOT_FOUND", "Profile not found.");

            if (string.Equals(identity.MemberStatus, "Inactive", StringComparison.OrdinalIgnoreCase))
                return ProfileResult<DeactivateAccountResponse>.Fail(409, "ACCOUNT_NOT_ACTIVE", "This account is not active.");

            var route = await activeRouteGateway.DeactivateActiveRouteAsync(memberId, ct);
            var withdrawn = await pendingRequestGateway.WithdrawPendingAsync(memberId, ct);
            var closed = await connectionGateway.CloseActiveConnectionsAsync(memberId, ct);

            await memberStatusService.SetInactiveAsync(memberId, ct);
            await sessionRevoker.RevokeAllAsync(memberId, ct);

            await auditService.LogAsync(AuditEventType.AccountSelfDeactivated,
                "Member deactivated their own account.", memberId, "MemberProfile", memberId, actorName,
                JsonSerializer.Serialize(new
                {
                    routeDeactivated = route.Deactivated,
                    withdrawnRequestCount = withdrawn,
                    closedConnectionCount = closed
                }));

            return ProfileResult<DeactivateAccountResponse>.Ok(new DeactivateAccountResponse
            {
                Message = "Your account has been deactivated."
            });
        }

        private async Task<MemberProfile> GetOrCreateProfileAsync(long memberId, CancellationToken ct)
        {
            var profile = await _profileRepository.Table.FirstOrDefaultAsync(x => x.MemberId == memberId, ct);
            if (profile != null)
                return profile;

            profile = MemberProfile.Create(memberId, JourneyRole.Saathi);

            try
            {
                await _profileRepository.Save(profile);
            }
            catch (DbUpdateException)
            {
                _profileRepository.DbSet.Entry(profile).State = EntityState.Detached;

                var existing = await _profileRepository.Table.FirstOrDefaultAsync(x => x.MemberId == memberId, ct);
                if (existing != null)
                    return existing;
                throw;
            }

            return profile;
        }

        private async Task<MyProfileDto> BuildMyProfileAsync(MemberIdentity identity, MemberProfile profile, CancellationToken ct)
        {
            await ApplyCompletionAsync(identity, profile);

            var rating = await ratingSummaryGateway.GetAsync(profile.MemberId, ct);
            var threshold = config.GetInt(RaahConfigKeys.RatingThreshold, DefaultRatingThreshold);
            var route = await activeRouteGateway.GetActiveRouteSummaryAsync(profile.MemberId, ct);
            var complete = IsProfileComplete(identity, profile);

            return new MyProfileDto
            {
                MemberId = identity.MemberId,
                MemberNumber = identity.MemberNumber,
                FullName = identity.FullName,
                PhotoUrl = await ResolvePhotoUrlAsync(profile.PhotoMediaId),
                PhotoMediaId = profile.PhotoMediaId,
                Gender = identity.Gender,
                Email = identity.Email,
                Mobile = identity.Mobile,
                JourneyRole = profile.JourneyRole.ToString(),
                Vehicle = profile.VehicleType?.ToString(),
                EmailVerified = identity.EmailVerified,
                MemberStatus = identity.MemberStatus,
                MemberSince = identity.MemberSince,
                Rating = new RatingSummaryDto
                {
                    Average = rating?.Average,
                    Count = rating?.Count ?? 0,
                    IsNewMember = (rating?.Count ?? 0) < threshold,
                    Threshold = threshold
                },
                ProfileComplete = complete,
                Flags = new ProfileFlagsDto
                {
                    CanEditGender = false,
                    CanChangeRole = true,
                    HasActiveRoute = route != null
                }
            };
        }

        private async Task ApplyCompletionAsync(MemberIdentity identity, MemberProfile profile)
        {
            if (profile.ProfileCompletedAtUtc.HasValue)
                return;

            if (!IsProfileComplete(identity, profile))
                return;

            profile.MarkCompleted(DateTime.UtcNow);
            await _profileRepository.Save(profile);
        }

        private static bool IsProfileComplete(MemberIdentity identity, MemberProfile profile)
        {
            var name = NormalizeName(identity.FullName);
            var nameReady = name.Length is >= DefaultNameMin and <= DefaultNameMax;
            var roleReady = profile.JourneyRole == JourneyRole.Saathi || profile.VehicleType.HasValue;

            return identity.EmailVerified && nameReady && roleReady;
        }

        private async Task<string> ResolvePhotoUrlAsync(long? photoMediaId)
        {
            if (!photoMediaId.HasValue)
                return null;

            var media = await mediaService.GetMediaFile(photoMediaId.Value);
            return media?.Url;
        }

        private IReadOnlyList<string> GetVehicleOptions()
            => config.GetStringList(RaahConfigKeys.VehicleTypes, "Bike", "Car");

        private bool TryParseVehicle(string value, out VehicleType vehicle)
        {
            vehicle = default;
            if (string.IsNullOrWhiteSpace(value))
                return false;

            var allowed = GetVehicleOptions()
                .FirstOrDefault(x => string.Equals(x, value.Trim(), StringComparison.OrdinalIgnoreCase));

            return allowed != null && Enum.TryParse(allowed, true, out vehicle) && Enum.IsDefined(vehicle);
        }

        private static bool TryParseRole(string value, out JourneyRole role)
        {
            role = default;
            if (string.IsNullOrWhiteSpace(value))
                return false;

            return Enum.TryParse(value.Trim(), true, out role) && Enum.IsDefined(role);
        }

        private static string NormalizeName(string value)
            => Regex.Replace((value ?? "").Trim(), @"\s+", " ");

        private static string NormalizeMobile(string value)
            => Regex.Replace(value ?? "", @"[\s\-\(\)]", "");

        private static string AuditMetadata(string field, object oldValue, object newValue)
            => JsonSerializer.Serialize(new { field, oldValue, newValue });

        private static string MaskMobile(string mobile)
        {
            if (string.IsNullOrWhiteSpace(mobile) || mobile.Length <= 4)
                return "******";

            return $"******{mobile[^4..]}";
        }

        private static bool IsSupportedImage(string extension, string contentType, byte[] content)
        {
            if (content.Length < 8)
                return false;

            var type = (contentType ?? "").ToLowerInvariant();

            return extension switch
            {
                ".jpg" or ".jpeg" => type is "image/jpeg" or "image/jpg"
                                     && content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF,
                ".png" => type == "image/png"
                          && content[0] == 0x89 && content[1] == 0x50 && content[2] == 0x4E && content[3] == 0x47
                          && content[4] == 0x0D && content[5] == 0x0A && content[6] == 0x1A && content[7] == 0x0A,
                _ => false
            };
        }

        private sealed class InMemoryFormFile(byte[] content, string fileName, string contentType) : IFormFile
        {
            public string ContentType { get; } = contentType;
            public string ContentDisposition => $"form-data; name=\"file\"; filename=\"{FileName}\"";
            public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();
            public long Length => content.Length;
            public string Name => "file";
            public string FileName { get; } = fileName;

            public void CopyTo(Stream target) => target.Write(content, 0, content.Length);

            public Task CopyToAsync(Stream target, CancellationToken cancellationToken = default)
                => target.WriteAsync(content, 0, content.Length, cancellationToken);

            public Stream OpenReadStream() => new MemoryStream(content, writable: false);
        }
    }
}
