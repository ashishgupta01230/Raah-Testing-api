namespace Binsera.Core.Leads.Contracts.Gateways
{
    public interface IInteractionPolicyGateway
    {
        Task<bool> CanBlockAsync(long viewerMemberId, long matchedMemberId, CancellationToken ct = default);
        Task<bool> CanReportAsync(long viewerMemberId, long matchedMemberId, CancellationToken ct = default);
        Task<bool> IsBlockedPairAsync(long viewerMemberId, long matchedMemberId, CancellationToken ct = default);
    }
}
