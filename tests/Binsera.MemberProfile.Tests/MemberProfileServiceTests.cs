using Binsera.Application.Members.Services;
using Binsera.Core.Audit.Enums;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Members.Domain.Raah;
using Binsera.Core.Members.Enums;
using Binsera.Core.Members.Models.Raah;

namespace Binsera.MemberProfileApi.Tests;

public class MemberProfileServiceTests
{
    private sealed class Harness
    {
        public FakeUnitOfWork Uow { get; } = new();
        public FakeRepository<MemberProfile> Profiles { get; }
        public FakeMemberIdentityService Identity { get; }
        public FakeMemberStatusService Status { get; } = new();
        public FakeActiveRouteGateway Routes { get; } = new();
        public FakeAuditService Audit { get; } = new();
        public FakeSessionRevoker Sessions { get; } = new();
        public FakeMediaService Media { get; } = new();
        public FakeAppConfigReader Config { get; } = new();
        public MemberProfileService Service { get; }

        public Harness(bool emailVerified = true, string fullName = "Ashish Kumar")
        {
            Profiles = Uow.Register(new FakeRepository<MemberProfile>());
            Identity = new FakeMemberIdentityService(new MemberIdentity
            {
                MemberId = 1,
                LoginId = "ashish",
                MemberGraphId = Guid.NewGuid().ToString(),
                MemberNumber = "MBR-000001",
                FullName = fullName,
                Gender = "Male",
                Email = "ashish@mail.com",
                Mobile = "9876543210",
                EmailVerified = emailVerified,
                MemberStatus = "Active",
                MemberSince = new DateTime(2026, 10, 1)
            });

            Service = new MemberProfileService(
                Uow,
                Identity,
                Status,
                Routes,
                new FakePendingRequestGateway(),
                new FakeConnectionGateway(),
                new FakeRatingSummaryGateway(),
                Media,
                Config,
                Audit,
                Sessions);
        }

        public MemberProfile SeedProfile(JourneyRole role, VehicleType? vehicle = null)
        {
            var profile = MemberProfile.Create(1, role);
            if (vehicle.HasValue)
                profile.ChangeVehicle(vehicle.Value);
            Profiles.Items.Add(profile);
            return profile;
        }
    }

    [Fact]
    public async Task Update_trims_and_collapses_name_and_normalizes_mobile()
    {
        var h = new Harness();

        var result = await h.Service.UpdateAsync(1, "ashish",
            new UpdateMyProfileRequest { FullName = "  Ashish   Kumar  Singh ", Mobile = " 91234-56780 " });

        Assert.True(result.Success);
        Assert.Equal("Ashish Kumar Singh", h.Identity.Identity.FullName);
        Assert.Equal("9123456780", h.Identity.Identity.Mobile);
        Assert.Contains(AuditEventType.ProfileNameChanged, h.Audit.Events);
        Assert.Contains(AuditEventType.ProfileMobileChanged, h.Audit.Events);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("")]
    public async Task Update_rejects_names_shorter_than_three(string name)
    {
        var h = new Harness();

        var result = await h.Service.UpdateAsync(1, "ashish",
            new UpdateMyProfileRequest { FullName = name });

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
        Assert.Equal("PROFILE_NAME_INVALID", result.ErrorCode);
    }

    [Fact]
    public async Task Update_rejects_names_longer_than_hundred()
    {
        var h = new Harness();

        var result = await h.Service.UpdateAsync(1, "ashish",
            new UpdateMyProfileRequest { FullName = new string('a', 101) });

        Assert.False(result.Success);
        Assert.Equal("PROFILE_NAME_INVALID", result.ErrorCode);
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("12345678901")]
    [InlineData("abcdefghij")]
    public async Task Update_rejects_invalid_mobile(string mobile)
    {
        var h = new Harness();

        var result = await h.Service.UpdateAsync(1, "ashish",
            new UpdateMyProfileRequest { FullName = "Ashish Kumar", Mobile = mobile });

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
        Assert.Equal("PROFILE_MOBILE_INVALID", result.ErrorCode);
    }

    [Fact]
    public async Task Update_clears_mobile_when_empty()
    {
        var h = new Harness();

        var result = await h.Service.UpdateAsync(1, "ashish",
            new UpdateMyProfileRequest { FullName = "Ashish Kumar", Mobile = "" });

        Assert.True(result.Success);
        Assert.Equal("", h.Identity.Identity.Mobile);
    }

    [Fact]
    public async Task Vehicle_change_is_rejected_for_saathi()
    {
        var h = new Harness();
        h.SeedProfile(JourneyRole.Saathi);

        var result = await h.Service.ChangeVehicleAsync(1, "ashish",
            new ChangeVehicleRequest { VehicleType = "Car" });

        Assert.False(result.Success);
        Assert.Equal("VEHICLE_NOT_APPLICABLE", result.ErrorCode);
    }

    [Fact]
    public async Task Vehicle_change_is_saved_for_raahi()
    {
        var h = new Harness();
        h.SeedProfile(JourneyRole.Raahi, VehicleType.Bike);

        var result = await h.Service.ChangeVehicleAsync(1, "ashish",
            new ChangeVehicleRequest { VehicleType = "Car" });

        Assert.True(result.Success);
        Assert.Equal("Car", result.Data.Vehicle);
        Assert.Contains(AuditEventType.VehicleChanged, h.Audit.Events);
    }

    [Fact]
    public async Task Vehicle_change_rejects_value_outside_config()
    {
        var h = new Harness();
        h.SeedProfile(JourneyRole.Raahi, VehicleType.Bike);

        var result = await h.Service.ChangeVehicleAsync(1, "ashish",
            new ChangeVehicleRequest { VehicleType = "Truck" });

        Assert.False(result.Success);
        Assert.Equal("VEHICLE_INVALID", result.ErrorCode);
    }

    [Fact]
    public async Task Role_change_rejects_the_current_role()
    {
        var h = new Harness();
        h.SeedProfile(JourneyRole.Saathi);

        var result = await h.Service.ChangeRoleAsync(1, "ashish",
            new ChangeJourneyRoleRequest { NewRole = "Saathi" });

        Assert.False(result.Success);
        Assert.Equal(409, result.StatusCode);
        Assert.Equal("ROLE_UNCHANGED", result.ErrorCode);
    }

    [Fact]
    public async Task Role_change_to_raahi_requires_a_vehicle()
    {
        var h = new Harness();
        h.SeedProfile(JourneyRole.Saathi);

        var result = await h.Service.ChangeRoleAsync(1, "ashish",
            new ChangeJourneyRoleRequest { NewRole = "Raahi" });

        Assert.False(result.Success);
        Assert.Equal("VEHICLE_REQUIRED", result.ErrorCode);
        Assert.False(h.Routes.DeactivationCalled);
    }

    [Fact]
    public async Task Role_change_with_active_route_requires_confirmation_first()
    {
        var h = new Harness();
        h.SeedProfile(JourneyRole.Saathi);
        h.Routes.Summary = new() { RouteId = 9, RouteNumber = "R-9", StartCity = "Delhi", EndCity = "Noida" };

        var result = await h.Service.ChangeRoleAsync(1, "ashish",
            new ChangeJourneyRoleRequest { NewRole = "Raahi", VehicleType = "Bike" });

        Assert.False(result.Success);
        Assert.Equal(409, result.StatusCode);
        Assert.Equal("ROUTE_DEACTIVATION_REQUIRED", result.ErrorCode);
        Assert.False(h.Routes.DeactivationCalled);
    }

    [Fact]
    public async Task Role_change_deactivates_route_when_confirmed()
    {
        var h = new Harness();
        h.SeedProfile(JourneyRole.Saathi);
        h.Routes.Summary = new() { RouteId = 9, RouteNumber = "R-9", StartCity = "Delhi", EndCity = "Noida" };

        var result = await h.Service.ChangeRoleAsync(1, "ashish",
            new ChangeJourneyRoleRequest
            {
                NewRole = "Raahi",
                VehicleType = "Bike",
                ConfirmDeactivateActiveRoute = true
            });

        Assert.True(result.Success);
        Assert.True(result.Data.RouteDeactivated);
        Assert.Equal("Raahi", result.Data.JourneyRole);
        Assert.Equal("Bike", result.Data.Vehicle);
        Assert.Equal("CreateRoute", result.Data.NextStep);
        Assert.Contains(AuditEventType.RoleChanged, h.Audit.Events);
    }

    [Fact]
    public async Task Role_change_does_not_persist_role_when_deactivation_fails()
    {
        var h = new Harness();
        var profile = h.SeedProfile(JourneyRole.Saathi);
        h.Routes.Summary = new() { RouteId = 9, RouteNumber = "R-9", StartCity = "Delhi", EndCity = "Noida" };
        h.Routes.DeactivationSucceeds = false;

        var result = await h.Service.ChangeRoleAsync(1, "ashish",
            new ChangeJourneyRoleRequest
            {
                NewRole = "Raahi",
                VehicleType = "Bike",
                ConfirmDeactivateActiveRoute = true
            });

        Assert.False(result.Success);
        Assert.Equal("ROUTE_DEACTIVATION_FAILED", result.ErrorCode);
        Assert.Equal(JourneyRole.Saathi, profile.JourneyRole);
    }

    [Fact]
    public async Task Deactivate_requires_confirmation()
    {
        var h = new Harness();

        var result = await h.Service.DeactivateAsync(1, "ashish",
            new DeactivateAccountRequest { Confirm = false });

        Assert.False(result.Success);
        Assert.Equal("CONFIRMATION_REQUIRED", result.ErrorCode);
        Assert.False(h.Status.Deactivated);
    }

    [Fact]
    public async Task Deactivate_rejects_an_already_inactive_account()
    {
        var h = new Harness();
        h.Identity.Identity.MemberStatus = "Inactive";

        var result = await h.Service.DeactivateAsync(1, "ashish",
            new DeactivateAccountRequest { Confirm = true });

        Assert.False(result.Success);
        Assert.Equal(409, result.StatusCode);
        Assert.Equal("ACCOUNT_NOT_ACTIVE", result.ErrorCode);
    }

    [Fact]
    public async Task Deactivate_marks_inactive_revokes_sessions_and_audits()
    {
        var h = new Harness();

        var result = await h.Service.DeactivateAsync(1, "ashish",
            new DeactivateAccountRequest { Confirm = true });

        Assert.True(result.Success);
        Assert.True(h.Status.Deactivated);
        Assert.True(h.Sessions.Revoked);
        Assert.Contains(AuditEventType.AccountSelfDeactivated, h.Audit.Events);
    }

    [Fact]
    public async Task Profile_is_complete_for_verified_saathi()
    {
        var h = new Harness();

        var result = await h.Service.GetMyProfileAsync(1);

        Assert.True(result.Success);
        Assert.True(result.Data.ProfileComplete);
        Assert.False(result.Data.Flags.CanEditGender);
    }

    [Fact]
    public async Task Profile_is_incomplete_when_email_is_unverified()
    {
        var h = new Harness(emailVerified: false);

        var result = await h.Service.GetMyProfileAsync(1);

        Assert.True(result.Success);
        Assert.False(result.Data.ProfileComplete);
    }

    [Fact]
    public async Task Profile_is_incomplete_for_raahi_without_vehicle()
    {
        var h = new Harness();
        h.SeedProfile(JourneyRole.Raahi);

        var result = await h.Service.GetMyProfileAsync(1);

        Assert.True(result.Success);
        Assert.False(result.Data.ProfileComplete);
    }

    [Fact]
    public async Task New_member_rating_is_flagged_below_threshold()
    {
        var h = new Harness();

        var result = await h.Service.GetMyProfileAsync(1);

        Assert.True(result.Data.Rating.IsNewMember);
        Assert.Equal(3, result.Data.Rating.Threshold);
    }

    [Fact]
    public async Task Photo_upload_rejects_a_non_image()
    {
        var h = new Harness();

        var result = await h.Service.UploadPhotoAsync(1, "ashish", new ProfilePhotoUpload
        {
            FileName = "resume.pdf",
            ContentType = "application/pdf",
            Length = Jpeg().Length,
            Content = Jpeg()
        });

        Assert.False(result.Success);
        Assert.Equal("PHOTO_TYPE_INVALID", result.ErrorCode);
    }

    [Fact]
    public async Task Photo_upload_rejects_a_file_larger_than_the_limit()
    {
        var h = new Harness();
        h.Config.Set("CFG-24", "0");

        var result = await h.Service.UploadPhotoAsync(1, "ashish", new ProfilePhotoUpload
        {
            FileName = "me.jpg",
            ContentType = "image/jpeg",
            Length = Jpeg().Length,
            Content = Jpeg()
        });

        Assert.False(result.Success);
        Assert.Equal("PHOTO_TOO_LARGE", result.ErrorCode);
    }

    [Fact]
    public async Task Photo_upload_stores_a_valid_jpeg_and_audits()
    {
        var h = new Harness();
        var jpeg = Jpeg();

        var result = await h.Service.UploadPhotoAsync(1, "ashish", new ProfilePhotoUpload
        {
            FileName = "me.jpg",
            ContentType = "image/jpeg",
            Length = jpeg.Length,
            Content = jpeg
        });

        Assert.True(result.Success);
        Assert.Equal(100, result.Data.MediaId);
        Assert.Single(h.Profiles.Items);
        Assert.Equal(100, h.Profiles.Items[0].PhotoMediaId);
        Assert.Contains(AuditEventType.ProfilePhotoChanged, h.Audit.Events);
    }

    private static byte[] Jpeg() => new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x00, 0x01 };
}
