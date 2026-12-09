namespace Binsera.Core.Foundation.Contracts
{
    public interface ISessionRevoker
    {
        Task RevokeAllAsync(long memberId, CancellationToken ct = default);
    }
}
