namespace Binsera.Core.Foundation.Contracts
{
    public interface IEmailSender
    {
        Task SendEmailChangeVerificationAsync(string toEmail, string verifyUrl, DateTime expiresAtUtc, CancellationToken ct = default);
    }
}
