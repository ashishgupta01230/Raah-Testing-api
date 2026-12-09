using Binsera.Core.Matching.Models.Raah;

namespace Binsera.Core.Matching.Contracts
{
    public interface IMatchConfigProvider
    {
        Task<MatchConfig> GetAsync(CancellationToken ct = default);
        MatchConfig GetCurrent();
    }
}
