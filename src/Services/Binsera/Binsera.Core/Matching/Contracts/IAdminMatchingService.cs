using Binsera.Core.Foundation.Models;
using Binsera.Core.Matching.Models.Raah;

namespace Binsera.Core.Matching.Contracts
{
    public interface IAdminMatchingService
    {
        Task<ProfileResult<RecalculateResultDto>> RecalculateAsync(long adminId, CancellationToken ct = default);
        Task<ProfileResult<MatchingRunDto>> GetRunAsync(long runId, CancellationToken ct = default);
    }
}
