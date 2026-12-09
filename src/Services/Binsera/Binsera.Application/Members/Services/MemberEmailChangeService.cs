using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Binsera.Core.Audit.Contracts;
using Binsera.Core.Audit.Enums;
using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Members.Contracts;
using Binsera.Core.Members.Domain.Raah;
using Binsera.Core.Members.Enums;
using Binsera.Core.Members.Models.Raah;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Members.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class MemberEmailChangeService(
        IUnitOfWork unitOfWork,
        IMemberIdentityService identityService,
        IEmailSender emailSender,
        IAppConfigReader config,
        IAuditService auditService) : IMemberEmailChangeService
    {
        private const int DefaultLinkHours = 24;
        private const int DefaultCooldownSeconds = 60;

        private readonly IRepository<MemberEmailChange> _emailChangeRepository = unitOfWork.Repository<MemberEmailChange>();

        public async Task<ProfileResult<EmailChangeRequestedDto>> RequestAsync(long memberId, string actorName, ChangeEmailRequest request, CancellationToken ct = default)
        {
            if (!TryNormalizeEmail(request?.NewEmail, out var newEmail, out var normalizedEmail))
                return ProfileResult<EmailChangeRequestedDto>.Fail(400, "EMAIL_INVALID", "Enter a valid email address.");

            var identity = await identityService.GetAsync(memberId, ct);
            if (identity == null)
                return ProfileResult<EmailChangeRequestedDto>.Fail(404, "NOT_FOUND", "Profile not found.");

            if (string.Equals(identity.Email?.Trim(), newEmail, StringComparison.OrdinalIgnoreCase))
                return ProfileResult<EmailChangeRequestedDto>.Fail(409, "EMAIL_UNCHANGED", "This is already your email address.");

            var cooldownSeconds = config.GetInt(RaahConfigKeys.EmailChangeCooldownSeconds, DefaultCooldownSeconds);
            var latest = await _emailChangeRepository.TableNoTracking
                .Where(x => x.MemberId == memberId)
                .OrderByDescending(x => x.CreatedDate)
                .FirstOrDefaultAsync(ct);

            if (latest != null && cooldownSeconds > 0)
            {
                var eligibleAt = latest.CreatedDate.AddSeconds(cooldownSeconds);
                if (eligibleAt > DateTime.Now)
                {
                    var retryAfter = Math.Max(1, (int)Math.Ceiling((eligibleAt - DateTime.Now).TotalSeconds));
                    return ProfileResult<EmailChangeRequestedDto>.Fail(429, "EMAIL_CHANGE_COOLDOWN",
                        "Please wait before requesting another email change.",
                        new { retryAfterSeconds = retryAfter });
                }
            }

            if (await identityService.IsEmailInUseAsync(normalizedEmail, memberId, ct))
                return EmailInUse<EmailChangeRequestedDto>();

            var pendingElsewhere = await _emailChangeRepository.TableNoTracking
                .AnyAsync(x => x.Status == EmailChangeStatus.Pending
                               && x.MemberId != memberId
                               && x.NormalizedEmail == normalizedEmail, ct);

            if (pendingElsewhere)
                return EmailInUse<EmailChangeRequestedDto>();

            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var tokenHash = HashToken(token);
            var linkHours = config.GetInt(RaahConfigKeys.EmailChangeLinkHours, DefaultLinkHours);
            var expiresAt = DateTime.UtcNow.AddHours(linkHours);

            var oldPending = await _emailChangeRepository.Table
                .Where(x => x.MemberId == memberId && x.Status == EmailChangeStatus.Pending)
                .ToListAsync(ct);

            foreach (var row in oldPending)
                row.Cancel();

            if (oldPending.Count > 0)
                await _emailChangeRepository.SaveAll(oldPending);

            var change = MemberEmailChange.Create(memberId, newEmail, normalizedEmail, tokenHash, expiresAt);
            await _emailChangeRepository.Save(change);

            var clientBaseUrl = config.GetString("ClientBaseUrl", "http://localhost:3000").TrimEnd('/');
            var verifyUrl = $"{clientBaseUrl}/email-change/verify?token={token}";

            try
            {
                await emailSender.SendEmailChangeVerificationAsync(newEmail, verifyUrl, expiresAt, ct);
            }
            catch
            {
                change.Cancel();
                await _emailChangeRepository.Save(change);
                return ProfileResult<EmailChangeRequestedDto>.Fail(500, "EMAIL_SEND_FAILED",
                    "The verification email could not be sent. Please try again.");
            }

            var masked = MaskEmail(newEmail);
            await auditService.LogAsync(AuditEventType.EmailChangeRequested,
                "Member requested an email address change.", change.Id, "MemberEmailChange", memberId, actorName,
                JsonSerializer.Serialize(new { oldEmail = identity.Email, maskedNewEmail = masked }));

            return ProfileResult<EmailChangeRequestedDto>.Ok(new EmailChangeRequestedDto
            {
                MaskedNewEmail = masked,
                ExpiresAtUtc = expiresAt,
                Message = "Check your new inbox for the verification link."
            }, 202);
        }

        public async Task<ProfileResult<VerifyEmailChangeResponse>> VerifyAsync(string token, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(token))
                return ProfileResult<VerifyEmailChangeResponse>.Fail(400, "EMAIL_TOKEN_INVALID",
                    "This link is invalid. Request a new email change.");

            var tokenHash = HashToken(token.Trim());
            var change = await _emailChangeRepository.Table
                .FirstOrDefaultAsync(x => x.TokenHash == tokenHash, ct);

            if (change == null)
                return ProfileResult<VerifyEmailChangeResponse>.Fail(400, "EMAIL_TOKEN_INVALID",
                    "This link is invalid. Request a new email change.");

            if (change.Status == EmailChangeStatus.Verified || change.ConsumedAtUtc.HasValue)
                return ProfileResult<VerifyEmailChangeResponse>.Fail(409, "EMAIL_TOKEN_USED",
                    "This link has already been used.");

            if (change.Status == EmailChangeStatus.Cancelled)
                return ProfileResult<VerifyEmailChangeResponse>.Fail(400, "EMAIL_TOKEN_INVALID",
                    "This link is invalid. Request a new email change.");

            if (change.Status == EmailChangeStatus.Expired || change.ExpiresAtUtc <= DateTime.UtcNow)
            {
                if (change.Status != EmailChangeStatus.Expired)
                {
                    change.MarkExpired();
                    await _emailChangeRepository.Save(change);
                }

                return Expired();
            }

            var identity = await identityService.GetAsync(change.MemberId, ct);
            if (identity == null)
                return ProfileResult<VerifyEmailChangeResponse>.Fail(404, "NOT_FOUND", "Profile not found.");

            if (await identityService.IsEmailInUseAsync(change.NormalizedEmail, change.MemberId, ct))
            {
                change.Cancel();
                await _emailChangeRepository.Save(change);
                return EmailInUse<VerifyEmailChangeResponse>();
            }

            var pendingElsewhere = await _emailChangeRepository.TableNoTracking
                .AnyAsync(x => x.Status == EmailChangeStatus.Pending
                               && x.Id != change.Id
                               && x.MemberId != change.MemberId
                               && x.NormalizedEmail == change.NormalizedEmail, ct);

            if (pendingElsewhere)
            {
                change.Cancel();
                await _emailChangeRepository.Save(change);
                return EmailInUse<VerifyEmailChangeResponse>();
            }

            var oldEmail = identity.Email;

            await unitOfWork.StartTransactionAsync(ct);
            try
            {
                if (!await identityService.UpdateEmailAsync(change.MemberId, change.NewEmail, ct))
                {
                    await unitOfWork.RollbackAsync(ct);
                    return ProfileResult<VerifyEmailChangeResponse>.Fail(404, "NOT_FOUND", "Profile not found.");
                }

                change.MarkVerified(DateTime.UtcNow);
                await _emailChangeRepository.Save(change);

                var otherPending = await _emailChangeRepository.Table
                    .Where(x => x.MemberId == change.MemberId
                                && x.Id != change.Id
                                && x.Status == EmailChangeStatus.Pending)
                    .ToListAsync(ct);

                foreach (var row in otherPending)
                    row.Cancel();

                if (otherPending.Count > 0)
                    await _emailChangeRepository.SaveAll(otherPending);

                await auditService.LogAsync(AuditEventType.EmailChanged,
                    "Member verified a new email address.", change.Id, "MemberEmailChange", change.MemberId, null,
                    JsonSerializer.Serialize(new { oldEmail, newEmail = change.NewEmail }));

                await unitOfWork.CommitAsync(ct);
            }
            catch
            {
                await unitOfWork.RollbackAsync(ct);
                throw;
            }

            return ProfileResult<VerifyEmailChangeResponse>.Ok(new VerifyEmailChangeResponse
            {
                Email = change.NewEmail,
                Message = "Your email address has been updated."
            });
        }

        private static ProfileResult<T> EmailInUse<T>()
            => ProfileResult<T>.Fail(409, "EMAIL_IN_USE", "This email is already registered.");

        private static ProfileResult<VerifyEmailChangeResponse> Expired()
            => ProfileResult<VerifyEmailChangeResponse>.Fail(410, "EMAIL_TOKEN_EXPIRED",
                "This link has expired. Request a new email change.");

        private static bool TryNormalizeEmail(string value, out string email, out string normalized)
        {
            email = null;
            normalized = null;

            if (string.IsNullOrWhiteSpace(value))
                return false;

            if (!MailAddress.TryCreate(value.Trim(), out var address))
                return false;

            if (!string.Equals(address.Address, value.Trim(), StringComparison.OrdinalIgnoreCase))
                return false;

            email = address.Address;
            normalized = email.ToLowerInvariant();
            return true;
        }

        private static string HashToken(string token)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        private static string MaskEmail(string email)
        {
            var at = email.IndexOf('@');
            if (at <= 0)
                return "***";

            var local = email[..at];
            var visible = local.Length <= 2 ? local[..1] : local[..2];
            return $"{visible}***{email[at..]}";
        }
    }
}
