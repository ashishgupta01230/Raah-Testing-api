using Binsera.Core.Auth.Domain;
using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Routes.Contracts;
using Binsera.Core.Routes.Models.Raah;
using HautSphere.BuildingBlocks.Configuration.Controller;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Binsera.API.Controllers.Routes
{
    [Route("me/route")]
    public class MemberRouteController(
        IRouteService routeService,
        IMemberIdentityService identityService) : ApiControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetCurrent(CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await routeService.GetCurrentAsync(memberId.Value, ct));
        }

        [HttpGet("options")]
        public async Task<IActionResult> Options(CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await routeService.GetOptionsAsync(memberId.Value, ct));
        }

        [HttpGet("cities")]
        public async Task<IActionResult> Cities([FromQuery] string search, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            return Map(await routeService.GetCitiesAsync(search, ct));
        }

        [HttpPost]
        public async Task<IActionResult> CreateDraft(CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await routeService.CreateDraftAsync(memberId.Value, UserName, ct));
        }

        [HttpGet("{routeId:long}")]
        public async Task<IActionResult> GetById(long routeId, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await routeService.GetByIdAsync(memberId.Value, routeId, ct));
        }

        [HttpPut("{routeId:long}")]
        public async Task<IActionResult> Save(long routeId, [FromBody] SaveRouteRequest request, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await routeService.SaveAsync(memberId.Value, UserName, routeId, request, ct));
        }

        [HttpPost("{routeId:long}/points/validate")]
        public async Task<IActionResult> ValidatePoints(long routeId, [FromBody] ValidatePointsRequest request, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await routeService.ValidatePointsAsync(memberId.Value, routeId, request, ct));
        }

        [HttpPost("{routeId:long}/review")]
        public async Task<IActionResult> Review(long routeId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ReviewRouteRequest request, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await routeService.ReviewAsync(memberId.Value, routeId, request, ct));
        }

        [HttpPost("{routeId:long}/activate")]
        public async Task<IActionResult> Activate(long routeId, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await routeService.ActivateAsync(memberId.Value, UserName, routeId, ct));
        }

        [HttpPost("{routeId:long}/deactivate")]
        public async Task<IActionResult> Deactivate(long routeId, [FromBody] DeactivateRouteRequest request, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await routeService.DeactivateAsync(memberId.Value, UserName, routeId, request, ct));
        }

        [HttpPost("{routeId:long}/city-requests")]
        public async Task<IActionResult> SubmitCityRequest(long routeId, [FromBody] CityRequestDto request, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await routeService.SubmitCityRequestAsync(memberId.Value, UserName, routeId, request, ct));
        }

        [HttpGet("history")]
        public async Task<IActionResult> History([FromQuery] string cursor, [FromQuery] int take, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return NotFound();

            return Map(await routeService.GetHistoryAsync(memberId.Value, cursor, take, ct));
        }

        private async Task<long?> ResolveMemberIdAsync(CancellationToken ct)
        {
            var identity = await identityService.GetByLoginIdAsync(UserName, ct);
            if (identity != null)
                return identity.MemberId;

            if (MemberGraphId.HasValue)
            {
                var byGraph = await identityService.GetByGraphIdAsync(MemberGraphId.Value.ToString(), ct);
                if (byGraph != null)
                    return byGraph.MemberId;
            }

            return null;
        }

        private IActionResult Map<T>(ProfileResult<T> result)
        {
            if (result.Success)
                return StatusCode(result.StatusCode, result.Data);

            return StatusCode(result.StatusCode, new
            {
                code = result.ErrorCode,
                message = result.Message,
                details = result.Details
            });
        }
    }
}
