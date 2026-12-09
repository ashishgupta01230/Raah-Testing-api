namespace Binsera.Core.Foundation.Contracts
{
    public interface IMemberStatusService
    {
        Task<string> GetStatusAsync(long memberId, CancellationToken ct = default);
        Task SetInactiveAsync(long memberId, CancellationToken ct = default);
    }
}
