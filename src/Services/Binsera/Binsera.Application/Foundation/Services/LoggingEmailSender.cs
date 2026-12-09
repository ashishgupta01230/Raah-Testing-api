using Binsera.Core.Foundation.Contracts;
using HautSphere.BuildingBlocks.Application.Attributes;
using Microsoft.Extensions.Logging;

namespace Binsera.Application.Foundation.Services
{
    /// <summary>
    /// Placeholder until the Foundation layer gets a real mail transport. It intentionally never
    /// logs the verification URL, because the URL contains the raw token.
    /// </summary>
    [AutoRegister(includeInterfaces: true)]
    public class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
    {
        public Task SendEmailChangeVerificationAsync(string toEmail, string verifyUrl, DateTime expiresAtUtc, CancellationToken ct = default)
        {
            logger.LogInformation(
                "Email-change verification email queued for {Email} (expires {ExpiresAtUtc:O})",
                Mask(toEmail),
                expiresAtUtc);

            return Task.CompletedTask;
        }

        private static string Mask(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return "unknown";

            var at = email.IndexOf('@');
            if (at <= 0)
                return "***";

            var local = email[..at];
            var visible = local.Length <= 2 ? local[..1] : local[..2];
            return $"{visible}***{email[at..]}";
        }
    }
}
