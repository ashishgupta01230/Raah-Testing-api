using Binsera.Core.Foundation.Models;
using Binsera.Core.Routes.Models.Raah;

namespace Binsera.Core.Routes.Contracts
{
    public interface IRouteService
    {
        Task<ProfileResult<RouteDto>> GetCurrentAsync(long memberId, CancellationToken ct = default);
        Task<ProfileResult<RouteOptionsDto>> GetOptionsAsync(long memberId, CancellationToken ct = default);
        Task<ProfileResult<IReadOnlyList<CityDto>>> GetCitiesAsync(string search, CancellationToken ct = default);
        Task<ProfileResult<RouteDto>> CreateDraftAsync(long memberId, string actorName, CancellationToken ct = default);
        Task<ProfileResult<RouteDto>> GetByIdAsync(long memberId, long routeId, CancellationToken ct = default);
        Task<ProfileResult<RouteDto>> SaveAsync(long memberId, string actorName, long routeId, SaveRouteRequest request, CancellationToken ct = default);
        Task<ProfileResult<ValidatePointsResultDto>> ValidatePointsAsync(long memberId, long routeId, ValidatePointsRequest request, CancellationToken ct = default);
        Task<ProfileResult<ReviewResultDto>> ReviewAsync(long memberId, long routeId, ReviewRouteRequest request, CancellationToken ct = default);
        Task<ProfileResult<ActivationResultDto>> ActivateAsync(long memberId, string actorName, long routeId, CancellationToken ct = default);
        Task<ProfileResult<DeactivationResultDto>> DeactivateAsync(long memberId, string actorName, long routeId, DeactivateRouteRequest request, CancellationToken ct = default);
        Task<ProfileResult<CityRequestResponse>> SubmitCityRequestAsync(long memberId, string actorName, long routeId, CityRequestDto request, CancellationToken ct = default);
        Task<ProfileResult<RouteHistoryDto>> GetHistoryAsync(long memberId, string cursor, int take, CancellationToken ct = default);
    }

    public class CityRequestResponse
    {
        public string Message { get; set; }
    }
}
