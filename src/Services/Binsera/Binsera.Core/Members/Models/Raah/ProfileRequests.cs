namespace Binsera.Core.Members.Models.Raah
{
    public class UpdateMyProfileRequest
    {
        public string FullName { get; set; }

        public string Mobile { get; set; }
    }

    public class ChangeEmailRequest
    {
        public string NewEmail { get; set; }
    }

    public class VerifyEmailChangeRequest
    {
        public string Token { get; set; }
    }

    public class ChangeVehicleRequest
    {
        public string VehicleType { get; set; }
    }

    public class ChangeJourneyRoleRequest
    {
        public string NewRole { get; set; }

        public string VehicleType { get; set; }

        public bool ConfirmDeactivateActiveRoute { get; set; }
    }

    public class DeactivateAccountRequest
    {
        public bool Confirm { get; set; }
    }

    public class EmailChangeRequestedDto
    {
        public string MaskedNewEmail { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
        public string Message { get; set; }
    }

    public class VerifyEmailChangeResponse
    {
        public string Email { get; set; }
        public string Message { get; set; }
    }

    public class RoleChangeResultDto
    {
        public string JourneyRole { get; set; }
        public string Vehicle { get; set; }
        public bool RouteDeactivated { get; set; }
        public string NextStep { get; set; }
    }

    public class DeactivateAccountResponse
    {
        public string Message { get; set; }
    }

    public class PhotoUploadResultDto
    {
        public long MediaId { get; set; }
        public string PhotoUrl { get; set; }
    }

    public class PhotoRemovalResultDto
    {
        public long? PhotoMediaId { get; set; }
    }

    public class ProfilePhotoUpload
    {
        public string FileName { get; set; }
        public string ContentType { get; set; }
        public long Length { get; set; }
        public byte[] Content { get; set; }
    }
}
