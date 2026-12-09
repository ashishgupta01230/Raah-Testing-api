using Binsera.Core.Matching.Models.Raah;

namespace Binsera.Core.Matching.Contracts
{
    public interface IMatchingHealthQuery
    {
        Task<MatchingHealthDto> GetHealthAsync(CancellationToken ct = default);
        Task<IReadOnlyList<UnmatchedStopDto>> GetUnmatchedStopsAsync(CancellationToken ct = default);
    }
}
