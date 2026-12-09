namespace Binsera.Core.Leads.Contracts
{
    public interface ILeadLifecycleGateway
    {
        Task MarkRequestedAsync(long leadId, long connectionId, CancellationToken ct = default);
        Task ReopenAfterRequestClosedAsync(long leadId, CancellationToken ct = default);
    }
}
