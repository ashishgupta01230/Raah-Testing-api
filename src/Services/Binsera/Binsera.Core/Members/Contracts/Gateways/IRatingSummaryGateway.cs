namespace Binsera.Core.Members.Contracts.Gateways
{
    public class RatingSummary
    {
        public decimal? Average { get; set; }
        public int Count { get; set; }
    }

    public interface IRatingSummaryGateway
    {
        Task<RatingSummary> GetAsync(long memberId, CancellationToken ct = default);
    }
}
