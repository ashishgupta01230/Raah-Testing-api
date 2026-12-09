using Binsera.Core.Matching.Models.Raah;

namespace Binsera.Core.Matching.Contracts
{
    public interface ITestMatchService
    {
        Task<TestMatchResultDto> RunAsync(TestMatchRequest request, CancellationToken ct = default);
    }
}
